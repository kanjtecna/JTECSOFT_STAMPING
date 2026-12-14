# 01 — Tổng quan dự án

## Mục đích

JTECSOFT_STAMPING là ứng dụng Windows Forms chạy trên máy Windows có cài Soltec Pro-Lite. Ứng dụng thu thập file nhị phân do Soltec tạo ra, kiểm tra cấu trúc header/record, giải mã dữ liệu đo/kiểm tra và ghi vào SQL Server để các hệ thống báo cáo sử dụng.

Tên máy Windows lấy từ Environment.MachineName được ghi cùng dữ liệu để nhận diện nguồn.

## Công nghệ

| Thành phần | Giá trị quan sát từ source |
|---|---|
| Ngôn ngữ | C# |
| UI | Windows Forms |
| Runtime | .NET Framework 4.8 |
| Project format | MSBuild cũ, không phải SDK-style |
| Solution | AsyncDataSoltec.sln |
| Project | asyncDataSoltec/asyncDataSoltec.csproj |
| Output | WinExe |
| Data access | ADO.NET / System.Data.SqlClient |
| Database | SQL Server, database STOCKMANAGEMENT |
| JSON | Newtonsoft.Json 13.0.3 |
| Input mặc định | C:\Soltec\Pro-Lite\temp.bin |

## Chức năng chính

1. Tự động theo dõi file temp.bin qua ProcessSoltecFile().
2. Copy nguyên bytes từ .bin sang .dat.
3. Parse header CFMLHEAD và record CFMLRCRD, kiểm tra CRC32.
4. Ghi automatic pipeline vào temp_report_seltec_dap qua loadDat().
5. Có batch parser/import riêng asyncData() ghi vào ReportSeltec_DAP.
6. Có Browse file .bin để copy file lên thư mục server.
7. Có checkUpdate() đọc PathUpdate.txt và khởi chạy AutoUpdate.exe.
8. Minimize-to-tray bằng NotifyIcon; đây không phải Windows Service.

## Phạm vi repository

Snapshot được khảo sát có một solution và một project WinForms. Không thấy:
- Test project hoặc test fixtures.
- DDL/schema SQL, migration hoặc seed data.
- Đặc tả binary chính thức từ Soltec.
- Project worker/service riêng.
- Source AutoUpdate.exe.
- Source các hệ thống downstream đọc dữ liệu.

Do đó, tài liệu mô tả code đang làm gì; không tự xác nhận ý nghĩa nghiệp vụ toàn hệ thống hoặc schema SQL.

## Thuật ngữ

| Thuật ngữ | Ý nghĩa trong project |
|---|---|
| Soltec | Phần mềm/thiết bị nguồn tạo file nhị phân. |
| temp.bin | File đầu vào được cấu hình ở path_soltec. |
| .dat | File copy nguyên bytes từ .bin; không phải text/CSV đã convert. |
| CFMLHEAD | Magic header mà parser hiện tại chấp nhận. |
| CFMLRCRD | Magic record mà parser hiện tại chấp nhận. |
| Record_st | DTO của record đã giải mã. |
| loadDat() | Parser của automatic pipeline; ghi staging table. |
| asyncData() | Parser/import hàng loạt độc lập; ghi ReportSeltec_DAP. |
| Machine | Tên máy Windows chạy ứng dụng. |
| complete | Folder chứa .bin được chuyển tới trong batch import. |

## Source snapshot

- Branch: main
- Commit code được đọc: 955cbb86e94de8b320980c82a3a5a8072ecb05ff
- Ngày khảo sát: 14-12-2026

Trước khi sửa code, phải xác nhận commit hiện tại và kiểm tra các method được nhắc đến có còn giống snapshot này hay không.
