# AI Agent Guide — JTECSOFT_STAMPING

Đây là trang điều hướng dành cho AI Agent. Nội dung chi tiết được tách theo chủ đề trong thư mục docs.

## Quy trình bắt đầu

1. Đọc README.md để xác định tài liệu theo task.
2. Khi mới nhận repository, đọc 01-project-overview.md và 02-architecture-and-source-map.md.
3. Trước khi sửa code, đọc 11-ai-agent-workflow.md và 10-known-issues-and-design-constraints.md.
4. Kiểm tra branch, commit, git status và diff; không giả định working tree sạch hoặc giống main.
5. Mở đúng source method liên quan để xác minh tài liệu còn khớp snapshot.

## Chọn tài liệu theo task

- Cấu hình/đường dẫn: 03-configuration.md
- Startup, Timer, NotifyIcon, UI: 04-app-lifecycle-and-ui.md
- Automatic pipeline: 05-automatic-file-ingestion.md
- Binary parser / CRC / record fields: 06-soltec-binary-format.md
- SQL / DataAccess: 07-database-and-data-access.md
- Batch / Browse / updater: 08-manual-import-and-update.md
- Logging / security: 09-logging-errors-and-security.md
- Known issues / invariants: 10-known-issues-and-design-constraints.md
- Agent workflow: 11-ai-agent-workflow.md
- Validation / roadmap: 12-validation-and-roadmap.md

## Các nguyên tắc bắt buộc

- Không gộp loadDat() và asyncData(): chúng ghi vào hai bảng SQL khác nhau.
- ConvertBinToDat() chỉ copy bytes, không decode binary.
- Browse handler chỉ copy file, không insert SQL.
- Không đổi offset, record length, accepted version hoặc CRC nếu chưa có file mẫu và kiểm thử.
- Không đổi ý nghĩa/thứ tự data_date và created_at khi chưa xác minh DDL/downstream.
- Không xóa input trước khi xác nhận dữ liệu đã được ghi bền vững.
- Không thêm secrets vào source, docs, log hoặc fixture.
- Không rewrite toàn app cho một task cục bộ.

## Snapshot và giới hạn

Source được phân tích: main tại commit 955cbb86e94de8b320980c82a3a5a8072ecb05ff, ngày 14-12-2026. Schema SQL, Soltec official spec, hành vi ghi file của phần mềm nguồn và downstream consumers chưa được xác minh độc lập. Xem 12-validation-and-roadmap.md.
