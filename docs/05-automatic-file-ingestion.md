# 05 — Pipeline tự động: Rename-first, retry và archive

## Quyết định tiếp nhận file

Soltec hiện xuất một file cố định: `path_soltec` (mặc định `C:\Soltec\Pro-Lite\temp.bin`). Owner yêu cầu triển khai theo giả định Soltec đóng file sau mỗi lần ghi và sẽ tạo lại `temp.bin` khi file cũ được rename.

**Ứng dụng không copy rồi xóa temp.bin và không xử lý trực tiếp file có tên temp.bin.** Ứng dụng tiếp nhận từng thế hệ file bằng cách rename trong chính thư mục nguồn, cùng volume.

Ví dụ:

```text
C:\Soltec\Pro-Lite\temp.bin
  -> C:\Soltec\Pro-Lite\20260505_103015_482_JTC-NA041_a81f42c3_temp.bin

Soltec tạo lại:
C:\Soltec\Pro-Lite\temp.bin
```

Token GUID ngắn giúp tránh trùng tên khi nhiều lần xuất có cùng timestamp. Tên file được giữ nguyên xuyên suốt các bước retry và archive.

## Pipeline

1. Form khởi động gọi Poll ngay; Timer1 được đặt tường minh 100 ms.
2. Poll chỉ đọc nhanh FileInfo; cần ít nhất hai lần quan sát liên tiếp có cùng Length và LastWriteTimeUtc.
3. Mở temp.bin bằng FileStream Read với FileShare.Delete. Cách này không cho phép một writer khác tiếp tục ghi, nhưng cho phép rename khi handle guard còn mở.
4. Trong lúc giữ guard, gọi File.Move từ temp.bin sang tên duy nhất cùng thư mục. Nếu file đang được Soltec mở/ghi hoặc rename thất bại, giữ nguyên nguồn và retry ở poll sau.
5. Sau rename, reset bộ đếm ổn định. Tên temp.bin được giải phóng để Soltec tạo file kế tiếp.
6. Queue file đã rename sang một worker tuần tự nền; Timer1 không parse, query SQL, xuất CSV hoặc upload.
7. Parser mở file đã rename, dùng ReadExactly và xác minh header, offset, record size, record signature, type, DateTime và CRC32.
8. Dapper query metadata một round-trip theo Machine và min/max Record_st._date; lưu SVMetadataID cùng sáu SV fields. Không có metadata phù hợp thì bảy cột SV để NULL.
9. Ghi toàn bộ records trong một transaction vào jtecweb2.dbo.temp_report_seltec_dap; idempotency theo machine + no + created_at.
10. Xuất một CSV UTF-8 riêng theo tên snapshot; retry tái tạo cùng file, không append trùng.
11. Copy binary lên server dưới đuôi .upload, xác minh SHA-256, rename .upload thành file cuối trong Complete.
12. Nếu SQL/CSV/archive thất bại, giữ file trong local InComplete để retry. Binary không hợp lệ chuyển local Error.

## Recovery

Khi startup và theo chu kỳ cấu hình, quét:
- Các file đã rename còn nằm ở thư mục Pro-Lite (ứng dụng có thể đã tắt sau rename).
- `local_data_path\InComplete`.
- `local_data_path\PendingUpload`.

Retry dùng cùng tên snapshot; SQL chống ghi trùng, CSV được tái tạo và archive kiểm tra hash trước khi finalize. Không xóa source nếu archive chưa được xác minh.

## Cấu hình

- `path_soltec`: đường dẫn đầy đủ đến temp.bin.
- `server_path`: gốc archive server.
- `local_data_path`: nơi giữ InComplete/Error.
- `csv_path`: nơi xuất CSV theo từng snapshot.
- `stable_samples`: mặc định 2 lần poll.
- `retry_interval_seconds`: mặc định 30 giây.

## Giới hạn/điều kiện nghiệm thu

Rename-first dựa trên giả định Soltec đóng file sau lần ghi và mở/tạo lại temp.bin theo path sau khi rename. FileShare.Delete guard giúp từ chối rename nếu handle đang mở không cho phép thao tác tương ứng. Tuy vậy, cần kiểm thử thực tế bằng cách rename file, tiếp tục thao tác Pro-Lite và xác nhận temp.bin mới xuất hiện, file cũ không đổi. Nếu Soltec tiếp tục ghi vào file đã rename hoặc không tạo file mới, không đưa build này vào máy sản xuất; chuyển sang snapshot-copy an toàn hoặc cơ chế xuất file riêng được Soltec hỗ trợ.

Timer 100 ms là tần suất kiểm tra, không bảo đảm bắt được file nếu Soltec tạo rồi thay thế nhiều thế hệ trong thời gian ngắn hơn khả năng tiếp nhận.
