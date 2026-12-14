# JTECSOFT_STAMPING — Tài liệu dự án

Bộ tài liệu chia theo chuyên đề. **Quyết định triển khai chính thức cho đợt nâng cấp hiện tại nằm trong 13-approved-architecture-and-decisions.md và 14-implementation-todo.md.**

## Trạng thái nâng cấp

- Giữ V1: WinForms, .NET Framework 4.8.
- Timer1 mục tiêu 100 ms, xử lý ngay khi khởi động.
- Dùng Dapper tương thích .NET Framework 4.8.
- Mọi thao tác ghi thử nghiệm phải vào jtecweb2.
- SmartManagement chỉ là nguồn SELECT metadata.
- Metadata ghép theo từng record: TimeInput mới nhất nhưng không vượt Record_st._date.
- Chỉ bổ sung sáu cột SV vào jtecweb2.dbo.temp_report_seltec_dap; dùng cột machine hiện hữu.
- Chỉ xuất CSV; Excel chưa triển khai.
- Chưa chỉnh sửa source code hoặc database trong đợt cập nhật tài liệu này.

## Bắt đầu nhanh

1. AI Agent đọc AI_AGENT_GUIDE.md.
2. Đọc 13-approved-architecture-and-decisions.md.
3. Đọc 14-implementation-todo.md.
4. Đọc tài liệu chuyên đề phù hợp.
5. Kiểm tra branch/commit/git status trước khi sửa code.

## Danh mục

| File | Nội dung |
|---|---|
| AI_AGENT_GUIDE.md | Điểm vào dành cho AI Agent. |
| 01-project-overview.md | Mục đích, công nghệ, phạm vi. |
| 02-architecture-and-source-map.md | Kiến trúc và quan hệ source. |
| 03-configuration.md | Connection string trung tâm và paths. |
| 04-app-lifecycle-and-ui.md | WinForms lifecycle, Timer1 100 ms, workers. |
| 05-automatic-file-ingestion.md | Snapshot và pipeline tự động. |
| 06-soltec-binary-format.md | Header, record, CRC, parser. |
| 07-database-and-data-access.md | jtecweb2, SmartManagement, Dapper, metadata mapping. |
| 08-manual-import-and-update.md | Batch import, Browse, CSV, updater. |
| 09-logging-errors-and-security.md | Logging, secrets, SQL security. |
| 10-known-issues-and-design-constraints.md | Rủi ro và invariants. |
| 11-ai-agent-workflow.md | Quy trình agent. |
| 12-validation-and-roadmap.md | Checklist kiểm thử và nghiệm thu. |
| 13-approved-architecture-and-decisions.md | Hợp đồng kiến trúc/decisions đã xác nhận. |
| 14-implementation-todo.md | TODO theo phase. |

## Định tuyến

| Task | Đọc |
|---|---|
| Timer/snapshot | 04 → 05 → 10 → 12 → 13 |
| Binary parser | 06 → 05 → 07 → 12 |
| Metadata SmartManagement | 07 → 13 → 14 |
| SQL jtecweb2/Dapper | 07 → 09 → 13 → 14 |
| Connection/path | 03 → 05 → 07 |
| CSV | 08 → 05 → 12 |
| Bắt đầu task nâng cấp | AI_AGENT_GUIDE → 13 → 14 |

## Quy ước

- Nội dung đã xác nhận: yêu cầu trực tiếp của owner.
- Đề xuất kỹ thuật: cần kiểm thử hoặc owner chốt.
- Cần xác minh: phụ thuộc DDL, file mẫu, SQL instance hoặc máy vận hành.
- Không tự suy luận schema/downstream.
- Không chạy lệnh ghi production.
- SmartManagement không được sửa schema hoặc tạo index.
