# 13 — Kiến trúc và quyết định đã xác nhận cho đợt nâng cấp V1

Tài liệu này là nguồn quyết định chính. Nếu nội dung cũ trong tài liệu 01–12 mô tả V1 trước nâng cấp hoặc ý tưởng từ V2/V3 trái với tài liệu này, ưu tiên các quyết định dưới đây.

## 1. Mục tiêu

Nâng cấp ứng dụng V1 đang dùng trong công ty, giữ nguyên nền tảng và luồng thu thập Soltec. Kế thừa các cải tiến kỹ thuật tốt của V2/V3 mà không đưa các thay đổi nghiệp vụ gây rủi ro vào hệ thống.

- V1 là baseline.
- V2 là nguồn tham khảo cho snapshot, stable copy, ReadExactly, transaction, parameterized SQL, retry và archive.
- V3 chỉ kế thừa CSV và tổ chức trạng thái file ở mức phù hợp.
- Không dùng V3 làm nền tảng.
- Không dùng CLRMD/MemoryReaderHelper.
- Không nâng .NET Framework 4.8 lên .NET 8.

## 2. Quyết định owner đã xác nhận

| Chủ đề | Quyết định |
|---|---|
| Baseline | Giữ V1 |
| UI/runtime | WinForms, .NET Framework 4.8 |
| Timer1 | 100 ms |
| Startup | Xử lý/phát hiện file ngay khi khởi động |
| Database thử nghiệm | jtecweb2 |
| Database production hiện tại | STOCKMANAGEMENT, không được ghi trong đợt test |
| Data access | Dùng Dapper |
| Metadata source | SmartManagement.dbo.Control_ProgramStamping_Status |
| Metadata matching | Phương án B: latest TimeInput <= từng record._date |
| Machine | Machine trong SmartManagement bằng Environment.MachineName |
| Metadata fields | Sáu cột mới; Machine dùng cột machine hiện có |
| Metadata target | Chỉ dbo.temp_report_seltec_dap |
| Prefix | SV thay cho Status |
| Output | CSV |
| Excel | Chưa triển khai |
| SmartManagement schema | Không sửa, không tạo index |
| Database write | Tất cả write trong app test phải vào jtecweb2 |
| Paths | Cấu hình rõ ràng, không hard-code rải rác |

Timer1 100 ms là chuẩn hiện tại do owner chọn. Owner sẽ xác minh/cập nhật thông số phát sinh file trên Soltec sau. Không tự đổi Timer1 thành chu kỳ một giờ.

## 3. Database target và một connection string

Dùng một connection string trung tâm tên logic MainDatabase, Initial Catalog = jtecweb2 trong môi trường test.

- Ghi staging vào dbo.temp_report_seltec_dap.
- Nếu asyncData còn được dùng, ghi dbo.ReportSeltec_DAP trên cùng database test sau khi xác minh bảng tồn tại.
- SmartManagement chỉ được đọc.
- Query metadata dùng tên database ba phần SmartManagement.dbo.Control_ProgramStamping_Status.
- Cách dùng một connection string chỉ hoạt động nếu jtecweb2 và SmartManagement nằm trên cùng SQL Server instance và login có quyền SELECT SmartManagement.
- Nếu khác instance, một connection string không đủ; phải có hai connection strings hoặc giải pháp do DBA phê duyệt. Đây là điều kiện preflight bắt buộc.

Không hard-code STOCKMANAGEMENT trong lệnh ghi. Khi chuyển sang production, việc thay database phải thông qua MainDatabase config và phê duyệt riêng.

## 4. Bảng jtecweb2.dbo.temp_report_seltec_dap

Giữ nguyên các cột do owner cung cấp:
- id int IDENTITY(1,1).
- no int.
- code nvarchar(50).
- data varchar(max).
- machine nvarchar(50).
- warning/good/bad/peak/meas/T1/T2/T3/TD/shift nvarchar(10).
- created_at datetime.
- data_date datetime.

Không drop/recreate bảng. Không thay primary key hoặc kiểu cột hiện hữu. Chỉ bổ sung sáu cột nullable:

| Cột mới | Kiểu |
|---|---|
| SVTimeInput | datetime NULL |
| SVMemberInput | varchar(15) NULL |
| SVNameMemberInput | nvarchar(50) NULL |
| SVNumberLot | varchar(50) NULL |
| SVCodeProduct | varchar(50) NULL |
| SVNumberCable | nvarchar(50) NULL |

Các cột string dùng collation SQL_Latin1_General_CP1_CI_AS theo DDL được cung cấp.

Không tạo SVMachine. Cột machine hiện tại lưu Environment.MachineName, trùng với Machine nguồn theo xác nhận của owner.

Chỉ bảng temp_report_seltec_dap được thêm SV fields. Không thêm metadata vào ReportSeltec_DAP trong đợt này.

## 5. Mapping metadata

| SmartManagement source | jtecweb2 target |
|---|---|
| TimeInput | SVTimeInput |
| MemberInput | SVMemberInput |
| NameMemberInput | SVNameMemberInput |
| NumberLot | SVNumberLot |
| CodeProduct | SVCodeProduct |
| NumberCable | SVNumberCable |
| Machine | machine hiện hữu |

Không lấy SizeInput, PinTipOne/Two, QtyInput, TypeCable, Tanshi, Head, INFOMEI hoặc cột khác. ID nguồn chỉ dùng làm tie-breaker, không lưu vào target.

## 6. Phương án B — ghép theo timestamp từng record

Với mỗi Soltec Record_st:
- Lấy Record_st._date làm thời điểm cần ghép.
- Chọn dòng cùng Machine có TimeInput lớn nhất nhưng <= Record_st._date.
- Nếu TimeInput bằng nhau, ID lớn nhất thắng.
- Không lấy status có TimeInput sau thời điểm đo.
- TimeInput NULL không tham gia.

### Dapper query tối ưu

Không gọi SQL riêng từng record. Với mỗi file:
1. Tính MinRecordTime và MaxRecordTime.
2. Query một lần: lấy anchor row mới nhất <= MinRecordTime và tất cả status trong (MinRecordTime, MaxRecordTime].
3. Chỉ select ID, TimeInput và sáu field được yêu cầu.
4. Dùng Dapper map DTO.
5. Sort theo TimeInput, ID; ghép trong memory bằng binary search hoặc cursor tuyến tính.

Không tạo index, view, trigger hoặc stored procedure trên SmartManagement.

### Thời gian

Phải xác minh đồng hồ/timezone của máy Soltec và SQL Server tương thích. TimeInput là datetime không chứa timezone. Không dùng DateTime.Now của ứng dụng thay Record_st._date.

## 7. Khi thiếu metadata

Phân biệt hai trường hợp:
1. Query thành công nhưng không có status có hiệu lực tại Record_st._date.
2. Query lỗi do SQL/network/permission/timeout.

Đề xuất mặc định cần owner chốt trước code:
- Trường hợp 1: vẫn giữ record Soltec, sáu SV fields NULL và ghi warning.
- Trường hợp 2: giữ snapshot ở trạng thái retry; không coi lỗi truy vấn là “không có metadata”.

Không lấy status tương lai để thay thế.

## 8. Pipeline mục tiêu

Soltec temp.bin
→ Timer1 100 ms + xử lý startup
→ CopyStableFile snapshot local duy nhất
→ parser dùng ReadExactly/validation
→ query SmartManagement theo Machine và khoảng thời gian
→ ghép SV metadata từng record
→ Dapper transaction ghi toàn file vào jtecweb2.temp_report_seltec_dap
→ CSV export idempotent
→ upload snapshot lên server theo queue/retry
→ recovery sau restart.

Timer1 không chạy I/O/SQL nặng trên UI thread. Không xóa temp.bin nếu source đã đổi sau snapshot.

## 9. Dapper và transaction

- Dapper package tương thích .NET Framework 4.8.
- Giữ SqlClient provider tương thích V1.
- Một query metadata theo file.
- Tất cả SQL parameterized.
- Một transaction cho toàn bộ record trong một file; commit toàn file hoặc rollback toàn file.
- Giữ JSON data và field Soltec hiện hữu.
- Giữ id IDENTITY; không insert id.
- Idempotency key dự kiến Machine + no + created_at; phải kiểm tra dữ liệu duplicate trước khi chốt constraint/index.
- Không xóa dữ liệu staging theo kiểu V2 nếu chưa có yêu cầu nghiệp vụ.

## 10. CSV và paths

- Chỉ CSV, chưa Excel.
- CSV có các field Soltec cần thiết và sáu SV fields.
- UTF-8, CSV escaping chuẩn, không lặp header.
- Retry không append duplicate.
- SQL commit, CSV, server archive là ba trạng thái độc lập.
- Input, local snapshot, server archive và CSV roots đều phải cấu hình; không dựa CurrentDirectory ngầm.

## 11. Không nằm trong phạm vi

- Nâng .NET 8.
- CLRMD/memory inspection.
- Excel/EPPlus.
- Sửa SmartManagement schema hoặc index.
- Ghi STOCKMANAGEMENT production.
- Thêm metadata vào ReportSeltec_DAP.
- Rewrite V1 thành project mới.
