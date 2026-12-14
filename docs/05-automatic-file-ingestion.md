# 05 — Pipeline tự động và bảo toàn snapshot

## Mục tiêu

Giữ V1, Timer1 100 ms, xử lý ngay khi startup. Kế thừa stable snapshot, retry và archive của V2.

## Pipeline mục tiêu

1. Startup và Timer1 phát hiện path_soltec.
2. Timer1 đọc fingerprint nhanh, dùng single-flight gate.
3. Snapshot worker kiểm tra source ổn định, copy vào local temp.
4. Kiểm tra length và LastWriteTimeUtc trước/sau copy.
5. Đưa snapshot vào Pending với tên duy nhất.
6. Parser đọc snapshot, không đọc source đang được Soltec ghi.
7. Dapper query metadata theo khoảng thời gian file.
8. Ghép metadata từng record.
9. Ghi tất cả record file vào jtecweb2 trong một transaction.
10. Đánh dấu SQL success.
11. Xuất CSV idempotent.
12. Đưa file vào PendingUpload và upload raw snapshot lên server.
13. Complete khi các công đoạn bắt buộc hoàn tất.
14. Recovery worker tiếp tục state dở sau restart.

## Timer1

100 ms, không phải 1 giờ. Startup xử lý ngay. Timer1 không chạy parser/SQL/upload nặng. 100 ms là chuẩn tạm thời theo xác nhận owner; phải kiểm thử với tốc độ ghi file thực tế của Soltec.

## CopyStableFile

Kế thừa V2:
- Đọc file length và LastWriteTimeUtc trước copy.
- Copy vào local temp.
- Đọc lại source length và LastWriteTimeUtc.
- Nếu source thay đổi thì bỏ snapshot tạm và thử lại.
- Có thể so sánh hash/nội dung để tránh snapshot lặp.

## Không xóa nhầm source

Chỉ xóa source nếu nghiệp vụ Soltec xác nhận app được phép delete. Trước khi xóa phải kiểm tra source vẫn là đúng generation đã snapshot. Nếu source đã cập nhật sau snapshot, không xóa bản mới. Đây là điểm cần xác minh vì V1 hiện xóa temp.bin sau loadDat.

## State

| State | Ý nghĩa |
|---|---|
| Pending | Snapshot đã chụp, chưa xử lý |
| Processing | Đang parse/metadata/SQL |
| PendingCsv | SQL đã commit, CSV chưa xong |
| PendingUpload | SQL/CSV xong, server chưa xong |
| Complete | Các công đoạn bắt buộc đã xong |
| InComplete | Lỗi tạm thời, retry được |
| Error | Binary không hợp lệ, giữ để điều tra |

SQL fail thì rollback file và giữ snapshot. SQL success + CSV fail thì retry CSV, không ghi SQL lại. SQL/CSV success + server offline thì retry upload, không ghi SQL lại.

## Recovery

Manifest/state local phải bền vững. Sau restart, quét tất cả pending states, không chỉ file mới nhất. Có retry count, last error và backoff. Không xóa snapshot trước khi xác nhận các bước bắt buộc hoàn tất.

## Upload server

- Upload .upload.
- Verify length/hash.
- Move/Replace thành file cuối khi filesystem hỗ trợ.
- Đích tồn tại cùng content: coi là đã upload.
- Filename trùng khác content: tạo tên mới, không overwrite.
- Server offline không làm mất local snapshot.
