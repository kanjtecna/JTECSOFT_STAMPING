# 09 — Logging, xử lý lỗi và bảo mật

## Database routing

- MainDatabase connection string trỏ jtecweb2 trong môi trường test.
- Không có SQL write hard-coded tới STOCKMANAGEMENT.
- SmartManagement chỉ SELECT.
- Program.cs hiện ghi exception vào STOCKMANAGEMENT.dbo.Log_Exception_Winform; chuyển sang local log nếu chưa có log table jtecweb2 được xác nhận.
- DataAccess.sqlBulkCopy hiện hard-code DatabaseRepairPart; sửa hoặc loại bỏ nếu không dùng.
- Mọi write khác phải được audit.

## Logging

Mỗi snapshot ghi:
- Timestamp, Machine, snapshot ID/fingerprint.
- Source/snapshot path.
- Length/LastWriteTimeUtc.
- Pipeline phase: capture, parse, metadata, SQL, CSV, upload.
- Record count parsed/inserted.
- Query/write duration.
- State, retry count, last error.

Không log password, connection string đầy đủ hoặc payload nhạy cảm.

## SQL security

- Dapper parameters cho mọi câu lệnh.
- Không string.Format JSON vào SQL.
- SmartManagement dùng quyền SELECT.
- jtecweb2 login chỉ có quyền cần thiết.
- Connection string tập trung; secret không commit.
- Rotate credentials đã được commit plaintext trong V1.
- Không dùng tài khoản sysadmin/sa nếu có thể dùng principal least privilege.

## Resource lifecycle

Dùng using/dispose cho connection, transaction, file stream và writer. Không ClearPool mỗi lần đóng connection. Transaction rollback nếu một record của file thất bại.

## Phân loại lỗi

| Lỗi | Xử lý |
|---|---|
| File đang thay đổi | Không parse; thử lại tick sau |
| Binary không hợp lệ | Error, giữ file |
| SmartManagement timeout | InComplete/retry |
| Không có status theo thời gian | Policy đề xuất: SV NULL + warning |
| jtecweb2 SQL fail | Rollback, giữ snapshot |
| CSV fail sau SQL commit | PendingCsv |
| Server offline | PendingUpload |
| App restart | Recovery đọc manifest/state |

## PFX

Repository có PFX phục vụ manifest signing. Không tự xóa/rotate nếu chưa xác minh quy trình phát hành. Đánh giá certificate riêng với SQL credentials.
