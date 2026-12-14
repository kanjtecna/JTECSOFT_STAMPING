# JTECSOFT_STAMPING — Tài liệu dự án

Bộ tài liệu này được chia thành các chuyên đề độc lập. Mở đúng file theo chủ đề cần hiểu, không cần đọc một tài liệu dài duy nhất.

**Snapshot source đã khảo sát:** nhánh main, commit 955cbb86e94de8b320980c82a3a5a8072ecb05ff (14-12-2026). Trước khi sửa code, hãy kiểm tra branch/commit mới nhất và xác nhận hành vi chưa thay đổi.

## Bắt đầu nhanh

- Người mới hoặc AI Agent: đọc AI_AGENT_GUIDE.md, 01-project-overview.md và 02-architecture-and-source-map.md.
- Luồng tự động lấy dữ liệu: 05-automatic-file-ingestion.md.
- Định dạng binary / CRC / Record_st: 06-soltec-binary-format.md.
- SQL / bảng / DataAccess: 07-database-and-data-access.md.
- Khởi động, Timer, tray icon: 04-app-lifecycle-and-ui.md.
- Batch import, Browse, updater: 08-manual-import-and-update.md.
- Logging, lỗi, bảo mật: 09-logging-errors-and-security.md.

## Danh mục

| File | Nội dung |
|---|---|
| AI_AGENT_GUIDE.md | Điểm vào nhanh, nguyên tắc và định tuyến tài liệu cho agent. |
| 01-project-overview.md | Mục đích, công nghệ, phạm vi và thuật ngữ. |
| 02-architecture-and-source-map.md | Kiến trúc, sơ đồ component, trách nhiệm file source. |
| 03-configuration.md | config.ini, App.config, đường dẫn và triển khai. |
| 04-app-lifecycle-and-ui.md | Program.Main, Form1, Mutex, Timer, NotifyIcon, UI events. |
| 05-automatic-file-ingestion.md | Theo dõi temp.bin, copy/archive, parse, delete và retry. |
| 06-soltec-binary-format.md | Header, record, offset, DTO, CRC32B, parser risks. |
| 07-database-and-data-access.md | Hai pipeline SQL, bảng đích, column mapping, DataAccess. |
| 08-manual-import-and-update.md | asyncData, Browse, cleanup complete, AutoUpdate. |
| 09-logging-errors-and-security.md | app_log, SQL exception log, credential, SQL injection, resource lifecycle. |
| 10-known-issues-and-design-constraints.md | Known issues, các hành vi phải phân biệt, invariants. |
| 11-ai-agent-workflow.md | Quy trình agent trước/sau khi sửa code. |
| 12-validation-and-roadmap.md | Checklist test, thông tin cần xác minh, roadmap. |

## Định tuyến theo task

| Task | Đọc |
|---|---|
| Cấu hình máy Soltec / thư mục server | 03 → 05 → 10 |
| Thay đổi phát hiện file mới | 04 → 05 → 10 → 12 |
| Parser / CRC / Record_st | 06 → 05 → 07 → 10 → 12 |
| SQL / bảng / column mapping | 07 → 09 → 10 → 12 |
| Startup / Timer / tray | 04 → 09 |
| Batch import / Browse | 08 → 06 → 07 → 10 |
| AutoUpdate | 08 → 03 → 09 |
| Refactor kiến trúc | 02 → 10 → 11 → 12 |

## Quy ước độ tin cậy

- Đã thấy trong code: được thể hiện trực tiếp trong source.
- Suy luận: dựa trên tên bảng/biến hoặc cách gọi; cần xác nhận.
- Chưa xác minh: cần DDL, file mẫu, môi trường vận hành hoặc owner xác nhận.

Repository không có DDL SQL, test project, tài liệu binary chính thức hoặc source AutoUpdate.exe. Không biến suy luận thành sự thật đã xác nhận.

## Duy trì tài liệu

Cập nhật file chuyên đề tương ứng cùng PR với code. Nếu thay đổi kiến trúc hoặc cấu trúc docs, cập nhật cả file này và AI_AGENT_GUIDE.md. Không ghi password, connection string đầy đủ, private key hoặc dữ liệu sản xuất nhạy cảm.
