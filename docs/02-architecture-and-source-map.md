# 02 — Kiến trúc và bản đồ source

## Nền tảng mục tiêu

Giữ nguyên V1: Windows Forms, .NET Framework 4.8, AsyncDataSoltec.sln và project asyncDataSoltec. Soltec tiếp tục tạo file temp.bin như cách hiện tại. Không chuyển sang .NET 8 và không lấy V3 làm nền tảng.

## Kiến trúc nâng cấp mục tiêu

Soltec Pro-Lite
→ temp.bin
→ Timer1 100 ms + startup processing
→ stable local snapshot
→ SoltecBinaryParser (ReadExactly + header/record/CRC validation)
→ StampingStatusRepository (Dapper SELECT SmartManagement)
→ MetadataMatcher (TimeInput <= từng record._date)
→ StampingDataRepository (Dapper transaction, jtecweb2)
→ CSV exporter
→ Server archive queue/retry.

SmartManagement chỉ là nguồn đọc metadata. Tất cả ghi dữ liệu thử nghiệm trong app đi tới jtecweb2.

## Quan hệ component mục tiêu

| Thành phần | Trách nhiệm |
|---|---|
| Program.cs | Mutex, WinForms startup, exception handler |
| Form1 | UI, Timer, điều phối worker |
| Config | Database connection và absolute paths |
| SnapshotService | CopyStableFile, fingerprint, local snapshot |
| SoltecBinaryParser | Parse toàn file và trả Record_st list |
| StampingStatusRepository | Dapper query theo Machine/time range |
| MetadataMatcher | Ghép status với từng record theo phương án B |
| StampingDataRepository | Dapper parameters, transaction vào jtecweb2 |
| CsvExportService | CSV idempotent |
| ServerArchiveService | Upload .upload, verify, finalize |
| RecoveryService | Tiếp tục state dang dở sau restart |
| LocalLogger | Lưu lỗi/trạng thái local |

Đây là kiến trúc mục tiêu; chưa phải code hiện tại. Tách dần các service, không rewrite toàn dự án.

## Source hiện tại

| File | Vai trò |
|---|---|
| Program.cs | Entry point, Mutex, UI ThreadException |
| Form1.cs | Timer, I/O, parser, SQL, update |
| Form1.Designer.cs | Controls, Timer, NotifyIcon, event wiring |
| DataAccess.cs | Raw SqlClient helper, cần thay bằng Dapper repository |
| config.ini | path_soltec, path_browse, server_path |
| App.config | .NET Framework 4.8 và appSettings cũ |
| asyncDataSoltec.csproj | Project .NET Framework 4.8, NuGet references |

## Methods trọng tâm

- Form1() đọc config và gọi ProcessSoltecFile ngay.
- timer1_Tick gọi ProcessSoltecFile.
- ProcessSoltecFile là automatic pipeline.
- ConvertBinToDat copy nguyên bytes, không parse.
- loadDat parse và ghi temp_report_seltec_dap.
- asyncData batch import ghi ReportSeltec_DAP.
- Record_st là DTO binary.
- CRC32B kiểm tra CRC.
- checkUpdate kiểm tra updater.

## Các thay đổi kiến trúc bị loại trừ

- Không dùng CLRMD/MemoryReaderHelper.
- Không chuyển sang .NET 8.
- Không chuyển sang database jtecweb2 schema của V3.
- Không thêm SV metadata vào ReportSeltec_DAP.
- Không triển khai Excel trong đợt này.
