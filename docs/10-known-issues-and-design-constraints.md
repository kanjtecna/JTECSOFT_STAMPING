# 10 — Known Issues và nguyên tắc thiết kế

Tài liệu tổng hợp các hành vi/rủi ro đã thấy trong source snapshot. Đây là các điểm cần cân nhắc, không có nghĩa phải sửa tất cả ngay trong mọi task.

## Known issues

| Mức | Vấn đề | Tác động tiềm năng |
|---|---|---|
| P0 | SQL credential hard-coded | Lộ credential trong source control |
| P1 | SQL ghép chuỗi | Injection hoặc query lỗi do JSON quote |
| P1 | Không transaction toàn file | Partial insert; retry duplicate |
| P1 | Daily .dat overwrite | Bản trước cùng ngày có thể bị mất |
| P1 | Readiness dựa LastWriteTime | Không chắc Soltec đã ghi xong |
| P1 | SQL/FileStream lifecycle chưa chặt | Rò rỉ resource khi exception |
| P1 | Một số DataAccess method không gán connection | Có thể lỗi runtime/chưa hoạt động |
| P2 | Hai parser lặp logic, error policy khác | Kết quả pipeline không đồng nhất |
| P2 | FileStream.Read một lần | Có thể không đủ bytes |
| P2 | Timer1 chạy UI thread, default 100 ms | UI freeze khi I/O hoặc SQL lâu |
| P2 | ProcessSoltecFile log lỗi Debug-only | Khó điều tra trên máy thật |
| P2 | Local fallback không thấy sync-back | File có thể nằm lại tại client |
| P2 | Cleanup chỉ xóa đúng ngày -29 | Không tương đương older-than-29-days |
| P2 | Updater thiếu checksum/rollback | Khó phát hiện hoặc phục hồi update lỗi |

## Hành vi phải phân biệt

### loadDat() và asyncData()
- loadDat() được automatic pipeline gọi và ghi temp_report_seltec_dap.
- asyncData() là batch import độc lập, ghi ReportSeltec_DAP.
- Error handling và deduplication khác nhau.
- Handler button2_Click có trong code nhưng không thấy control/event tương ứng trong Designer snapshot.

### ConvertBinToDat()
Chỉ copy nguyên bytes, không decode hay convert format.

### Browse
Chỉ copy file .bin thành .dat tại folder server; không insert SQL.

### Daily output
File daily .dat bị overwrite, không phải append log hoặc immutable archive.

### Process model
Ứng dụng WinForms minimize-to-tray, không phải Windows Service.

## Contracts cần giữ đến khi được xác minh

- Header signature: CFMLHEAD.
- Record signature: CFMLRCRD.
- Header size: 64.
- Record size: 896.
- Version hiện chấp nhận: bytes 0,3.
- CRC: 892 bytes đầu, stored UInt32 ở offset 892.
- Record type: 0 hoặc 1.
- Machine name đi kèm payload.
- Hai pipeline SQL destination khác nhau.
- data_date / created_at mapping không được đảo khi chưa kiểm tra DDL/downstream.

## Không tự giả định

1. Không suy schema hoặc datatype SQL từ tên cột.
2. Không khẳng định staging được job chuyển sang report nếu chưa tìm downstream.
3. Không nói path_browse đang được sử dụng ngoài read/log.
4. Timestamp cũ hơn Now không chứng minh file đã hoàn tất.
5. complete không chắc là archive bất biến hoặc có retention đúng.
6. AutoUpdate.exe chưa có source trong repo nên chưa xác minh được.
7. Không đổi semantics dữ liệu vì tên cột có vẻ đặt chưa chuẩn.

## Nguyên tắc sửa

- Ưu tiên bảo toàn dữ liệu hơn tốc độ.
- Không xóa file nguồn trước khi xác nhận commit.
- Retry phải idempotent hoặc có cách phát hiện partial import.
- Parser dùng chung cần error policy rõ và test.
- SQL luôn parameterized.
- Resource luôn dispose.
- Logging phải định danh file, machine, phase.
- Background work cần single-flight/cancellation, tránh block UI.
- Thay đổi schema cần migration/rollback và xác nhận consumer.
- Refactor nhỏ, có baseline test.
