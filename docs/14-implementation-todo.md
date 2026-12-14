# 14 — TODO triển khai nâng cấp V1

Đây là danh sách công việc chuẩn bị implementation. Chưa có source code hoặc database nào được chỉnh sửa bởi tài liệu này.

## Phase 0 — Preflight bắt buộc

- [ ] T0.1 Xác nhận commit V1 làm baseline và tạo branch nâng cấp riêng.
- [ ] T0.2 Xác nhận jtecweb2 và SmartManagement cùng SQL Server instance.
- [ ] T0.3 Xác nhận login MainDatabase có quyền SELECT SmartManagement status table.
- [ ] T0.4 Xác nhận jtecweb2 có dbo.temp_report_seltec_dap đúng DDL owner cung cấp.
- [ ] T0.5 Xác nhận jtecweb2 có dbo.ReportSeltec_DAP nếu asyncData còn sử dụng.
- [ ] T0.6 Kiểm tra DDL/index/duplicate hiện có của temp_report_seltec_dap.
- [ ] T0.7 Kiểm tra các consumer hiện tại của temp_report_seltec_dap.
- [ ] T0.8 Xác nhận Machine nguồn khớp chính xác Environment.MachineName.
- [ ] T0.9 Xác minh TimeInput và Record_st._date cùng timezone/clock.
- [ ] T0.10 Lấy file .bin hợp lệ làm golden fixture.
- [ ] T0.11 Owner xác minh thông số phát sinh file Soltec; trong lúc này giữ Timer1 100 ms.
- [ ] T0.12 Xác nhận policy không có metadata: NULL + warning hay giữ snapshot chờ.
- [ ] T0.13 Xác nhận policy source temp.bin: app có được phép delete sau snapshot hay Soltec tự overwrite.
- [ ] T0.14 Chốt CSV daily hay fragment theo snapshot; phải idempotent.

**Gate:** Không bắt đầu database integration cho tới khi xác nhận cùng instance/connection string và schema jtecweb2.

## Phase 1 — Cấu hình và cô lập jtecweb2

- [ ] T1.1 Tạo MainDatabase connection string duy nhất với Initial Catalog=jtecweb2.
- [ ] T1.2 Xóa hard-code production connection string khỏi source.
- [ ] T1.3 Rà toàn bộ SQL statements và DataAccess helpers.
- [ ] T1.4 Chuyển Program UI exception logging từ STOCKMANAGEMENT sang local logger.
- [ ] T1.5 Sửa/loại bỏ sqlBulkCopy hard-code DatabaseRepairPart.
- [ ] T1.6 Chuyển asyncData target sang dbo.ReportSeltec_DAP trong jtecweb2 nếu còn dùng và table đã có.
- [ ] T1.7 Xác minh không còn SQL write tới STOCKMANAGEMENT hoặc database khác.
- [ ] T1.8 Bổ sung paths: path_soltec, local_data_path, server_path, csv_path.
- [ ] T1.9 Phân biệt BaseDirectory và CurrentDirectory.
- [ ] T1.10 Validate config khi startup.
- [ ] T1.11 Rotate credentials đã commit trước đây; dùng SQL least privilege.

## Phase 2 — Dapper và data access

- [ ] T2.1 Thêm Dapper tương thích .NET Framework 4.8.
- [ ] T2.2 Giữ SqlClient provider tương thích net48.
- [ ] T2.3 Tạo connection factory từ MainDatabase.
- [ ] T2.4 Chuyển SELECT sang Dapper Query/QueryAsync.
- [ ] T2.5 Chuyển INSERT/UPDATE sang parameter binding.
- [ ] T2.6 Bổ sung transaction API.
- [ ] T2.7 Một transaction cho toàn bộ records của một file.
- [ ] T2.8 Rollback khi bất kỳ record write thất bại.
- [ ] T2.9 Xác định idempotency key Machine + no + created_at.
- [ ] T2.10 Kiểm tra duplicate trước khi tạo unique index/constraint.

## Phase 3 — Local snapshot và Timer1

- [ ] T3.1 Giữ Timer1 Enabled và set Interval=100 ms tường minh.
- [ ] T3.2 Giữ xử lý ngay khi startup.
- [ ] T3.3 Dùng chung single-flight gate cho startup và timer.
- [ ] T3.4 Timer1 chỉ phát hiện/fingerprint và schedule snapshot worker.
- [ ] T3.5 Kế thừa CopyStableFile kiểm tra length/LastWriteTimeUtc trước/sau.
- [ ] T3.6 Lưu snapshot local tên duy nhất.
- [ ] T3.7 Hash/fingerprint để nhận diện nội dung.
- [ ] T3.8 Manifest lưu state, source info, hash, retry/error.
- [ ] T3.9 Không parse source file đang được Soltec ghi.
- [ ] T3.10 Chỉ delete source khi đúng generation và file contract cho phép.
- [ ] T3.11 Recovery Processing/Pending sau restart.

## Phase 4 — Parser chung

- [ ] T4.1 Tách SoltecBinaryParser.
- [ ] T4.2 Kế thừa ReadExactly.
- [ ] T4.3 Validate CFMLHEAD, header size 64, version 0.3, record size 896.
- [ ] T4.4 Validate offset và file length.
- [ ] T4.5 Validate CFMLRCRD, record 896 bytes và CRC32.
- [ ] T4.6 Validate record type 0/1 và DateTime.
- [ ] T4.7 Giữ mapping Record_st của V1.
- [ ] T4.8 Parse toàn file trước transaction.
- [ ] T4.9 Automatic và batch dùng chung parser.
- [ ] T4.10 So sánh output với golden fixture.

## Phase 5 — Metadata repository/matcher phương án B

- [ ] T5.1 Tạo StampingStatusInfo gồm ID nội bộ, TimeInput và sáu field.
- [ ] T5.2 Query lọc Machine và time range.
- [ ] T5.3 Lấy anchor status mới nhất <= MinRecordTime.
- [ ] T5.4 Lấy status trong (MinRecordTime, MaxRecordTime].
- [ ] T5.5 Một Dapper round-trip mỗi file.
- [ ] T5.6 Chỉ select cột được yêu cầu.
- [ ] T5.7 Sort TimeInput, ID; ID lớn hơn thắng khi trùng.
- [ ] T5.8 Match từng record bằng TimeInput <= record._date.
- [ ] T5.9 Không tạo index hoặc sửa SmartManagement.
- [ ] T5.10 Phân biệt no match với query failure.
- [ ] T5.11 Log query duration và row count.
- [ ] T5.12 Test file có nhiều lot/status.

## Phase 6 — Schema jtecweb2 và ghi dữ liệu

- [ ] T6.1 Kiểm tra DDL hiện tại.
- [ ] T6.2 Chuẩn bị migration chỉ chạy trên jtecweb2 test sau approval.
- [ ] T6.3 Add đúng sáu cột nullable prefix SV.
- [ ] T6.4 Không thêm SVMachine; dùng machine hiện có.
- [ ] T6.5 Không thay id IDENTITY, data JSON hoặc field cũ.
- [ ] T6.6 Map TimeInput → SVTimeInput.
- [ ] T6.7 Map MemberInput → SVMemberInput.
- [ ] T6.8 Map NameMemberInput → SVNameMemberInput.
- [ ] T6.9 Map NumberLot → SVNumberLot.
- [ ] T6.10 Map CodeProduct → SVCodeProduct.
- [ ] T6.11 Map NumberCable → SVNumberCable.
- [ ] T6.12 Giữ machine = Environment.MachineName.
- [ ] T6.13 Dapper insert toàn bộ records và SV fields trong transaction.
- [ ] T6.14 Giữ data_date/created_at semantics V1.
- [ ] T6.15 Chốt no metadata policy trước code.
- [ ] T6.16 Không thêm SV fields vào ReportSeltec_DAP.

## Phase 7 — CSV và archive

- [ ] T7.1 Tạo CSV output path có cấu hình.
- [ ] T7.2 CSV gồm Soltec fields và sáu SV fields.
- [ ] T7.3 UTF-8 và CSV escaping chuẩn.
- [ ] T7.4 Chống duplicate khi retry bằng manifest/snapshot identity.
- [ ] T7.5 SQL commit, CSV export, server upload là state riêng.
- [ ] T7.6 Upload .upload → verify → finalize.
- [ ] T7.7 Retry PendingCsv không ghi SQL lại.
- [ ] T7.8 Retry PendingUpload không ghi SQL/CSV lại.
- [ ] T7.9 Server offline không xóa local data.
- [ ] T7.10 Không triển khai Excel.

## Phase 8 — Logging, recovery và nghiệm thu

- [ ] T8.1 Local log có rotation.
- [ ] T8.2 Log snapshot ID, machine, filename, phase, record count, error.
- [ ] T8.3 Recovery tất cả pending states sau restart.
- [ ] T8.4 Test Timer1 100 ms/worker gate.
- [ ] T8.5 Test file thay đổi trong khi copy.
- [ ] T8.6 Test parser invalid/truncated/CRC.
- [ ] T8.7 Test metadata phương án B, không lấy future status.
- [ ] T8.8 Test SQL fail giữa file và rollback toàn file.
- [ ] T8.9 Test retry không duplicate.
- [ ] T8.10 Test SmartManagement offline.
- [ ] T8.11 Test jtecweb2 offline.
- [ ] T8.12 Test CSV fail sau SQL commit.
- [ ] T8.13 Test server offline sau CSV/SQL.
- [ ] T8.14 Test kill/restart ở các checkpoint.
- [ ] T8.15 So sánh record count với V1 trên cùng file.
- [ ] T8.16 Xác minh không có write vào STOCKMANAGEMENT.
- [ ] T8.17 Build Debug/Release .NET Framework 4.8.

## Commit sequence đề xuất

1. Docs + config + database isolation.
2. Dapper repository.
3. Parser và tests.
4. Snapshot 100 ms + manifest.
5. Metadata query/matcher.
6. jtecweb2 migration + transactional insert.
7. CSV/idempotency.
8. Server archive/retry/recovery.
9. Integration test và nghiệm thu.

Không gộp toàn bộ vào một commit lớn. Không merge/deploy production trước khi owner nghiệm thu.
