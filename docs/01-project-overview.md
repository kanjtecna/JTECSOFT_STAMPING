# 01 — Tổng quan dự án

## Mục đích

JTECSOFT_STAMPING là ứng dụng Windows Forms chạy trên máy Windows có cài Soltec Pro-Lite. Ứng dụng thu thập file nhị phân do Soltec tạo ra, kiểm tra cấu trúc header/record, giải mã dữ liệu đo/kiểm tra và ghi vào SQL Server để các hệ thống báo cáo sử dụng.

Tên máy Windows lấy từ Environment.MachineName được lưu cùng dữ liệu để nhận diện nguồn.

## Công nghệ baseline V1

| Thành phần | Giá trị |
|---|---|
| Ngôn ngữ | C# |
| UI | Windows Forms |
| Runtime | .NET Framework 4.8 |
| Project format | MSBuild cũ, không phải SDK-style |
| Solution | AsyncDataSoltec.sln |
| Project | asyncDataSoltec/asyncDataSoltec.csproj |
| Output | WinExe |
| Data access hiện tại | ADO.NET / System.Data.SqlClient |
| JSON | Newtonsoft.Json 13.0.3 |
| Input mặc định | C:\Soltec\Pro-Lite\temp.bin |

**Kế hoạch nâng cấp đã được owner xác nhận:** giữ WinForms/.NET Framework 4.8 nhưng bổ sung Dapper tương thích net48. Không chuyển sang .NET 8.

## Database: phân biệt code hiện tại và target nâng cấp

- Source V1 tại snapshot được khảo sát đang hard-code database STOCKMANAGEMENT.
- Đợt nâng cấp được xác nhận sẽ chuyển mọi thao tác ghi dữ liệu ứng dụng sang database thử nghiệm jtecweb2.
- SmartManagement chỉ là database nguồn SELECT metadata.
- Không ghi dữ liệu thử nghiệm vào STOCKMANAGEMENT production.
- Connection string trung tâm phải trỏ jtecweb2; xem 13-approved-architecture-and-decisions.md.
- Không ghi đè source behavior bằng cách giả định việc chuyển database đã được triển khai; code hiện tại chưa được sửa.

## Chức năng hiện tại trong V1

1. Tự động theo dõi file temp.bin qua ProcessSoltecFile().
2. Copy nguyên bytes từ .bin sang .dat.
3. Parse header CFMLHEAD và record CFMLRCRD, kiểm tra CRC32.
4. Ghi automatic pipeline vào temp_report_seltec_dap qua loadDat().
5. Có batch parser/import riêng asyncData() ghi vào ReportSeltec_DAP.
6. Có Browse file .bin để copy file lên thư mục server.
7. Có checkUpdate() đọc PathUpdate.txt và khởi chạy AutoUpdate.exe.
8. Minimize-to-tray bằng NotifyIcon; đây không phải Windows Service.

## Yêu cầu nâng cấp đã xác nhận

- Giữ V1 làm baseline.
- Timer1 100 ms và xử lý file ngay khi startup.
- Kế thừa stable snapshot, ReadExactly, transaction, parameterized SQL và retry từ V2.
- Dùng Dapper trong .NET Framework 4.8.
- Metadata lấy từ SmartManagement.dbo.Control_ProgramStamping_Status theo phương án B: TimeInput mới nhất nhưng không vượt quá thời điểm từng Soltec record.
- Chỉ thêm sáu cột SV vào jtecweb2.dbo.temp_report_seltec_dap; Machine dùng cột machine hiện hữu.
- Chỉ xuất CSV; Excel chưa triển khai.
- Không dùng CLRMD/MemoryReaderHelper của V3.

Chi tiết quyết định và TODO: xem 13-approved-architecture-and-decisions.md và 14-implementation-todo.md.

## Phạm vi repository

Snapshot được khảo sát có một solution và một project WinForms. Không thấy:
- Test project hoặc test fixtures.
- DDL/schema SQL đầy đủ, migration hoặc seed data.
- Đặc tả binary chính thức từ Soltec.
- Project worker/service riêng.
- Source AutoUpdate.exe.
- Source các hệ thống downstream đọc dữ liệu.

Do đó tài liệu mô tả code đang làm gì và phân biệt rõ với target upgrade đã được owner duyệt; không tự xác nhận schema SQL hoặc ý nghĩa toàn hệ thống.

## Thuật ngữ

| Thuật ngữ | Ý nghĩa |
|---|---|
| Soltec | Phần mềm/thiết bị nguồn tạo file nhị phân. |
| temp.bin | File đầu vào được cấu hình ở path_soltec. |
| .dat | File copy nguyên bytes từ .bin; không phải text/CSV đã convert. |
| CFMLHEAD | Magic header parser hiện tại chấp nhận. |
| CFMLRCRD | Magic record parser hiện tại chấp nhận. |
| Record_st | DTO của record đã giải mã. |
| loadDat() | Parser automatic pipeline; ghi staging table. |
| asyncData() | Parser/import hàng loạt độc lập; ghi ReportSeltec_DAP. |
| Machine | Tên máy Windows chạy ứng dụng. |
| SV fields | Sáu metadata fields bổ sung theo yêu cầu owner. |

## Source snapshot

- Branch: main
- Commit code V1 được đọc: 955cbb86e94de8b320980c82a3a5a8072ecb05ff
- Ngày khảo sát: 14-12-2026

Trước khi sửa code, phải xác nhận branch/commit hiện tại và so sánh source với snapshot này.