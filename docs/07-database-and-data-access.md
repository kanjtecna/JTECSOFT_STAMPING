# 07 — Database, Dapper và metadata

## Database target

- Database ghi thử nghiệm: jtecweb2.
- STOCKMANAGEMENT production không được ghi.
- SmartManagement chỉ SELECT.
- Chỉ jtecweb2.dbo.temp_report_seltec_dap thêm metadata.
- Không thêm SV fields vào ReportSeltec_DAP.
- Không thay IDENTITY hoặc field hiện hữu.

## Một connection string trung tâm

MainDatabase có Initial Catalog = jtecweb2. Query/insert vào target dùng dbo.TableName. Query metadata dùng SmartManagement.dbo.Control_ProgramStamping_Status.

Điều này chỉ hoạt động nếu hai database cùng SQL Server instance và login có quyền SELECT source. Nếu khác instance, phải dùng hai connection strings hoặc lựa chọn DBA phê duyệt; không tự tạo linked server.

## Target table hiện có

Owner cung cấp jtecweb2.dbo.temp_report_seltec_dap với:
- id int IDENTITY(1,1).
- no int.
- code nvarchar(50).
- data varchar(max).
- machine nvarchar(50).
- warning/good/bad/peak/meas/T1/T2/T3/TD/shift nvarchar(10).
- created_at datetime.
- data_date datetime.

Không drop/recreate và không đổi schema các cột cũ.

## Sáu cột metadata SV

| Nguồn | Đích | Kiểu |
|---|---|---|
| TimeInput | SVTimeInput | datetime NULL |
| MemberInput | SVMemberInput | varchar(15) NULL |
| NameMemberInput | SVNameMemberInput | nvarchar(50) NULL |
| NumberLot | SVNumberLot | varchar(50) NULL |
| CodeProduct | SVCodeProduct | varchar(50) NULL |
| NumberCable | SVNumberCable | nvarchar(50) NULL |

String collation theo DDL owner: SQL_Latin1_General_CP1_CI_AS. Không thêm SVMachine. Source Machine dùng cột machine hiện tại, vì đã xác nhận bằng Environment.MachineName.

Chỉ select và persist sáu trường trên; ID được chọn nội bộ để tie-break, không lưu.

## Phương án B

Với mỗi file:
- MinRecordTime = min Record_st._date.
- MaxRecordTime = max Record_st._date.
- Query một lần bằng Dapper: anchor row mới nhất có TimeInput <= MinRecordTime và mọi row có MinRecordTime < TimeInput <= MaxRecordTime.
- Filter theo Machine, TimeInput IS NOT NULL.
- Chỉ select ID, TimeInput, MemberInput, NameMemberInput, NumberLot, CodeProduct, NumberCable.
- Sort TimeInput, ID; mỗi record chọn status mới nhất TimeInput <= record._date; nếu trùng TimeInput thì ID cao hơn thắng.

Không query một lần cho từng record. Không tạo index hoặc sửa SmartManagement.

### Pseudocode SQL read-only

    SELECT status rows
    FROM SmartManagement.dbo.Control_ProgramStamping_Status
    WHERE Machine = @Machine
      AND TimeInput IS NOT NULL
      AND (
          TimeInput in the requested record time range
          OR row is the latest row at/before MinRecordTime
      )
    ORDER BY TimeInput, ID;

Đây là mô tả query logic; implementation phải xử lý anchor row và range rows đúng như tài liệu 13.

## Thời gian

TimeInput và Record_st._date phải cùng timezone/clock. Không dùng thời điểm xử lý file thay cho record time. Không chọn status tương lai.

## No metadata vs query failure

Đề xuất cần owner chốt:
- Query thành công nhưng không có row <= record time: giữ Soltec record, SV fields NULL, warning.
- Query lỗi/timeout: giữ snapshot retry; không coi là không có metadata.

## Dapper và transaction

- Dapper tương thích net48, giữ SqlClient provider tương thích V1.
- Query status bằng Dapper một lần/file.
- Insert bằng Dapper parameters.
- Một transaction cho tất cả record của một file.
- Commit toàn bộ hoặc rollback toàn bộ.
- Giữ JSON data, data_date/created_at semantics và field Soltec.
- IDENTITY không được insert.
- Idempotency dự kiến machine + no + created_at; kiểm tra duplicate hiện có trước khi thêm constraint.

## Audit mọi SQL write

V1 hiện có các write paths cần đổi:
1. loadDat → temp_report_seltec_dap: target jtecweb2.
2. asyncData → ReportSeltec_DAP: target jtecweb2 nếu còn dùng; xác nhận bảng tồn tại.
3. Program UI exception → hiện ghi STOCKMANAGEMENT Log_Exception_Winform; chuyển local log trừ khi có bảng log jtecweb2 được xác nhận.
4. DataAccess.sqlBulkCopy → hiện hard-code DatabaseRepairPart; sửa hoặc loại bỏ.

Không còn INSERT/UPDATE/DELETE nào được ghi STOCKMANAGEMENT hoặc database khác trong bản test.
