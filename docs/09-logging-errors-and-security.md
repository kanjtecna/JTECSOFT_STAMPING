# 09 — Logging, xử lý lỗi và bảo mật

## app_log.txt

WriteLog() append file app_log.txt trong AppDomain.CurrentDomain.BaseDirectory. Dòng gồm timestamp và message. Exception phát sinh trong logger bị catch và bỏ qua.

Hiện log được ghi khi đọc config và khi ProcessSoltecFile hoàn tất thành công. Lỗi ProcessSoltecFile chỉ Debug.WriteLine.

## UI ThreadException

Program.cs đăng ký Application.ThreadException tới Application_ThreadException:
- Lấy Exception.
- Tạo DataAccess.
- Insert app name, machine, StackTrace và DateTime.Now vào Log_Exception_Winform.

Handler này xử lý WinForms UI thread exception theo event đã đăng ký; không phải global catch cho mọi exception/background worker. SQL logging cũng dùng raw string.

## Catch behavior quan sát được

| Vị trí | Hành vi |
|---|---|
| ConfigReader | File thiếu → config trống |
| ProcessSoltecFile | Catch rộng, Debug.WriteLine |
| WriteLog | Catch rộng, bỏ qua |
| checkUpdate | Catch rộng, bỏ qua |
| PingToAddress | Catch, trả false |
| asyncData | Một số lỗi file/record được continue |
| Application_ThreadException | Thử ghi SQL |

Không có structured logging, error categories hoặc retry policy trong snapshot.

## SQL credentials trong source

DataAccess.cs hard-code connection string chứa SQL host/account/password plaintext. Coi credential đã bị lộ trong source control:
- Không sao chép secret vào docs, issue, log hoặc chat.
- Phối hợp owner rotate credential.
- Chuyển secrets khỏi source.
- Dùng SQL principal least privilege; không dùng account sysadmin cho app.
- Tách cấu hình theo môi trường.

## SQL injection và quote trong JSON

Các INSERT nối raw SQL bằng string.Format, bao gồm JSON. Dấu nháy đơn trong payload có thể làm query fail; dữ liệu không tin cậy có thể tạo SQL injection.

Khi sửa:
- Dùng SqlParameter.
- Chọn SqlDbType và size theo DDL.
- Không escape thủ công.
- Không ghi payload nhạy cảm vào log.

## PFX và signing

Repository chứa file .pfx gắn với manifest signing. Phải xác minh đó là key tạm/test hay private signing credential thực:
- Không chia sẻ key ra ngoài.
- Không tự xóa/rotate trước khi hiểu release process.
- Nếu là private key thật đã public, owner cần đánh giá rotate certificate.

## Resource lifecycle

Cần rà soát using/finally cho SqlConnection, SqlCommand, SqlDataAdapter, SqlBulkCopy và FileStream. RunQuery() không bảo đảm đóng connection nếu Fill throw; một số method không gán connection đúng.

## Logging nên có

- Timestamp, machine, pipeline name.
- Input filename, size, destination.
- Processing phase.
- Record count read/inserted/skipped.
- Exception type/message/stack trace.
- Correlation ID và retry count.

Không log credential, connection string đầy đủ, private key hoặc payload nhạy cảm.

## Không nuốt lỗi nếu không có recovery rõ ràng

Phải phân biệt file invalid, permission failure, share offline, SQL timeout, data format error và update failure. Xác định rõ giữ file/retry/failed folder/stop. Không xóa source trước khi xác nhận dữ liệu đã được ghi bền vững.
