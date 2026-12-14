# 07 — Database và DataAccess

## Kết nối SQL

Ứng dụng kết nối SQL Server, database STOCKMANAGEMENT. DataAccess.cs hiện hard-code connection string, chứa credential dạng plaintext. Không copy credential vào docs/chat/issue; xem 09-logging-errors-and-security.md.

Repository không chứa DDL hoặc migration. Schema, datatype, nullability, indexes và triggers chưa được xác minh.

## Các bảng được ghi

| Bảng | Entry point | Vai trò suy ra từ cách dùng |
|---|---|---|
| STOCKMANAGEMENT.dbo.temp_report_seltec_dap | Form1.loadDat() | Bảng staging/tạm cho automatic pipeline |
| STOCKMANAGEMENT.dbo.ReportSeltec_DAP | Form1.asyncData() | Bảng report/final cho batch import |
| STOCKMANAGEMENT.dbo.Log_Exception_Winform | Program.Application_ThreadException | UI exception log |

Đây là suy luận theo tên/cách sử dụng, không phải xác nhận lifecycle của bảng. Cần tìm SQL jobs, views, reports hoặc service đọc các bảng trước khi đổi schema.

## Automatic pipeline → temp_report_seltec_dap

loadDat(path):
1. Mở file và parse header/record.
2. Validate signature + CRC.
3. Decode Record_st.
4. Serialize JSON bằng Newtonsoft.Json.
5. INSERT từng record vào temp_report_seltec_dap qua DataAccess.RunQuery().

Các cột được truyền:
- data: JSON payload.
- machine: Environment.MachineName.
- warning, good, bad, peak, meas, T1, T2, T3, TD, shift: fields record.
- data_date: DateTime.Now tại thời điểm insert.
- no: record number.
- created_at: thời điểm đo trong record_st._date.

Cần xác nhận schema và downstream; không tự đổi ý nghĩa hai timestamp.

## Batch pipeline → ReportSeltec_DAP

asyncData():
- Parse .bin files trong working directory.
- Dedupe trong memory bằng HashSet/GroupBy theo _no và _date.
- Insert mỗi record vào ReportSeltec_DAP.

Code đặt data_date = now (thời điểm xử lý), created_at = item._date (thời điểm đo). Không giả định hai bảng có cùng schema hoặc lifecycle.

## So sánh pipeline

| Tiêu chí | loadDat() | asyncData() |
|---|---|---|
| Trigger | Startup + timer1 qua ProcessSoltecFile | Handler button2_Click (chưa thấy Designer wiring) |
| Input | path_soltec / daily .dat | *.bin trong CurrentDirectory |
| Destination | temp_report_seltec_dap | ReportSeltec_DAP |
| Dedupe | Không thấy | HashSet/GroupBy trong lần chạy |
| Invalid record | Thường throw | Một số trường hợp continue |
| Transaction toàn file | Không | Không |

## DataAccess.cs

- RunQuery(string): mở field connection, tạo SqlCommand raw SQL, timeout 1800 giây, dùng SqlDataAdapter.Fill trả DataTable, rồi close connection.
- OpenConnect/CloseConnect: mở/đóng field connection; CloseConnect còn gọi ClearPool.
- ExcuteQuery(string): tạo SqlCommand nhưng không gán Connection và không gọi Execute; có vẻ chưa hoàn thiện.
- ExecuteNonQuery(...): tạo command nhưng không gán field connection; sau đó gọi command.Connection.Open() khi connection có thể null.
- ExecuteScalar(string): tương tự không gán connection và không close/dispose đầy đủ.
- GetDataTabale(string): gán command vào field connection và Fill DataTable.
- sqlBulkCopy(...): tham số destination không được sử dụng; DestinationTableName hard-code; resource lifecycle chưa dispose rõ ràng.

Trong Form1 snapshot hiện tại chủ yếu dùng RunQuery().

## Rủi ro SQL

1. SQL ghép string.Format, bao gồm JSON; dấu nháy đơn có thể làm query lỗi hoặc tạo injection.
2. Không dùng SqlParameter.
3. Không transaction toàn file.
4. Retry có thể ghi duplicate sau partial insert.
5. Không có idempotency key thể hiện trong repo.
6. Insert từng record, không bulk insert.
7. Connection/resource lifecycle chưa chắc chắn.
8. Không có DDL để xác nhận schema.

## Quy tắc sửa

- Dùng parameterized SQL và SqlParameter kiểu/size rõ ràng.
- Dùng using cho connection, command, adapter, bulk copy.
- Xác minh DDL và downstream trước khi đổi column.
- Xác minh business key trước khi thêm unique/upsert.
- Thiết kế transaction/idempotency cùng với file acknowledgement.
- Không test production DB khi chưa có phép.
