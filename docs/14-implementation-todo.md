# 14 — TODO triển khai nâng cấp V1 (Rename-first)

Tài liệu này theo dõi implementation trên nhánh `feature/stamping-rename-first`, dựa trên V1 commit `955cbb86e94de8b320980c82a3a5a8072ecb05ff`. Nhánh triển khai được tạo từ main commit `d7846428572e683cb1997d8e2be9adcdf9e4ffb0`. Không sửa main và không deploy thẳng production.

## Trạng thái tổng thể

- [x] Chốt V1, WinForms .NET Framework 4.8, Timer1 100 ms.
- [x] Chốt jtecweb2 là database ghi thử nghiệm; SmartManagement chỉ SELECT.
- [x] Chốt metadata theo latest TimeInput <= từng Record_st._date; nếu không có metadata thì để trống.
- [x] Chốt lưu source ID vào SVMetadataID và sáu trường SV còn lại.
- [x] Chốt Rename-first: rename temp.bin ổn định trong cùng thư mục sang tên duy nhất; xử lý file đã rename.
- [x] Chốt CSV riêng cho từng snapshot/file đã rename.
- [x] Source V2 đã được kiểm tra: ParseBinFile đọc trực tiếp FileShare.ReadWrite, không có CopyStableFile/FilesAreEqual/ReadExactly; không mô tả các hàm đó là code V2 hiện hữu.
- [ ] Nghiệm thu hành vi Soltec thực tế: đóng file, cho phép rename, tạo lại temp.bin và không ghi tiếp vào generation đã rename.
- [ ] Chạy migration trên jtecweb2 sau khi kiểm tra schema và kiểu ID source.
- [x] Build Release .NET Framework 4.8 trên Windows GitHub Actions tại commit `e197087d95ba2b407510d0194e6133e27a842a91` (run `49240230990`, artifact `asyncDataSoltec-net48-release`).\n- [ ] Build Debug và integration/soak test tại máy Soltec trước khi đưa vào sản xuất.

## Phase 0 — Preflight/điều kiện còn mở

- [x] T0.1 Xác nhận V1 làm baseline và tạo branch nâng cấp riêng.
- [x] T0.2 Owner xác nhận jtecweb2 và SmartManagement cùng SQL Server instance.
- [x] T0.3 Owner xác nhận MainDatabase có quyền SELECT SmartManagement và ghi jtecweb2.
- [ ] T0.4 Kiểm tra thực tế dbo.temp_report_seltec_dap tại jtecweb2 có đúng DDL và chưa có SV columns không tương thích.
- [ ] T0.5 Kiểm tra source SmartManagement ID là int/bigint hoặc kiểu numeric chuyển được bigint. Code/migration hiện dùng bigint.
- [ ] T0.6 Kiểm tra index, duplicate và consumer hiện có của temp_report_seltec_dap trước nghiệm thu.
- [x] T0.7 Owner xác nhận Machine mapping bằng Environment.MachineName.
- [x] T0.8 Owner xác nhận TimeInput và Record_st._date cùng timezone/clock.
- [ ] T0.9 Cung cấp golden .bin fixture để đối chiếu record count và giá trị.
- [x] T0.10 Owner chấp thuận triển khai theo giả định Soltec đóng file sau khi ghi và tạo lại temp.bin sau khi rename.
- [x] T0.11 Owner chốt không có metadata phù hợp thì lưu record, bảy cột SV NULL.
- [x] T0.12 Chọn CSV UTF-8 theo từng file đã rename, không append daily CSV.
- [ ] T0.13 Thực hiện nghiệm thu 10–20 lần rename/recreate trên máy Soltec thật.

**Gate production:** chưa triển khai production cho tới khi schema jtecweb2 được kiểm tra, script migration được duyệt/chạy, biến JTEC_MAIN_DATABASE được cấu hình và Rename-first pass thử nghiệm thực tế.

## Phase 1 — Cấu hình và cô lập database

- [x] T1.1 Đọc MainDatabase từ biến môi trường JTEC_MAIN_DATABASE hoặc ConfigurationManager.ConnectionStrings["MainDatabase"].
- [x] T1.2 Từ chối connection string nếu Initial Catalog khác jtecweb2.
- [x] T1.3 Bổ sung path_soltec, path_browse, server_path, local_data_path, csv_path, stable_samples, retry_interval_seconds.
- [x] T1.4 Bỏ credentials hard-code khỏi DataAccess.
- [x] T1.5 Chuyển UI unhandled exception logging sang local Logs/application-errors.log.
- [x] T1.6 Khóa luồng asyncData và loadDat cũ vì chúng ghi vào STOCKMANAGEMENT; không cho phép batch legacy chạy.
- [x] T1.7 Rà source sau build: legacy batch/loadDat paths đã bị khóa; không còn active SQL write tới STOCKMANAGEMENT/DatabaseRepairPart. Đây là source audit, chưa thay thế kiểm thử runtime.
- [ ] T1.8 Cấu hình JTEC_MAIN_DATABASE bằng secret/environment variable trên máy triển khai; không lưu mật khẩu trong Git.
- [ ] T1.9 Rotate SQL credentials từng được commit trong lịch sử repository.

## Phase 2 — Dapper và data access

- [x] T2.1 Thêm Dapper tương thích .NET Framework 4.8.
- [x] T2.2 Giữ System.Data.SqlClient của .NET Framework; không chuyển sang Microsoft.Data.SqlClient.
- [x] T2.3 Tất cả SQL sử dụng parameter binding.
- [x] T2.4 Query metadata một round-trip cho mỗi file.
- [x] T2.5 Transaction Serializable cho toàn bộ records của một file; rollback toàn file khi lỗi.
- [x] T2.6 Idempotency check theo machine + no + created_at.
- [ ] T2.7 Kiểm tra dữ liệu duplicate thực tế và hiệu năng locking trước production.

## Phase 3 — Rename-first intake và Timer1

- [x] T3.1 Giữ xử lý ngay khi startup và đặt Timer1 = 100 ms tường minh ở Designer/runtime.
- [x] T3.2 Kiểm tra Length + LastWriteTimeUtc qua nhiều lần poll; mặc định hai sample.
- [x] T3.3 Mở file guard FileShare.Delete để không share read/write; rename khi handle còn mở.
- [x] T3.4 Dùng File.Move trong cùng thư mục/volume để đổi temp.bin thành yyyyMMdd_HHmmss_fff_MACHINE_GUID_temp.bin.
- [x] T3.5 Nếu file bận hoặc rename lỗi, không xóa nguồn; retry ở poll tiếp theo.
- [x] T3.6 Queue file đã rename vào một worker tuần tự; Timer1 không parse/SQL/CSV/upload.
- [x] T3.7 Recovery file đã rename còn ở thư mục Pro-Lite và file local InComplete/PendingUpload khi restart.
- [ ] T3.8 Xác nhận Soltec tạo temp.bin mới sau rename và không tiếp tục ghi generation cũ.
- [ ] T3.9 Kiểm thử burst: nhiều file đến trong khi worker đang xử lý file trước.

## Phase 4 — Binary parser

- [x] T4.1 Tách SoltecBinaryParser khỏi Form1.
- [x] T4.2 ReadExactly cho header và record.
- [x] T4.3 Validate CFMLHEAD, header 64, version 0.3, record size 896.
- [x] T4.4 Validate offset, file length và record boundary.
- [x] T4.5 Validate CFMLRCRD, type 0/1, DateTime và CRC32.
- [x] T4.6 Giữ mapping Record_st V1.
- [ ] T4.7 Đối chiếu parser với golden fixture thực tế và record count V1.

## Phase 5 — Metadata matcher phương án B

- [x] T5.1 Query ID, TimeInput và sáu trường được phép từ SmartManagement.
- [x] T5.2 Lấy anchor mới nhất <= MinRecordTime và các status trong (MinRecordTime, MaxRecordTime].
- [x] T5.3 Lọc theo Machine, TimeInput NOT NULL; không đọc status tương lai.
- [x] T5.4 Sort TimeInput, ID và tìm kiếm nhị phân cho từng record.
- [x] T5.5 ID lớn hơn thắng nếu TimeInput trùng.
- [x] T5.6 Lưu source ID vào SVMetadataID; no match trả NULL cho cả bảy trường.
- [x] T5.7 Query failure làm file chuyển InComplete để retry, không coi là no metadata.
- [ ] T5.8 Xác minh kiểu ID source numeric và khả năng CONVERT(bigint, ID).

## Phase 6 — Schema jtecweb2 và transactional insert

- [x] T6.1 Tạo migration idempotent có USE jtecweb2 và guard DB_NAME.
- [x] T6.2 Migration thêm bảy cột nullable; không drop/recreate bảng, không thay IDENTITY/JSON/các cột cũ.
- [x] T6.3 Ghi SVMetadataID + sáu SV fields bằng Dapper.
- [x] T6.4 Giữ machine = Environment.MachineName.
- [x] T6.5 Giữ semantics V1: data_date = thời điểm xử lý; created_at = Record_st._date.
- [ ] T6.6 Kiểm tra migration script và source ID type trước khi chạy.
- [ ] T6.7 Owner/DBA chạy script trên đúng jtecweb2 và xác minh schema sau migration.
- [ ] T6.8 Xác minh table target và consumer không có yêu cầu cột khác.

## Phase 7 — CSV và archive

- [x] T7.1 Xuất một CSV UTF-8 theo từng file đã rename, không dùng Excel.
- [x] T7.2 CSV có dữ liệu Soltec, SVMetadataID và sáu SV fields; có CSV escaping.
- [x] T7.3 Retry tạo lại CSV cùng tên snapshot, không append trùng.
- [x] T7.4 Archive binary lên server bằng .upload → SHA-256 verify → finalize.
- [x] T7.5 Nếu server/archive thất bại, giữ file trong local InComplete để retry.
- [ ] T7.6 Kiểm thử server offline, partial upload và duplicate destination.
- [ ] T7.7 Chốt thời hạn retention/dọn dẹp Complete, InComplete, Error.

## Phase 8 — Build, kiểm thử và nghiệm thu\n\n- [x] T8.0 Windows CI Restore NuGet + Build Release thành công tại commit `e197087d95ba2b407510d0194e6133e27a842a91`; artifact được lưu trong Actions run `49240230990`.

- [ ] T8.1 Restore NuGet và build Debug .NET Framework 4.8.
- [x] T8.2 Build Release .NET Framework 4.8 qua Windows CI thành công (run `49240230990`).
- [ ] T8.3 Test file binary hợp lệ, empty, truncated, wrong header, wrong version, CRC mismatch.
- [ ] T8.4 Test rename khi Soltec đóng file và khi file đang mở.
- [ ] T8.5 Test rename rồi thao tác tiếp trên Pro-Lite; xác nhận temp.bin được tạo lại.
- [ ] T8.6 Test nhiều lần đo liên tiếp trong lúc worker xử lý.
- [ ] T8.7 Test SQL rollback và retry không duplicate.
- [ ] T8.8 Test metadata tie-break ID lớn nhất, no match NULL, không chọn future status.
- [ ] T8.9 Test CSV retry và server archive retry.
- [ ] T8.10 Kill/restart tại các thời điểm sau rename, sau SQL, sau CSV và trong upload.
- [ ] T8.11 So sánh record count với V1 trên cùng golden fixture.
- [x] T8.12 Source audit xác nhận active application SQL write chỉ đi qua connection factory giới hạn jtecweb2; cần xác minh DB runtime khi triển khai.
- [ ] T8.13 Chạy soak test trong ca sản xuất thử có giám sát.

## Cấu hình triển khai

1. Cập nhật config.ini paths theo máy Soltec.
2. Tạo biến môi trường máy `JTEC_MAIN_DATABASE` trỏ tới SQL Server với `Initial Catalog=jtecweb2`; giữ mật khẩu ngoài Git.
3. Xác minh quyền SELECT SmartManagement và INSERT/SELECT jtecweb2.
4. Xác minh ID source là numeric; sau đó DBA/owner chạy `docs/sql/001-add-seltec-metadata-columns.sql`.
5. Build/copy bản release; không ghi đè bản production cũ trước khi có test rollback.
6. Chạy thử rename/recreate và đối chiếu SQL/CSV/archive.

**Không tự động chạy SQL migration. Không merge main hoặc deploy production trước khi các gate chưa hoàn thành.**
