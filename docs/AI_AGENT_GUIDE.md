# AI Agent Guide — JTECSOFT_STAMPING

Đây là trang điều hướng. Hợp đồng triển khai hiện tại nằm trong 13-approved-architecture-and-decisions.md và 14-implementation-todo.md.

## Trình tự bắt buộc

1. Đọc README.md.
2. Đọc 13-approved-architecture-and-decisions.md.
3. Đọc 14-implementation-todo.md.
4. Đọc file chuyên đề của task.
5. Kiểm tra branch, commit, git status và diff.
6. Chỉ sửa source khi owner cho phép bắt đầu implementation.

## Quyết định owner đã xác nhận

- Giữ V1: WinForms, .NET Framework 4.8.
- Timer1 100 ms, xử lý ngay khi khởi động; không lấy chu kỳ 1 giờ của V2.
- Dùng Dapper nhưng không nâng .NET lên 8.
- Ghi dữ liệu thử nghiệm vào jtecweb2; không ghi STOCKMANAGEMENT production.
- Một connection string trung tâm trỏ jtecweb2; đọc SmartManagement bằng tên database 3 phần nếu cùng SQL Server instance.
- Metadata ghép phương án B theo từng record: latest TimeInput <= Record_st._date.
- Chỉ thêm SVMetadataID + sáu cột SV vào dbo.temp_report_seltec_dap.
- Machine dùng cột machine hiện hữu; không thêm SVMachine.
- Chỉ xuất CSV; chưa Excel.
- Không dùng CLRMD/MemoryReaderHelper.
- Không sửa schema SmartManagement và không tạo index trên đó.

## Các ràng buộc bắt buộc

- Timer1 phải đặt Interval = 100 ms tường minh.
- Timer1 100 ms chỉ theo dõi file ổn định và rename-first; worker tuần tự thực hiện parse/SQL/CSV/archive nền.
- Rename temp.bin trong cùng thư mục thành file có timestamp + Machine + token duy nhất; chỉ xử lý file đã rename.
- Parser dùng ReadExactly-style, validate header/record/type/CRC.
- Metadata query batch theo khoảng thời gian file, không query từng record.
- Transaction theo toàn file; retry idempotent.
- SQL parameterized; connection string tập trung.
- SQL source query lỗi: giữ snapshot và retry, không coi là no metadata.
- Không xóa temp.bin cố định. Chỉ tiếp nhận bằng File.Move khi file ổn định, không còn writer đang mở theo FileShare guard.
- Tất cả SQL write cũ phải được rà soát và chuyển khỏi STOCKMANAGEMENT/DatabaseRepairPart.
- Exception logging chuyển local nếu chưa xác nhận bảng log trong jtecweb2.

## Điểm còn cần xác minh

- jtecweb2 và SmartManagement có cùng SQL Server instance không.
- dbo.ReportSeltec_DAP có tồn tại trong jtecweb2 nếu batch import còn dùng không.
- Khi query thành công nhưng không có metadata tại record time: đề xuất lưu record với SV fields NULL và cảnh báo; cần owner chốt.
- Soltec có tạo lại temp.bin và ngừng ghi vào generation đã rename hay không: owner yêu cầu triển khai với giả định có; phải nghiệm thu trên máy trước production.
- CSV dùng một file cho mỗi snapshot, retry tái tạo cùng file để không append trùng.

## Liên kết tài liệu

- Architecture/decisions: 13-approved-architecture-and-decisions.md
- TODO: 14-implementation-todo.md
- Config: 03-configuration.md
- Lifecycle: 04-app-lifecycle-and-ui.md
- Snapshot: 05-automatic-file-ingestion.md
- Binary: 06-soltec-binary-format.md
- Dapper/database: 07-database-and-data-access.md
- CSV: 08-manual-import-and-update.md
- Validation: 12-validation-and-roadmap.md

**Trạng thái hiện tại:** implementation đang được thực hiện trên nhánh feature/stamping-rename-first. Không có migration tự động; SQL script phải được DBA/owner kiểm tra và chạy riêng trên jtecweb2. Build và kiểm thử trên máy Soltec là gate bắt buộc trước production.
