# 03 — Cấu hình và đường dẫn dữ liệu

## Nguồn cấu hình runtime

Form1 constructor đọc config.ini tại AppDomain.CurrentDomain.BaseDirectory. Ba biến được nạp:
- file_path ← path_soltec
- file_browse ← path_browse
- server_path ← server_path

Cấu hình sample trong repository:

    path_soltec=C:\Soltec\Pro-Lite\temp.bin
    path_browse=C:\Soltec\Pro-Lite
    server_path=C:\Soltec\AsyncData

## Ý nghĩa key

| Key | Ý nghĩa | Sử dụng hiện tại |
|---|---|---|
| path_soltec | Đường dẫn đầy đủ tới file Soltec đang theo dõi. | ProcessSoltecFile() |
| path_browse | Đường dẫn gốc Soltec. | Được đọc và log vào file_browse; chưa thấy sử dụng tiếp. |
| server_path | Thư mục nhận .dat và folder AsyncData. | Automatic pipeline và Browse |

## ConfigReader

Class ConfigReader trong Form1.cs:
- File không tồn tại: không nạp key.
- Bỏ qua dòng rỗng và dòng bắt đầu bằng #.
- Tách theo dấu =, chỉ nhận đúng hai phần.
- Trim key/value.
- Key không tồn tại trả chuỗi rỗng.

Giới hạn: giá trị chứa dấu = bị bỏ qua; parser không hỗ trợ đầy đủ cú pháp INI chuẩn, section, quote hoặc inline comment.

## App.config

App.config khai báo .NET Framework 4.8 và các appSettings path_soltec/path_browse. Tuy nhiên Form1 lấy các path từ config.ini; không coi App.config là nguồn cấu hình path đang hoạt động nếu chưa thay đổi code.

## Đường dẫn automatic pipeline

Với LastWriteTime của input là T:

| Mục | Đường dẫn |
|---|---|
| Input | path_soltec |
| Temp | CurrentDirectory\HH_mm_ss_dd_MM_yyyy_temp.dat |
| Daily output | destinationFolder\dd_MM_yyyy.dat |
| Archive copy | destinationFolder\AsyncData\HH_mm_ss_dd_MM_yyyy {Machine}.dat |

Nếu tạo server_path gặp exception, ProcessSoltecFile() dùng fallback CurrentDirectory\AsyncData. Sau đó code còn tạo folder con AsyncData, có thể thành CurrentDirectory\AsyncData\AsyncData.

Daily output được copy với overwrite = true; không phải append file.

## BaseDirectory và CurrentDirectory

Cần phân biệt:
- AppDomain.CurrentDomain.BaseDirectory: dùng đọc config.ini, ghi app_log.txt.
- Directory.GetCurrentDirectory(): dùng temp files, batch import và folder complete.

Hai path có thể khác nhau khi chạy qua shortcut, Task Scheduler hoặc updater.

## Checklist triển khai

1. Đặt config.ini cạnh executable.
2. Tài khoản chạy app có quyền đọc và xóa file path_soltec.
3. Có quyền tạo/overwrite file tại server_path.
4. Có quyền tạo complete và temp file trong working directory.
5. Kiểm tra SQL connectivity và quyền DB.
6. Không commit secret hoặc credential thật.

## Cần xác minh với owner

- Soltec luôn ghi cùng path hay có thể thay đổi?
- Server path là local disk hay network share?
- Khi share mất kết nối, fallback local có được chấp nhận không và ai sync lại?
- Có cần archive toàn bộ input không?
- Cơ chế startup có làm working directory thay đổi không?
