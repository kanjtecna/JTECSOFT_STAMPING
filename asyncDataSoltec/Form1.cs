using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json;

namespace asyncDataSoltec
{
    public partial class Form1 : Form
    {
        string file_path;
        string file_browse;
        string server_path;
        private SoltecPipeline _pipeline;

        static string Machine = System.Environment.MachineName;

        int CheckReadfile,
            RealTime = 0;

        public Form1()
        {
            InitializeComponent();
            timer1.Interval = 100;

            // đọc config.ini
            string configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.ini");

            ConfigReader config = new ConfigReader(configPath);
            file_path = config.Get("path_soltec");
            file_browse = config.Get("path_browse");
            server_path = config.Get("server_path");

            string localDataPath = config.Get("local_data_path");
            if (String.IsNullOrWhiteSpace(localDataPath))
                localDataPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SoltecData");

            string csvPath = config.Get("csv_path");
            if (String.IsNullOrWhiteSpace(csvPath))
                csvPath = Path.Combine(localDataPath, "CSV");

            string connectionString = Environment.GetEnvironmentVariable("JTEC_MAIN_DATABASE");
            if (String.IsNullOrWhiteSpace(connectionString))
            {
                ConnectionStringSettings settings = ConfigurationManager.ConnectionStrings["MainDatabase"];
                connectionString = settings == null ? null : settings.ConnectionString;
            }

            int stableSamples;
            if (!Int32.TryParse(config.Get("stable_samples"), out stableSamples))
                stableSamples = 2;

            int retrySeconds;
            if (!Int32.TryParse(config.Get("retry_interval_seconds"), out retrySeconds))
                retrySeconds = 30;

            WriteLog("path_soltec = " + file_path);
            WriteLog("path_browse = " + file_browse);
            WriteLog("server_path = " + server_path);
            WriteLog("local_data_path = " + localDataPath);
            WriteLog("csv_path = " + csvPath);

            try
            {
                _pipeline = new SoltecPipeline(
                    file_path,
                    server_path,
                    localDataPath,
                    csvPath,
                    Machine,
                    connectionString,
                    stableSamples,
                    retrySeconds);

                timer1.Interval = 100;
            }
            catch (Exception ex)
            {
                WriteLog("Pipeline configuration error: " + ex);
                MessageBox.Show(
                    "Chưa kích hoạt tiếp nhận dữ liệu Soltec. Kiểm tra config.ini và biến môi trường JTEC_MAIN_DATABASE.\r\n\r\n" + ex.Message,
                    "Soltec Data",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }

            Rectangle workingArea = Screen.GetWorkingArea(this);
            this.Location = new Point(
                workingArea.Right - Size.Width,
                workingArea.Bottom - Size.Height
            );

            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.WindowState = FormWindowState.Minimized;

            ProcessSoltecFile();
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            ProcessSoltecFile();
        }

        private void loaddata()
        {
            // Legacy direct-read/delete flow is retired. The rename-first pipeline owns intake.
            ProcessSoltecFile();
        }

        private void timer2_Tick(object sender, EventArgs e) { }

        private void asyncData()
        {
            // The old batch importer wrote directly to STOCKMANAGEMENT.
            // It is intentionally disabled until a separately approved batch workflow is implemented.
            WriteLog("Legacy asyncData batch import was invoked and blocked.");
            MessageBox.Show(
                "Chức năng nhập batch cũ đã được tạm khóa để tránh ghi nhầm database production.\r\nDữ liệu realtime đang được xử lý bằng Rename-first pipeline.",
                "Soltec Data",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState == FormWindowState.Minimized)
            {
                this.Hide();
            }
        }

        private void notifyIcon1_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            this.Show();
            this.WindowState = FormWindowState.Normal;
        }

        public static void ConvertBinToDat(string binFilePath, string datFilePath)
        {
            // Read the binary data from the .bin file
            byte[] binData = File.ReadAllBytes(binFilePath);

            // Optionally, process or modify the binary data if needed
            // For example, if you want to change the data structure or content, do it here

            // Write the binary data to a new .dat file
            File.WriteAllBytes(datFilePath, binData);
        }

        private static bool IsMemcmp(ref byte[] a, ref byte[] b, int size)
        {
            checked
            {
                bool result;
                try
                {
                    int num = size - 1;
                    int num2 = 0;
                    while (true)
                    {
                        if (num2 <= num)
                        {
                            if (a[num2] != b[num2])
                            {
                                result = false;
                                break;
                            }
                            num2++;
                            continue;
                        }
                        result = true;
                        break;
                    }
                }
                catch (Exception ex)
                {
                    result = false;
                }
                return result;
            }
        }

        public class CRC32B
        {
            private uint[] _baseTable;

            /// <summary>
            /// コンストラクタ
            /// </summary>
            /// <remarks>CRC-32テーブルの作成</remarks>
            public CRC32B()
            {
                _baseTable = new uint[256];
                uint num = 3988292384u;
                int num2 = 0;
                checked
                {
                    do
                    {
                        uint num3 = (uint)num2;
                        uint num4 = 0u;
                        do
                        {
                            num3 = (
                                ((unchecked((ulong)num3) & 1uL) == 0L)
                                    ? (num3 >> 1)
                                    : ((num3 >> 1) ^ num)
                            );
                            num4++;
                        } while (num4 <= 7);
                        _baseTable[num2] = num3;
                        num2++;
                    } while (num2 <= 255);
                }
            }

            /// <summary>
            /// CRC-32の算出(計算部のみ分割)
            /// </summary>
            /// <param name="Crc32">CRC-32値の受け取り</param>
            /// <param name="Buffer">対象データ</param>
            /// <param name="BufferLength">対象データのサイズ</param>
            /// <remarks></remarks>
            public void CalcDivide(ref uint Crc32, byte[] Buffer, int BufferLength)
            {
                checked
                {
                    int num = BufferLength - 1;
                    for (int i = 0; i <= num; i++)
                    {
                        byte b = (byte)(Crc32 & 0xFFu);
                        byte b2 = unchecked((byte)(Buffer[i] ^ b));
                        Crc32 = (Crc32 >> 8) ^ _baseTable[b2];
                    }
                }
            }

            /// <summary>
            /// CRC-32の算出
            /// </summary>
            /// <returns>CRC-32値</returns>
            /// <param name="Buffer">対象データ</param>
            /// <param name="BufferLength">対象データのサイズ</param>
            /// <remarks></remarks>
            public uint Calc(byte[] Buffer, int BufferLength)
            {
                uint Crc = uint.MaxValue;
                CalcDivide(ref Crc, Buffer, BufferLength);
                return ~Crc;
            }
        }

        public class Record_st
        {
            public byte _type;

            public ushort _no;

            public DateTime _date;

            public ushort[] _standard;

            public ushort[] _wave;

            public byte _result;

            public byte _selTolerance;

            public short[] _tolerance;

            public byte _cnt;

            public byte _max;

            public byte _warning;

            public uint _good;

            public uint _bad;

            public ushort _peak;

            public ushort _meas;

            public short _T1;

            public short _T2;

            public short _T3;

            public ushort _TD;

            public short _shift;

            public byte _L1;

            public byte _L2;

            public byte _L3;

            public byte _L4;

            public byte _MeasTimeMode;

            public byte _Trigger;

            public short _TriggerLevel;

            public short _TriggerDelay;

            public short _AutoMeas;

            public byte _Alignment;

            public byte _RightAt;

            public byte _LeftAt;

            public byte _Adaptive;

            public byte _Reset;

            public byte _T1Start;

            public byte _T2Start;

            public byte _T3Start;

            public byte _T3End;

            public byte _TeachSample;

            public ushort _standardMax;

            public ushort _waveMax;

            public ushort _masterPeak;

            public short _cpk;

            public byte _unit;

            public ushort _calibration;

            public override string ToString() => $"_no: {_no}";

            public override bool Equals(object obj)
            {
                return obj is Record_st p && p._no == this._no && p._date == this._date;
            }

            public override int GetHashCode()
            {
                return _no.GetHashCode();
            }
        }

        private void label3_Click(object sender, EventArgs e) { }

        [Obsolete("Use SoltecPipeline. Direct legacy SQL writes are disabled.")]
        public static void loadDat(string path)
        {
            throw new NotSupportedException(
                "loadDat cũ đã bị vô hiệu hóa vì ghi trực tiếp STOCKMANAGEMENT. Hãy dùng Rename-first pipeline.");
        }

        private void timer3_Tick(object sender, EventArgs e)
        {
            //DataAccess _ac = new DataAccess();
            //string query = $"DELETE FROM [STOCKMANAGEMENT].[dbo].[temp_report_seltec_dap] WHERE machine = '{Machine}'";
            //string InsertData = string.Format(query);
            //_ac.RunQuery(InsertData);
            //if (File.Exists(file_path))
            //{
            //	string destFilePath = Path.Combine(Directory.GetCurrentDirectory(), "/temp");
            //	if (!Directory.Exists(destFilePath))
            //	{
            //		Directory.CreateDirectory(destFilePath); // Tạo thư mục nếu chưa có
            //	}
            //	destFilePath = Path.Combine(Directory.GetCurrentDirectory(), "temp/temp.bin");
            //	File.Copy(file_path, destFilePath, true);
            //	string csvFilePath = "/temp/output.dat"; // Output CSV file
            //	ConvertBinToDat(destFilePath, csvFilePath);
            //	loadDat(csvFilePath);
            //	File.Delete(csvFilePath);
            //}
        }

        private DateTime GetDateByFileName(string file_path)
        {
            string fileName = Path.GetFileName(file_path);
            string[] words = fileName.Split('_');
            return DateTime.Parse(
                words[4] + "-" + words[3] + "-" + words[2] + " " + words[0] + ":" + words[1]
            );
        }

        private string GetFileNameByFullDate(DateTime date)
        {
            return date.ToString("HH_mm_dd_MM_yyyy") + "_temp.bin";
        }

        private string GetFileNameByDate(DateTime date)
        {
            return date.ToString("dd_MM_yyyy") + "_temp.bin";
        }

        private void button1_Click(object sender, EventArgs e)
        {
            OpenFileDialog openFileDialog1 = new OpenFileDialog
            {
                InitialDirectory = Environment.CurrentDirectory + "\\complete",
                Title = "Browse Text Files",

                CheckFileExists = true,
                CheckPathExists = true,

                DefaultExt = "bin",
                Filter = "bin files (*.bin)|*.bin",
                FilterIndex = 2,
                RestoreDirectory = true,

                ReadOnlyChecked = true,
                ShowReadOnly = true,
            };

            if (openFileDialog1.ShowDialog() == DialogResult.OK)
            {
                txtFilePath.Text = openFileDialog1.FileName;
                string file = openFileDialog1.FileName;
                FileInfo fileInfo = new FileInfo(file);
                string destinationPath = Path.Combine(
                    server_path,
                    fileInfo.LastWriteTime.ToString("dd_MM_yyyy") + ".dat"
                );
                string destFilePath = Path.Combine(
                    Directory.GetCurrentDirectory(),
                    fileInfo.LastWriteTime.ToString("HH_mm_ss_dd_MM_yyyy") + "_temp.dat"
                );
                ConvertBinToDat(file, destFilePath);
                File.Copy(destFilePath, destinationPath, true);
                File.Delete(destFilePath);
                MessageBox.Show(
                    "Đã lấy dữ liệu về server thành công. Đường dẫn: " + destinationPath
                );
            }
        }

        public void checkUpdate()
        {
            try
            {
                #region Update chuong trinh moi (Neu co)
                //Đọc file PathUpdate.txt để lấy đường dẫn
                StreamReader strReader = new StreamReader(
                    File.OpenRead(Directory.GetCurrentDirectory() + @"\PathUpdate.txt")
                );
                string pathsource = strReader.ReadLine();
                strReader.Close();
                string[] getIp = pathsource.Split('\\');
                if (PingToAddress(getIp[2]))
                {
                    string datemodifypathsource = "";
                    string datemodifypathdes = "";
                    //ktra datemodify chuong trinh tren server
                    DateTime modifysource = File.GetLastWriteTime(pathsource);
                    datemodifypathsource = modifysource.ToString();
                    //ktra chuong trinh tai may client
                    //Lay tên chuong trinh hien tai
                    string nameprogram = "";
                    DirectoryInfo diDirectoryInfo = new DirectoryInfo(
                        Directory.GetCurrentDirectory()
                    );
                    FileInfo[] fileInfo = diDirectoryInfo.GetFiles("*.exe");
                    //Duyet cac file
                    for (int i = 0; i < fileInfo.Length; i++)
                    {
                        if (fileInfo[i].Name.ToString() != "AutoUpdate.exe")
                        {
                            nameprogram = fileInfo[i].Name.ToString();
                            break;
                        }
                    }
                    DateTime modifydes = File.GetLastWriteTime(
                        Directory.GetCurrentDirectory() + @"\" + nameprogram
                    );
                    datemodifypathdes = modifydes.ToString();
                    if (modifysource > modifydes) //Neu datemodify khác nhau thì chay chuong trình copy file lên và thoát chuong trình
                    {
                        DialogResult dialogResult = MessageBox.Show(
                            "Đã có phiên bản mới, bạn có muốn cập nhật?",
                            "Cập nhật",
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Information
                        );
                        if (dialogResult == DialogResult.Yes)
                        {
                            ////chay chuong trình copy
                            System.Diagnostics.Process.Start(
                                Directory.GetCurrentDirectory() + @"\" + "AutoUpdate.exe"
                            );
                            Application.Exit();
                            foreach (Process clsProcess in Process.GetProcesses())
                            {
                                if (clsProcess.ProcessName.Equals("asyncDataSoltec"))
                                {
                                    clsProcess.Kill();
                                    break;
                                }
                            }
                        }
                    }
                }
                #endregion
            }
            catch { }
        }

        public static bool PingToAddress(string IP)
        {
            try
            {
                System.Net.NetworkInformation.Ping PingSender =
                    new System.Net.NetworkInformation.Ping();
                int TimeOut = 120;
                string PingData = "aaaa";
                byte[] Buffer = System.Text.Encoding.ASCII.GetBytes(PingData);
                PingReply PingReply = PingSender.Send(IP, TimeOut, Buffer);
                if (PingReply.Status == IPStatus.Success)
                {
                    return true;
                }
                else
                {
                    return false;
                }
            }
            catch
            {
                return false;
            }
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            checkUpdate();
        }

        private void pictureBox1_Click(object sender, EventArgs e) { }

        private void openFileDialog1_FileOk(object sender, CancelEventArgs e) { }

        private void button2_Click_1(object sender, EventArgs e)
        {
            Rectangle workingArea = Screen.GetWorkingArea(this);
            this.Location = new Point(
                workingArea.Right - Size.Width,
                workingArea.Bottom - Size.Height
            );

            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.WindowState = FormWindowState.Minimized;

            if (File.Exists(file_path))
            {
                if (CheckReadfile == 0)
                {
                    CheckReadfile = 1;
                    ProcessSoltecFile();
                }
                else
                {
                    CheckReadfile = 0;
                }
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            MessageBox.Show(
                "Chức năng batch cũ đã được khóa trong bản nâng cấp. Không file nào bị xóa bởi thao tác này.",
                "Soltec Data",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        public class ConfigReader
        {
            private Dictionary<string, string> values = new Dictionary<string, string>();

            public ConfigReader(string path)
            {
                if (!File.Exists(path))
                    return;

                foreach (var line in File.ReadAllLines(path))
                {
                    if (string.IsNullOrWhiteSpace(line))
                        continue;
                    if (line.StartsWith("#"))
                        continue;

                    var parts = line.Split('=');
                    if (parts.Length == 2)
                        values[parts[0].Trim()] = parts[1].Trim();
                }
            }

            public string Get(string key)
            {
                return values.ContainsKey(key) ? values[key] : "";
            }
        }

        private void ProcessSoltecFile()
        {
            if (_pipeline == null)
                return;

            _pipeline.Poll();
        }

        private void WriteLog(string message)
        {
            try
            {
                string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app_log.txt");

                string log = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " | " + message;

                File.AppendAllText(logPath, log + Environment.NewLine);
            }
            catch { }
        }
    }
}
