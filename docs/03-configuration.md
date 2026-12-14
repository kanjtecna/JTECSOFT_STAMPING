# 03 — Cấu hình và đường dẫn dữ liệu

## Mục tiêu

Một nơi cấu hình tập trung cho database và các đường dẫn. Không hard-code paths trong Form1/service.

## Paths cần cấu hình

| Key dự kiến | Ý nghĩa |
|---|---|
| path_soltec | File nguồn Soltec, hiện là C:\Soltec\Pro-Lite\temp.bin |
| path_browse | Folder gốc Pro-Lite nếu Browse còn cần |
| local_data_path | Root snapshot/state local |
| server_path | Root archive trên network share |
| csv_path | Root lưu CSV |
| machine_name | Optional override; mặc định Environment.MachineName |
| timer1_interval | Giữ 100 ms |
| recovery_interval | Chu kỳ retry/recovery độc lập, không thay Timer1 |

Tên key có thể được chuẩn hóa khi code nhưng mọi đường dẫn phải có cấu hình rõ ràng và dùng absolute paths.

## Local data structure

local_data_path/
- Pending/
- Processing/
- PendingCsv/
- PendingUpload/
- Complete/
- InComplete/
- Error/
- State/

Snapshot có tên duy nhất và manifest ghi state, hash, retry/error.

## Server archive

server_path/{Machine}/yyyy-MM/dd/ chứa binary snapshot nguyên bản. Upload bằng file .upload rồi verify/finalize. Không overwrite file đã tồn tại; trùng content thì nhận diện đã có, khác content thì tạo tên mới.

## CSV

csv_path/{Machine}/yyyy-MM/{Machine}_yyyy-MM-dd.csv. CSV chỉ là output; cần chống trùng khi retry.

## MainDatabase connection string

Dùng một connection string trung tâm có tên MainDatabase và Initial Catalog = jtecweb2 trong môi trường test.

- Ghi bằng tên bảng dbo.TableName để phụ thuộc database catalog hiện tại.
- Đọc metadata bằng tên database 3 phần SmartManagement.dbo.Control_ProgramStamping_Status.
- Một connection string chỉ hoạt động nếu jtecweb2 và SmartManagement cùng SQL Server instance và login có quyền SELECT SmartManagement.
- Nếu khác instance, một connection string không đủ; phải có hai connection strings hoặc phương án được DBA duyệt.

Không ghi password vào Git, docs hoặc log. Khi đưa vào production sau này, đổi MainDatabase connection string theo quy trình phê duyệt.

## App.config và config.ini

V1 hiện đọc config.ini cho paths; App.config khai báo .NET Framework 4.8 và appSettings cũ. Khi triển khai cần thống nhất một nguồn cấu hình path, tránh hai file lệch nhau. Connection string lấy qua ConfigurationManager.ConnectionStrings["MainDatabase"].

## BaseDirectory và CurrentDirectory

- BaseDirectory: folder executable/config.
- CurrentDirectory: có thể thay đổi bởi shortcut/updater.
- Paths dữ liệu quan trọng không được dựa CurrentDirectory ngầm.

## Checklist

- path_soltec tồn tại và có quyền đọc.
- local_data_path đủ dung lượng/quyền ghi.
- server_path có quyền ghi; offline vẫn giữ local.
- csv_path có quyền ghi.
- MainDatabase trỏ jtecweb2.
- Login có quyền ghi target và SELECT SmartManagement.
- Machine mapping khớp Environment.MachineName.
