using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Dapper;
using Newtonsoft.Json;

namespace asyncDataSoltec
{
    /// <summary>
    /// Rename-first ingestion:
    /// 1) Wait until temp.bin is stable.
    /// 2) Open it without sharing read/write, while allowing rename.
    /// 3) Rename it in the same directory/volume to a unique generation name.
    /// 4) Process the renamed file on a background worker.
    /// </summary>
    internal sealed class SoltecPipeline
    {
        private readonly string _sourcePath;
        private readonly string _sourceDirectory;
        private readonly string _archiveRoot;
        private readonly string _localRoot;
        private readonly string _csvRoot;
        private readonly string _machine;
        private readonly string _connectionString;
        private readonly int _stableSamples;
        private readonly TimeSpan _retryInterval;

        private readonly object _sync = new object();
        private readonly Queue<string> _queue = new Queue<string>();
        private readonly HashSet<string> _queued = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private long _observedLength = -1;
        private DateTime _observedWriteUtc = DateTime.MinValue;
        private int _stableCount;
        private int _renameFailures;
        private bool _workerRunning;
        private DateTime _lastRecoveryUtc = DateTime.MinValue;

        public SoltecPipeline(
            string sourcePath,
            string archiveRoot,
            string localRoot,
            string csvRoot,
            string machine,
            string connectionString,
            int stableSamples,
            int retrySeconds)
        {
            if (String.IsNullOrWhiteSpace(sourcePath))
                throw new ArgumentException("path_soltec chưa được cấu hình.", "sourcePath");
            if (String.IsNullOrWhiteSpace(localRoot))
                throw new ArgumentException("local_data_path chưa được cấu hình.", "localRoot");
            if (String.IsNullOrWhiteSpace(csvRoot))
                throw new ArgumentException("csv_path chưa được cấu hình.", "csvRoot");
            if (String.IsNullOrWhiteSpace(archiveRoot))
                throw new ArgumentException("server_path chưa được cấu hình.", "archiveRoot");
            if (String.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException(
                    "Thiếu MainDatabase. Hãy cấu hình biến môi trường JTEC_MAIN_DATABASE hoặc connectionStrings/MainDatabase.");

            var builder = new SqlConnectionStringBuilder(connectionString);
            if (!String.Equals(builder.InitialCatalog, "jtecweb2", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(
                    "Từ chối khởi chạy: MainDatabase phải có Initial Catalog=jtecweb2 để không ghi vào production.");

            _sourcePath = Path.GetFullPath(sourcePath);
            _sourceDirectory = Path.GetDirectoryName(_sourcePath);
            _archiveRoot = Path.GetFullPath(archiveRoot);
            _localRoot = Path.GetFullPath(localRoot);
            _csvRoot = Path.GetFullPath(csvRoot);
            _machine = machine ?? Environment.MachineName;
            _connectionString = connectionString;
            _stableSamples = Math.Max(2, stableSamples);
            _retryInterval = TimeSpan.FromSeconds(Math.Max(5, retrySeconds));

            Directory.CreateDirectory(_localRoot);
            Directory.CreateDirectory(_csvRoot);

            RecoverPendingFiles();
        }

        public void Poll()
        {
            try
            {
                if (File.Exists(_sourcePath))
                    TryClaimSourceFile();
                else
                    ResetStableObservation();

                if (DateTime.UtcNow - _lastRecoveryUtc >= _retryInterval)
                    RecoverPendingFiles();
            }
            catch (Exception ex)
            {
                Log("Poll error: " + ex);
            }
        }

        private void TryClaimSourceFile()
        {
            var info = new FileInfo(_sourcePath);
            info.Refresh();
            if (!info.Exists)
            {
                ResetStableObservation();
                return;
            }

            if (info.Length == _observedLength && info.LastWriteTimeUtc == _observedWriteUtc)
                _stableCount++;
            else
            {
                _observedLength = info.Length;
                _observedWriteUtc = info.LastWriteTimeUtc;
                _stableCount = 1;
            }

            if (_stableCount < _stableSamples || info.Length < 64)
                return;

            string claimedPath = BuildClaimedPath(info);
            try
            {
                // FileShare.Delete permits our atomic rename but denies a concurrent writer.
                // If Soltec still has the file open for writing, this open or File.Move will fail
                // and the next 100 ms poll will retry without deleting or changing the source.
                using (var guard = new FileStream(
                    _sourcePath,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Delete))
                {
                    if (guard.Length != info.Length ||
                        File.GetLastWriteTimeUtc(_sourcePath) != info.LastWriteTimeUtc)
                        return;

                    File.Move(_sourcePath, claimedPath);
                }

                ResetStableObservation();
                _renameFailures = 0;
                Log("CLAIMED " + Path.GetFileName(claimedPath));
                QueueFile(claimedPath);
            }
            catch (IOException ex)
            {
                _renameFailures++;
                if (_renameFailures == 1 || _renameFailures % 30 == 0)
                    Log("Chưa thể tiếp nhận temp.bin; sẽ thử lại. " + ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                _renameFailures++;
                if (_renameFailures == 1 || _renameFailures % 30 == 0)
                    Log("Không đủ quyền tiếp nhận temp.bin; sẽ thử lại. " + ex.Message);
            }
        }

        private string BuildClaimedPath(FileInfo info)
        {
            string machine = new String((_machine ?? "UNKNOWN")
                .Select(c => Char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '_')
                .ToArray());

            string stamp = info.LastWriteTime.ToString("yyyyMMdd_HHmmss_fff", CultureInfo.InvariantCulture);
            string token = Guid.NewGuid().ToString("N").Substring(0, 8);
            string name = stamp + "_" + machine + "_" + token + "_temp.bin";
            return Path.Combine(_sourceDirectory, name);
        }

        private void ResetStableObservation()
        {
            _observedLength = -1;
            _observedWriteUtc = DateTime.MinValue;
            _stableCount = 0;
        }

        private void RecoverPendingFiles()
        {
            _lastRecoveryUtc = DateTime.UtcNow;

            EnqueueMatchingFiles(_sourceDirectory, "*_temp.bin");
            EnqueueMatchingFiles(Path.Combine(_localRoot, "InComplete"), "*.bin");
            EnqueueMatchingFiles(Path.Combine(_localRoot, "PendingUpload"), "*.bin");

            StartWorker();
        }

        private void EnqueueMatchingFiles(string folder, string pattern)
        {
            if (!Directory.Exists(folder))
                return;

            foreach (string file in Directory.GetFiles(folder, pattern, SearchOption.AllDirectories))
                QueueFile(file);
        }

        private void QueueFile(string path)
        {
            if (String.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return;

            string fullPath = Path.GetFullPath(path);
            lock (_sync)
            {
                if (_queued.Add(fullPath))
                    _queue.Enqueue(fullPath);
            }
            StartWorker();
        }

        private void StartWorker()
        {
            lock (_sync)
            {
                if (_workerRunning || _queue.Count == 0)
                    return;

                _workerRunning = true;
            }

            Task.Factory.StartNew(
                ProcessQueue,
                TaskCreationOptions.LongRunning);
        }

        private void ProcessQueue()
        {
            while (true)
            {
                string path;
                lock (_sync)
                {
                    if (_queue.Count == 0)
                    {
                        _workerRunning = false;
                        return;
                    }

                    path = _queue.Dequeue();
                }

                try
                {
                    ProcessOneFile(path);
                }
                catch (InvalidDataException ex)
                {
                    Log("INVALID BINARY " + Path.GetFileName(path) + ": " + ex.Message);
                    TryMoveToLocalState(path, "Error");
                }
                catch (Exception ex)
                {
                    Log("PROCESS FAILED " + Path.GetFileName(path) + ": " + ex);
                    TryMoveToLocalState(path, "InComplete");
                }
                finally
                {
                    lock (_sync)
                        _queued.Remove(path);
                }
            }
        }

        private void ProcessOneFile(string path)
        {
            if (!File.Exists(path))
                return;

            List<Form1.Record_st> records = SoltecBinaryParser.Parse(path);
            if (records.Count == 0)
                throw new InvalidDataException("File không có record hợp lệ.");

            List<StampingStatusInfo> statuses = LoadMetadata(records);
            List<EnrichedRecord> enriched = Enrich(records, statuses);

            SaveToDatabase(enriched);
            WriteCsv(path, enriched);
            ArchiveToServer(path);

            Log("COMPLETE " + Path.GetFileName(path) + " | records=" + records.Count);
        }

        private List<StampingStatusInfo> LoadMetadata(IList<Form1.Record_st> records)
        {
            DateTime minTime = records.Min(r => r._date);
            DateTime maxTime = records.Max(r => r._date);

            const string sql = @"
SELECT
    CONVERT(bigint, s.ID) AS ID,
    s.TimeInput,
    s.MemberInput,
    s.NameMemberInput,
    s.NumberLot,
    s.CodeProduct,
    s.NumberCable
FROM SmartManagement.dbo.Control_ProgramStamping_Status AS s
WHERE s.Machine = @Machine
  AND s.TimeInput IS NOT NULL
  AND s.TimeInput <= @MaxRecordTime
  AND
  (
      s.TimeInput > @MinRecordTime
      OR s.ID =
      (
          SELECT TOP (1) anchor.ID
          FROM SmartManagement.dbo.Control_ProgramStamping_Status AS anchor
          WHERE anchor.Machine = @Machine
            AND anchor.TimeInput IS NOT NULL
            AND anchor.TimeInput <= @MinRecordTime
          ORDER BY anchor.TimeInput DESC, anchor.ID DESC
      )
  )
ORDER BY s.TimeInput ASC, s.ID ASC;";

            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                return connection.Query<StampingStatusInfo>(
                    sql,
                    new
                    {
                        Machine = _machine,
                        MinRecordTime = minTime,
                        MaxRecordTime = maxTime
                    },
                    commandTimeout: 60).ToList();
            }
        }

        private static List<EnrichedRecord> Enrich(
            IList<Form1.Record_st> records,
            IList<StampingStatusInfo> statuses)
        {
            var ordered = statuses
                .Where(s => s.TimeInput.HasValue)
                .OrderBy(s => s.TimeInput.Value)
                .ThenBy(s => s.ID)
                .ToList();

            var result = new List<EnrichedRecord>(records.Count);
            foreach (var record in records)
            {
                StampingStatusInfo match = FindLatestStatus(ordered, record._date);
                result.Add(new EnrichedRecord
                {
                    Record = record,
                    Metadata = match
                });
            }
            return result;
        }

        private static StampingStatusInfo FindLatestStatus(
            IList<StampingStatusInfo> statuses,
            DateTime recordTime)
        {
            int low = 0;
            int high = statuses.Count - 1;
            int found = -1;

            while (low <= high)
            {
                int mid = low + ((high - low) / 2);
                if (statuses[mid].TimeInput.Value <= recordTime)
                {
                    found = mid;
                    low = mid + 1;
                }
                else
                    high = mid - 1;
            }

            return found >= 0 ? statuses[found] : null;
        }

        private void SaveToDatabase(IList<EnrichedRecord> records)
        {
            const string sql = @"
IF NOT EXISTS
(
    SELECT 1
    FROM dbo.temp_report_seltec_dap WITH (UPDLOCK, HOLDLOCK)
    WHERE machine = @Machine
      AND no = @No
      AND created_at = @RecordTime
)
BEGIN
    INSERT INTO dbo.temp_report_seltec_dap
    (
        data, machine, warning, good, bad, peak, meas,
        T1, T2, T3, TD, shift, data_date, no, created_at,
        SVMetadataID, SVTimeInput, SVMemberInput, SVNameMemberInput,
        SVNumberLot, SVCodeProduct, SVNumberCable
    )
    VALUES
    (
        @Json, @Machine, @Warning, @Good, @Bad, @Peak, @Meas,
        @T1, @T2, @T3, @TD, @Shift, @ProcessedAt, @No, @RecordTime,
        @SVMetadataID, @SVTimeInput, @SVMemberInput, @SVNameMemberInput,
        @SVNumberLot, @SVCodeProduct, @SVNumberCable
    );
END;";

            DateTime processedAt = DateTime.Now;
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                using (var transaction = connection.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        foreach (EnrichedRecord item in records)
                        {
                            Form1.Record_st r = item.Record;
                            StampingStatusInfo m = item.Metadata;
                            connection.Execute(sql, new
                            {
                                Json = JsonConvert.SerializeObject(r, Formatting.Indented),
                                Machine = _machine,
                                Warning = r._warning.ToString(CultureInfo.InvariantCulture),
                                Good = r._good.ToString(CultureInfo.InvariantCulture),
                                Bad = r._bad.ToString(CultureInfo.InvariantCulture),
                                Peak = r._peak.ToString(CultureInfo.InvariantCulture),
                                Meas = r._meas.ToString(CultureInfo.InvariantCulture),
                                T1 = r._T1.ToString(CultureInfo.InvariantCulture),
                                T2 = r._T2.ToString(CultureInfo.InvariantCulture),
                                T3 = r._T3.ToString(CultureInfo.InvariantCulture),
                                TD = r._TD.ToString(CultureInfo.InvariantCulture),
                                Shift = r._shift.ToString(CultureInfo.InvariantCulture),
                                ProcessedAt = processedAt,
                                No = (int)r._no,
                                RecordTime = r._date,
                                SVMetadataID = m == null ? (long?)null : m.ID,
                                SVTimeInput = m == null ? (DateTime?)null : m.TimeInput,
                                SVMemberInput = m == null ? null : m.MemberInput,
                                SVNameMemberInput = m == null ? null : m.NameMemberInput,
                                SVNumberLot = m == null ? null : m.NumberLot,
                                SVCodeProduct = m == null ? null : m.CodeProduct,
                                SVNumberCable = m == null ? null : m.NumberCable
                            }, transaction: transaction, commandTimeout: 60);
                        }

                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        private void WriteCsv(string sourcePath, IList<EnrichedRecord> records)
        {
            Directory.CreateDirectory(_csvRoot);
            string baseName = Path.GetFileNameWithoutExtension(sourcePath);
            string finalPath = Path.Combine(_csvRoot, baseName + ".csv");
            string tempPath = finalPath + "." + Guid.NewGuid().ToString("N") + ".partial";

            var lines = new List<string>();
            lines.Add(String.Join(",", new[]
            {
                "No", "RecordDate", "Machine", "Type", "Result", "Warning", "Good",
                "Bad", "Peak", "Meas", "T1", "T2", "T3", "TD", "Shift",
                "SVMetadataID", "SVTimeInput", "SVMemberInput", "SVNameMemberInput",
                "SVNumberLot", "SVCodeProduct", "SVNumberCable"
            }));

            foreach (EnrichedRecord item in records)
            {
                Form1.Record_st r = item.Record;
                StampingStatusInfo m = item.Metadata;
                lines.Add(String.Join(",", new[]
                {
                    Csv(r._no.ToString(CultureInfo.InvariantCulture)),
                    Csv(r._date.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)),
                    Csv(_machine),
                    Csv(r._type.ToString(CultureInfo.InvariantCulture)),
                    Csv(r._result.ToString(CultureInfo.InvariantCulture)),
                    Csv(r._warning.ToString(CultureInfo.InvariantCulture)),
                    Csv(r._good.ToString(CultureInfo.InvariantCulture)),
                    Csv(r._bad.ToString(CultureInfo.InvariantCulture)),
                    Csv(r._peak.ToString(CultureInfo.InvariantCulture)),
                    Csv(r._meas.ToString(CultureInfo.InvariantCulture)),
                    Csv(r._T1.ToString(CultureInfo.InvariantCulture)),
                    Csv(r._T2.ToString(CultureInfo.InvariantCulture)),
                    Csv(r._T3.ToString(CultureInfo.InvariantCulture)),
                    Csv(r._TD.ToString(CultureInfo.InvariantCulture)),
                    Csv(r._shift.ToString(CultureInfo.InvariantCulture)),
                    Csv(m == null ? null : m.ID.ToString(CultureInfo.InvariantCulture)),
                    Csv(m == null || !m.TimeInput.HasValue ? null : m.TimeInput.Value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)),
                    Csv(m == null ? null : m.MemberInput),
                    Csv(m == null ? null : m.NameMemberInput),
                    Csv(m == null ? null : m.NumberLot),
                    Csv(m == null ? null : m.CodeProduct),
                    Csv(m == null ? null : m.NumberCable)
                }));
            }

            File.WriteAllLines(tempPath, lines, new UTF8Encoding(true));
            if (File.Exists(finalPath))
            {
                try
                {
                    File.Replace(tempPath, finalPath, null);
                }
                catch (PlatformNotSupportedException)
                {
                    File.Delete(finalPath);
                    File.Move(tempPath, finalPath);
                }
            }
            else
                File.Move(tempPath, finalPath);
        }

        private static string Csv(string value)
        {
            if (value == null)
                return "";
            if (value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0)
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            return value;
        }

        private void ArchiveToServer(string sourcePath)
        {
            DateTime fileDate = File.GetLastWriteTime(sourcePath);
            string targetDirectory = Path.Combine(
                _archiveRoot, "Complete", _machine, fileDate.ToString("yyyy-MM", CultureInfo.InvariantCulture));
            Directory.CreateDirectory(targetDirectory);

            string destination = Path.Combine(targetDirectory, Path.GetFileName(sourcePath));
            if (File.Exists(destination))
            {
                if (FilesAreEqual(sourcePath, destination))
                {
                    File.Delete(sourcePath);
                    return;
                }

                destination = Path.Combine(
                    targetDirectory,
                    Path.GetFileNameWithoutExtension(sourcePath) + "_" +
                    Guid.NewGuid().ToString("N").Substring(0, 8) + ".bin");
            }

            string uploadPath = destination + ".upload";
            if (File.Exists(uploadPath))
                File.Delete(uploadPath);

            File.Copy(sourcePath, uploadPath, false);
            if (!FilesAreEqual(sourcePath, uploadPath))
                throw new IOException("Kiểm tra SHA-256 sau upload không khớp.");

            File.Move(uploadPath, destination);
            File.Delete(sourcePath);
        }

        private void TryMoveToLocalState(string sourcePath, string state)
        {
            try
            {
                if (!File.Exists(sourcePath))
                    return;

                string targetDirectory = Path.Combine(
                    _localRoot, state, _machine,
                    File.GetLastWriteTime(sourcePath).ToString("yyyy-MM", CultureInfo.InvariantCulture));
                Directory.CreateDirectory(targetDirectory);

                string destination = Path.Combine(targetDirectory, Path.GetFileName(sourcePath));
                if (String.Equals(Path.GetFullPath(sourcePath), Path.GetFullPath(destination), StringComparison.OrdinalIgnoreCase))
                    return;

                if (File.Exists(destination))
                    destination = Path.Combine(
                        targetDirectory,
                        Path.GetFileNameWithoutExtension(sourcePath) + "_" +
                        Guid.NewGuid().ToString("N").Substring(0, 8) + ".bin");

                try
                {
                    File.Move(sourcePath, destination);
                }
                catch (IOException)
                {
                    string temp = destination + ".partial";
                    File.Copy(sourcePath, temp, false);
                    if (!FilesAreEqual(sourcePath, temp))
                        throw new IOException("Hash khi chuyển file sang " + state + " không khớp.");
                    File.Move(temp, destination);
                    File.Delete(sourcePath);
                }
            }
            catch (Exception ex)
            {
                Log("Không thể chuyển file sang " + state + "; file được giữ tại chỗ: " + ex.Message);
            }
        }

        private static bool FilesAreEqual(string first, string second)
        {
            var firstInfo = new FileInfo(first);
            var secondInfo = new FileInfo(second);
            if (firstInfo.Length != secondInfo.Length)
                return false;

            using (SHA256 sha = SHA256.Create())
            using (FileStream a = File.OpenRead(first))
            using (FileStream b = File.OpenRead(second))
            {
                byte[] hashA = sha.ComputeHash(a);
                a.Position = 0;
                byte[] hashB = sha.ComputeHash(b);
                return hashA.SequenceEqual(hashB);
            }
        }

        private static void Log(string message)
        {
            try
            {
                string logDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
                Directory.CreateDirectory(logDirectory);
                string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture)
                    + " | " + message + Environment.NewLine;
                File.AppendAllText(Path.Combine(logDirectory, "soltec-pipeline.log"), line, Encoding.UTF8);
            }
            catch { }
        }

        public sealed class StampingStatusInfo
        {
            public long ID { get; set; }
            public DateTime? TimeInput { get; set; }
            public string MemberInput { get; set; }
            public string NameMemberInput { get; set; }
            public string NumberLot { get; set; }
            public string CodeProduct { get; set; }
            public string NumberCable { get; set; }
        }

        private sealed class EnrichedRecord
        {
            public Form1.Record_st Record { get; set; }
            public StampingStatusInfo Metadata { get; set; }
        }
    }

    internal static class SoltecBinaryParser
    {
        private const int HeaderSize = 64;
        private const int RecordSize = 896;

        public static List<Form1.Record_st> Parse(string path)
        {
            var records = new List<Form1.Record_st>();

            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (stream.Length < HeaderSize)
                    throw new InvalidDataException("File nhỏ hơn header 64 byte.");

                byte[] header = ReadExactly(stream, HeaderSize);
                if (Encoding.ASCII.GetString(header, 0, 8) != "CFMLHEAD")
                    throw new InvalidDataException("Header signature không phải CFMLHEAD.");
                if (BitConverter.ToUInt16(header, 8) != HeaderSize)
                    throw new InvalidDataException("Header size không bằng 64.");
                if (header[10] != 0 || header[11] != 3)
                    throw new InvalidDataException("Binary version không được hỗ trợ.");
                if (BitConverter.ToUInt16(header, 12) != RecordSize)
                    throw new InvalidDataException("Record size không bằng 896.");

                int dataOffset = BitConverter.ToUInt16(header, 14);
                if (dataOffset < HeaderSize || dataOffset > stream.Length)
                    throw new InvalidDataException("Record offset nằm ngoài file.");

                long payloadLength = stream.Length - dataOffset;
                if (payloadLength % RecordSize != 0)
                    throw new InvalidDataException("File có record cuối bị thiếu byte.");

                stream.Position = dataOffset;
                while (stream.Position < stream.Length)
                {
                    byte[] buffer = ReadExactly(stream, RecordSize);
                    if (Encoding.ASCII.GetString(buffer, 0, 8) != "CFMLRCRD")
                        throw new InvalidDataException("Record signature không phải CFMLRCRD.");

                    uint expectedCrc = BitConverter.ToUInt32(buffer, 892);
                    if (CalculateCrc32(buffer, 892) != expectedCrc)
                        throw new InvalidDataException("CRC32 không khớp tại vị trí " + (stream.Position - RecordSize) + ".");

                    byte type = buffer[16];
                    if (type != 0 && type != 1)
                        throw new InvalidDataException("Record type không hỗ trợ: " + type + ".");

                    Form1.Record_st record = new Form1.Record_st();
                    record._tolerance = new short[8];
                    record._no = BitConverter.ToUInt16(buffer, 8);
                    record._date = new DateTime(
                        2000 + buffer[10], buffer[11], buffer[12],
                        buffer[13], buffer[14], buffer[15]);
                    record._type = type;
                    record._result = buffer[817];
                    record._selTolerance = buffer[818];
                    for (int i = 0; i < 7; i++)
                        record._tolerance[i] = BitConverter.ToInt16(buffer, 819 + (i * 2));

                    record._cnt = buffer[833];
                    record._max = buffer[834];
                    record._warning = buffer[835];
                    record._good = BitConverter.ToUInt32(buffer, 836);
                    record._bad = BitConverter.ToUInt32(buffer, 840);
                    record._peak = BitConverter.ToUInt16(buffer, 844);
                    record._meas = BitConverter.ToUInt16(buffer, 846);
                    record._T1 = BitConverter.ToInt16(buffer, 848);
                    record._T2 = BitConverter.ToInt16(buffer, 850);
                    record._T3 = BitConverter.ToInt16(buffer, 852);
                    record._TD = BitConverter.ToUInt16(buffer, 854);
                    record._shift = BitConverter.ToInt16(buffer, 856);
                    record._L1 = buffer[858];
                    record._L2 = buffer[859];
                    record._L3 = buffer[860];
                    record._L4 = buffer[861];
                    record._MeasTimeMode = buffer[862];
                    record._Trigger = buffer[863];
                    record._TriggerLevel = BitConverter.ToInt16(buffer, 864);
                    record._TriggerDelay = BitConverter.ToInt16(buffer, 866);
                    record._AutoMeas = BitConverter.ToInt16(buffer, 868);
                    record._Alignment = buffer[870];
                    record._RightAt = buffer[871];
                    record._LeftAt = buffer[872];
                    record._Adaptive = buffer[873];
                    record._Reset = buffer[874];
                    record._T1Start = buffer[875];
                    record._T2Start = buffer[876];
                    record._T3Start = buffer[877];
                    record._T3End = buffer[878];
                    record._TeachSample = buffer[879];

                    if (type == 0)
                    {
                        record._unit = buffer[880];
                        record._calibration = BitConverter.ToUInt16(buffer, 881);
                    }
                    else
                    {
                        record._masterPeak = BitConverter.ToUInt16(buffer, 880);
                        record._cpk = BitConverter.ToInt16(buffer, 882);
                        record._unit = buffer[884];
                        record._calibration = BitConverter.ToUInt16(buffer, 885);
                    }

                    records.Add(record);
                }
            }

            if (records.Count == 0)
                throw new InvalidDataException("File không chứa record.");
            return records;
        }

        private static byte[] ReadExactly(Stream stream, int count)
        {
            byte[] buffer = new byte[count];
            int offset = 0;
            while (offset < count)
            {
                int read = stream.Read(buffer, offset, count - offset);
                if (read <= 0)
                    throw new EndOfStreamException("Không đọc đủ " + count + " byte.");
                offset += read;
            }
            return buffer;
        }

        private static uint CalculateCrc32(byte[] buffer, int length)
        {
            uint crc = UInt32.MaxValue;
            for (int i = 0; i < length; i++)
            {
                byte index = (byte)((crc & 0xFFu) ^ buffer[i]);
                crc = (crc >> 8) ^ CrcTable[index];
            }
            return ~crc;
        }

        private static readonly uint[] CrcTable = BuildCrcTable();

        private static uint[] BuildCrcTable()
        {
            var table = new uint[256];
            const uint polynomial = 0xEDB88320u;
            for (uint i = 0; i < 256; i++)
            {
                uint value = i;
                for (int bit = 0; bit < 8; bit++)
                    value = (value & 1u) == 0 ? value >> 1 : (value >> 1) ^ polynomial;
                table[i] = value;
            }
            return table;
        }
    }
}
