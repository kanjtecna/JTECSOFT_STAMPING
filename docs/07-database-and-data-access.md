# 07 — Database, Dapper và metadata

## Database target

- Database ghi thử nghiệm: `jtecweb2`.
- STOCKMANAGEMENT production không được ghi.
- SmartManagement chỉ SELECT.
- Chỉ `jtecweb2.dbo.temp_report_seltec_dap` thêm metadata.
- Không thêm SV fields vào `ReportSeltec_DAP`.
- Không thay IDENTITY hoặc bất kỳ field cũ nào.

## Một connection string trung tâm

MainDatabase có Initial Catalog = jtecweb2. Ứng dụng đọc ưu tiên environment variable `JTEC_MAIN_DATABASE`, sau đó `ConfigurationManager.ConnectionStrings["MainDatabase"]`. Code từ chối khởi chạy pipeline nếu Initial Catalog khác jtecweb2.

- Target: `dbo.temp_report_seltec_dap`.
- Source: `SmartManagement.dbo.Control_ProgramStamping_Status`.
- Một connection string hoạt động vì owner đã xác nhận hai database cùng SQL Server instance và login có SELECT SmartManagement.
- Không tạo linked server, không sửa source database.

## Target table hiện có

Owner cung cấp `jtecweb2.dbo.temp_report_seltec_dap` với:
- id int IDENTITY(1,1).
- no int.
- code nvarchar(50).
- data varchar(max).
- machine nvarchar(50).
- warning/good/bad/peak/meas/T1/T2/T3/TD/shift nvarchar(10).
- created_at datetime.
- data_date datetime.

Không drop/recreate và không đổi schema các cột cũ.

## Bảy cột metadata SV

| Source | Target | Type |
|---|---|---|
| ID | SVMetadataID | bigint NULL |
| TimeInput | SVTimeInput | datetime NULL |
| MemberInput | SVMemberInput | varchar(15) NULL |
| NameMemberInput | SVNameMemberInput | nvarchar(50) NULL |
| NumberLot | SVNumberLot | varchar(50) NULL |
| CodeProduct | SVCodeProduct | varchar(50) NULL |
| NumberCable | SVNumberCable | nvarchar(50) NULL |

Các cột string dùng collation `SQL_Latin1_General_CP1_CI_AS`. Không thêm SVMachine. Source Machine dùng cột target `machine` vì đã xác nhận bằng Environment.MachineName.

Code hiện dùng `CONVERT(bigint, ID)` và lưu vào `SVMetadataID bigint`. Trước migration phải xác minh source ID thực sự là kiểu số có thể convert bigint. Nếu không đúng, dừng và sửa migration/code theo kiểu source; không chạy script với giả định sai.

Migration có tại `docs/sql/001-add-seltec-metadata-columns.sql`. Script chỉ target jtecweb2 và không được tự chạy từ ứng dụng. DBA/owner phải xem DDL hiện tại, source ID type và chạy riêng.

## Phương án B — ghép theo timestamp từng record

Với mỗi record:
- Lấy `Record_st._date`.
- Chọn dòng cùng Machine có `TimeInput` lớn nhất nhưng `<= Record_st._date`.
- Nếu TimeInput bằng nhau, ID lớn nhất thắng.
- Không lấy status tương lai.
- TimeInput NULL không tham gia.

Với mỗi file:
1. Tính MinRecordTime và MaxRecordTime.
2. Một Dapper round-trip lấy anchor row mới nhất <= MinRecordTime và các row trong (MinRecordTime, MaxRecordTime].
3. Chỉ select ID, TimeInput, MemberInput, NameMemberInput, NumberLot, CodeProduct, NumberCable.
4. Sort TimeInput ASC, ID ASC.
5. Dùng binary search trong memory cho từng record.
6. No-match giữ record Soltec và để NULL cả 7 SV fields.
7. Query failure chuyển binary sang InComplete để retry, không giả định no-match.

Không query riêng từng record. Không tạo index hoặc sửa SmartManagement.

## Dapper và transaction

- Dapper tương thích .NET Framework 4.8; dùng System.Data.SqlClient.
- Tất cả SQL parameterized.
- Một transaction Serializable cho toàn bộ records của một file; commit toàn bộ hoặc rollback toàn bộ.
- Idempotency key hiện tại: machine + no + created_at.
- `created_at` = Record_st._date; `data_date` = thời điểm xử lý theo semantics V1.
- Giữ JSON data và tất cả field Soltec hiện hữu.
- Không insert id IDENTITY.

## CSV và retry

- CSV UTF-8 có các trường Soltec, SVMetadataID và sáu SV fields.
- Mỗi file đã rename có một CSV riêng, đặt theo basename của snapshot.
- Retry tái tạo cùng CSV; không append daily CSV và không lặp header.
- SQL success, CSV và server archive có thể retry; binary giữ local cho tới khi archive được finalize.
- Archive dùng .upload → SHA-256 verify → final name trong Complete.
