# 03 — Cấu hình và đường dẫn dữ liệu

## Cấu hình paths

Các path được đọc từ config.ini, phải là absolute path và không phụ thuộc CurrentDirectory.

| Key | Ý nghĩa |
|---|---|
| path_soltec | Đường dẫn đầy đủ đến C:\Soltec\Pro-Lite\temp.bin |
| path_browse | Thư mục Pro-Lite |
| server_path | Root archive; Complete/{Machine}/yyyy-MM |
| local_data_path | Local root chứa InComplete và Error |
| csv_path | Root CSV; mỗi renamed BIN có CSV riêng |
| stable_samples | Số poll liên tiếp cùng Length và LastWriteTimeUtc; mặc định 2 |
| retry_interval_seconds | Chu kỳ retry/recovery local; mặc định 30 giây |

Timer1 được đặt tường minh 100 ms ở Designer và runtime. retry_interval_seconds không thay Timer1.

## Rename-first file states

- Khi temp.bin ổn định, ứng dụng rename trong cùng thư mục/volume thành yyyyMMdd_HHmmss_fff_MACHINE_GUID_temp.bin.
- File đã rename được xử lý tuần tự trong background worker.
- local_data_path\InComplete\{Machine}\yyyy-MM: SQL/CSV/archive lỗi tạm thời; retry sau restart.
- local_data_path\Error\{Machine}\yyyy-MM: binary không hợp lệ, giữ để điều tra.
- server_path\Complete\{Machine}\yyyy-MM: binary đã archive và SHA-256 verified.
- Không xóa, move hoặc parse trực tiếp file mang tên temp.bin cố định.

## CSV

csv_path\{claimed-file-name}.csv. Mỗi file đã rename có một CSV UTF-8 riêng; retry tái tạo cùng file, không append duplicate.

## MainDatabase connection string

Connection string logic tên MainDatabase có Initial Catalog=jtecweb2.
- Ưu tiên environment variable máy JTEC_MAIN_DATABASE.
- Nếu không có, dùng ConfigurationManager.ConnectionStrings["MainDatabase"].
- Code từ chối khởi chạy pipeline nếu catalog khác jtecweb2.
- Login cần quyền write jtecweb2 và SELECT SmartManagement.
- Password không lưu trong Git, config.ini, App.config hoặc log.
- SmartManagement query dùng tên ba phần; owner xác nhận hai database cùng SQL Server instance.

## App.config và config.ini

App.config giữ runtime .NET Framework 4.8 và connectionStrings/MainDatabase rỗng làm fallback. config.ini chứa paths và retry settings. Không đặt password vào config.ini.

## BaseDirectory và CurrentDirectory

- BaseDirectory là folder executable/config.
- CurrentDirectory có thể thay đổi bởi shortcut/updater.
- Paths quan trọng lấy từ config.ini absolute path.

## Checklist triển khai

- path_soltec là temp.bin thật của Pro-Lite; folder cho phép rename.
- Soltec đóng file sau khi ghi và tạo lại temp.bin sau rename; phải nghiệm thu tại máy.
- local_data_path đủ dung lượng/quyền ghi.
- server_path có quyền ghi; server offline thì binary giữ local InComplete.
- csv_path có quyền ghi.
- JTEC_MAIN_DATABASE trỏ jtecweb2.
- Login có quyền write target và SELECT SmartManagement.
- Source metadata ID là numeric convert được bigint trước migration.
- Machine mapping khớp Environment.MachineName.
\n<!-- Rename-first implementation config -->\n