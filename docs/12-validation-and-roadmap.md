# 12 — Validation, thông tin cần xác minh và roadmap

## Checklist build/runtime

- [ ] Mở solution bằng Visual Studio có .NET Framework 4.8 targeting pack.
- [ ] Build Debug và Release.
- [ ] Xác minh Newtonsoft.Json restore.
- [ ] Chạy với config.ini hợp lệ.
- [ ] Kiểm tra Mutex ngăn instance thứ hai.
- [ ] Kiểm tra minimize/NotifyIcon.
- [ ] Xác minh app tiếp tục chạy khi minimize.

## Checklist configuration/filesystem

- [ ] config.ini thiếu hoặc thiếu key.
- [ ] path_soltec không tồn tại.
- [ ] Không có quyền đọc/xóa input.
- [ ] Không có quyền ghi server_path.
- [ ] Network share offline.
- [ ] CurrentDirectory khác BaseDirectory.
- [ ] Temp/destination file cùng tên đã tồn tại.
- [ ] Local fallback có được sync back không?

## Checklist binary parser

- [ ] File .bin hợp lệ đã xác nhận.
- [ ] Header signature sai.
- [ ] Header size/version/record size sai.
- [ ] File truncate trong header hoặc record.
- [ ] Record signature sai.
- [ ] CRC mismatch.
- [ ] Type không hỗ trợ.
- [ ] Timestamp không hợp lệ.
- [ ] Offset vượt file size.
- [ ] Nhiều record và record no/time lặp.
- [ ] Đối chiếu record count/field values với nguồn.

## Checklist database

- [ ] SQL unavailable.
- [ ] Login thiếu permission.
- [ ] Timeout.
- [ ] JSON có dấu nháy đơn.
- [ ] Insert fail giữa file.
- [ ] Retry sau partial insert.
- [ ] Duplicate behavior.
- [ ] Xác minh data_date / created_at.
- [ ] Downstream report còn đúng.

## Checklist batch/update

- [ ] Nhiều .bin trong working directory.
- [ ] Tên file đã tồn tại trong complete.
- [ ] File sai format đã bị move.
- [ ] SQL fail sau một số record.
- [ ] Cleanup với LastWriteTime đúng ngày -29.
- [ ] PathUpdate.txt thiếu/sai.
- [ ] Share không ping được.
- [ ] Source executable mới hơn.
- [ ] AutoUpdate.exe thiếu/lỗi.
- [ ] Có rollback sau update fail.

## Thông tin cần owner/môi trường thật xác minh

| Hạng mục | Cần thu thập | Lý do |
|---|---|---|
| SQL schema | DDL, datatype, nullability, indexes, triggers | Đảm bảo insert/schema change |
| SQL consumers | Report, job, view, service đọc các bảng | Hiểu staging/final lifecycle |
| Timestamp | Nghĩa nghiệp vụ data_date và created_at | Tránh đảo timestamp |
| File handoff | Soltec rewrite, append hay atomic rename | Xác định file đã hoàn tất |
| Binary spec | Tài liệu CFML, CRC, version | Xác nhận parser |
| Fixture | File .bin hợp lệ và expected values | Viết golden-file tests |
| Operations | Số máy, tần suất, SLA | Thiết kế polling |
| Retention | Chính sách .bin/.dat/complete | Không xóa dữ liệu cần giữ |
| Update | PathUpdate.txt, AutoUpdate.exe, network share | Xác nhận deploy |
| Security | SQL owner, signing certificate owner | Rotate secret/key |

## Roadmap đề xuất (không tự động triển khai)

### Phase A — Security/SQL
- [ ] Rotate SQL credential đã commit.
- [ ] Chuyển secrets ra khỏi source.
- [ ] Parameterize mọi truy vấn.
- [ ] Sửa connection/resource lifecycle.
- [ ] Sửa hoặc loại bỏ DataAccess method lỗi sau khi kiểm tra consumer.
- [ ] Logging SQL errors an toàn.

### Phase B — Parser
- [ ] Tách parser khỏi Form1.
- [ ] Tạo ReadExactly helper tương thích .NET Framework 4.8.
- [ ] Validate file size/offset/record boundaries.
- [ ] Dùng parser chung cho automatic và batch.
- [ ] Chốt error policy.
- [ ] Tạo golden-file tests.

### Phase C — Import an toàn
- [ ] Xác định business key với owner.
- [ ] Kiểm tra unique constraint phù hợp.
- [ ] Thiết kế transaction/batch commit.
- [ ] Có trạng thái processing/success/failed.
- [ ] Archive có kiểm chứng.
- [ ] Không delete source trước commit và archive xác nhận.
- [ ] Retry không tạo duplicate.

### Phase D — Kiến trúc/vận hành
- [ ] Tách configuration, parser, import service, repository và UI.
- [ ] Chuyển I/O khỏi UI thread.
- [ ] Thêm cancellation và single-flight.
- [ ] Thêm health/diagnostic status.
- [ ] Chuẩn hóa update version/checksum/rollback.

## Tiêu chí hoàn thành phase

- Build trên target framework thực.
- Test đã chạy và kết quả được ghi rõ.
- Không regression record count/field mapping.
- DB consumers được xác nhận.
- Docs đồng bộ với code.
- Rủi ro còn lại được liệt kê.

Không chạy import thử trên production DB nếu chưa được phê duyệt. Dùng fixture và database test/backup. Không đưa dữ liệu sản xuất nhạy cảm vào public repository.
