# 13 — Kiến trúc và quyết định đã duyệt cho nâng cấp V1

Đây là tài liệu quyết định chuẩn. Giữ V1 làm baseline; implementation nằm trên branch `feature/stamping-rename-first`, không sửa main và không deploy thẳng production.

## 1. Nền tảng

- V1: WinForms, .NET Framework 4.8.
- Timer1: 100 ms tường minh; xử lý ngay khi ứng dụng khởi động.
- Data access: Dapper + System.Data.SqlClient; không chuyển Microsoft.Data.SqlClient hoặc .NET 8.
- Database ghi thử nghiệm: jtecweb2.
- Metadata source read-only: SmartManagement.dbo.Control_ProgramStamping_Status.
- Chỉ CSV UTF-8; không Excel/EPPlus.
- Không dùng CLRMD/MemoryReaderHelper.
- V2 source đã kiểm tra dùng FileShare.ReadWrite, parse file đang có rồi mới move sau SQL. Source đó không có CopyStableFile, FilesAreEqual hoặc ReadExactly; các helper an toàn mới ở nhánh này là implementation mới, không phải code đã có của V2.

## 2. Các quyết định nghiệp vụ owner đã xác nhận

| Chủ đề | Quyết định |
|---|---|
| Baseline | Giữ V1 |
| Timer1 | 100 ms |
| Database ghi | jtecweb2 |
| Production database | Không ghi STOCKMANAGEMENT |
| Metadata source | SmartManagement.dbo.Control_ProgramStamping_Status |
| Cùng SQL Server instance | Đã xác nhận |
| Quyền | SELECT SmartManagement; write jtecweb2 |
| Machine mapping | Machine = Environment.MachineName |
| Time mapping | TimeInput và Record_st._date cùng timezone/clock |
| Match method | Latest TimeInput <= từng Record_st._date; TimeInput trùng thì ID lớn hơn thắng |
| Không có metadata | Vẫn lưu record, toàn bộ 7 cột SV để NULL |
| Metadata fields | SVMetadataID + sáu SV fields |
| Metadata target | Chỉ dbo.temp_report_seltec_dap |
| CSV | Một file UTF-8 cho mỗi file BIN đã tiếp nhận |
| File intake | Rename-first theo giả định Soltec đóng file và tạo temp.bin mới sau rename |

## 3. Database và connection

Một connection string trung tâm logic `MainDatabase`, catalog bắt buộc `jtecweb2`. Ứng dụng đọc ưu tiên từ environment variable `JTEC_MAIN_DATABASE`, sau đó `ConfigurationManager.ConnectionStrings["MainDatabase"]`. Code từ chối connection nếu Initial Catalog khác jtecweb2.

- INSERT/SELECT target dùng `dbo.temp_report_seltec_dap`.
- Metadata read dùng tên ba phần `SmartManagement.dbo.Control_ProgramStamping_Status`.
- Không có SQL write đến STOCKMANAGEMENT hoặc DatabaseRepairPart.
- Không ghi password vào Git, config.ini, log hoặc tài liệu.
- Khi chuyển database/production, phải phê duyệt và đổi cấu hình riêng.

## 4. Target table và metadata columns

Giữ nguyên toàn bộ cột, primary key IDENTITY, JSON data và semantics của `jtecweb2.dbo.temp_report_seltec_dap`. Không drop/recreate bảng.

Bổ sung đúng 7 cột nullable:

| Cột mới | Kiểu |
|---|---|
| SVMetadataID | bigint NULL |
| SVTimeInput | datetime NULL |
| SVMemberInput | varchar(15) COLLATE SQL_Latin1_General_CP1_CI_AS NULL |
| SVNameMemberInput | nvarchar(50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL |
| SVNumberLot | varchar(50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL |
| SVCodeProduct | varchar(50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL |
| SVNumberCable | nvarchar(50) COLLATE SQL_Latin1_General_CP1_CI_AS NULL |

`SVMetadataID` lưu source `Control_ProgramStamping_Status.ID`; code convert ID sang bigint. Phải xác minh source ID là int/bigint hoặc kiểu số convert được bigint trước khi chạy migration. Nếu ID source không numeric, dừng và thay đổi target/code/migration theo kiểu thực tế, không ép convert.

Không tạo SVMachine. Source Machine dùng cột target `machine` hiện hữu. Không thêm SV fields vào `ReportSeltec_DAP`.

## 5. Metadata mapping và matching

Chỉ select các trường được owner yêu cầu:

| Source | Target |
|---|---|
| ID | SVMetadataID |
| TimeInput | SVTimeInput |
| MemberInput | SVMemberInput |
| NameMemberInput | SVNameMemberInput |
| NumberLot | SVNumberLot |
| CodeProduct | SVCodeProduct |
| NumberCable | SVNumberCable |
| Machine | machine hiện hữu |

Với mỗi binary file:
1. Tính MinRecordTime và MaxRecordTime từ `Record_st._date`.
2. Một Dapper round-trip lấy anchor row mới nhất `TimeInput <= MinRecordTime` và toàn bộ status trong `(MinRecordTime, MaxRecordTime]`.
3. Filter cùng Machine; bỏ TimeInput NULL.
4. Sort TimeInput ASC, ID ASC.
5. Với từng record, chọn row có TimeInput mới nhất nhưng <= record._date; tie thì ID lớn nhất.
6. Không lấy metadata tương lai. Không query từng record.
7. Không thêm index, view, trigger hoặc stored procedure ở SmartManagement.

Query thành công nhưng không có row phù hợp: lưu Soltec record, 7 cột SV NULL. Query lỗi/network/timeout: không coi là no metadata; giữ file ở InComplete để retry.

## 6. Rename-first intake contract

Soltec hiện sử dụng một đường dẫn file cố định `temp.bin`. Owner yêu cầu thực hiện Rename-first với giả định Pro-Lite đóng file sau khi ghi và tạo lại `temp.bin` khi path cũ được rename.

Ví dụ:

```text
C:\Soltec\Pro-Lite\temp.bin
  -> C:\Soltec\Pro-Lite\20260505_103015_482_JTC-NA041_a81f42c3_temp.bin

Soltec tạo file mới:
C:\Soltec\Pro-Lite\temp.bin
```

Quy tắc:
- Timer1 100 ms và startup Poll.
- Yêu cầu ít nhất hai poll liên tiếp có cùng Length và LastWriteTimeUtc.
- Mở source bằng FileStream Read + FileShare.Delete; không share Read/Write. Nếu Soltec vẫn giữ writer handle và không cho phép rename thì giữ nguyên source và retry.
- Giữ guard handle trong lúc File.Move.
- Rename ngay trong cùng thư mục/volume để bảo đảm cùng volume; tên mới chứa timestamp đến mili giây, Machine, token GUID và hậu tố _temp.bin.
- Không xóa, không move, không parse trực tiếp file mang tên temp.bin.
- Sau rename, giải phóng timer để nhận thế hệ tiếp theo; worker tuần tự xử lý file đã rename ở background.
- Không overwrite file generation đã tồn tại.

**Giả định này chưa phải hành vi Soltec đã được thực nghiệm xác nhận.** Phải nghiệm thu trên máy Pro-Lite: rename file, thao tác tạo kết quả tiếp theo, xác nhận temp.bin mới xuất hiện và file cũ không thay đổi. Nếu Soltec ghi tiếp vào generation đã rename hoặc không tạo lại temp.bin, dừng rollout và chuyển sang snapshot-copy/giao thức export riêng.

Timer 100 ms không bảo đảm bắt được nhiều generation nếu Soltec tạo và ghi đè liên tục nhanh hơn khả năng tiếp nhận.

## 7. Parser, SQL, CSV và archive

- Parser chỉ đọc file đã rename; ReadExactly cho header 64 byte và từng record 896 byte.
- Validate CFMLHEAD, header size, version 0.3, record size, offset, file boundary, CFMLRCRD, record type, DateTime và CRC32.
- Parse toàn bộ file trước SQL transaction.
- Một transaction cho tất cả records của một file; SQL parameterized và idempotent theo machine + no + created_at.
- Giữ JSON Soltec; giữ semantics V1: data_date = thời điểm xử lý, created_at = Record_st._date.
- Nếu SQL thành công, xuất CSV UTF-8 riêng theo tên file đã rename; retry ghi lại cùng CSV, không append.
- Archive raw BIN: copy sang .upload, xác minh SHA-256, finalize vào Complete. Khi archive lỗi, giữ file trong local InComplete.
- Binary sai format chuyển Error và giữ để điều tra.
- Recovery scan file đã rename trong thư mục Pro-Lite và InComplete/PendingUpload khi startup/chu kỳ retry.

## 8. Paths và cấu hình

- path_soltec: đường dẫn đầy đủ đến temp.bin.
- path_browse: thư mục Pro-Lite.
- server_path: root archive Complete.
- local_data_path: local retry/error storage.
- csv_path: CSV output root.
- stable_samples: mặc định 2 poll.
- retry_interval_seconds: mặc định 30 giây.
- JTEC_MAIN_DATABASE: connection string có Initial Catalog=jtecweb2; mật khẩu không lưu Git.

## 9. Không nằm trong phạm vi

- Nâng .NET Framework 4.8 lên .NET 8.
- CLRMD/MemoryReaderHelper.
- Excel/EPPlus.
- Sửa schema hoặc index SmartManagement.
- Ghi STOCKMANAGEMENT production.
- Thêm metadata vào ReportSeltec_DAP.
- Rewrite V1 thành ứng dụng mới.
- Tự động chạy migration khi ứng dụng khởi động.
