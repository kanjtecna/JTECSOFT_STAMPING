# 11 — Quy trình AI Agent

## Trước khi làm việc

1. Đọc README.
2. Đọc 13-approved-architecture-and-decisions.md.
3. Đọc 14-implementation-todo.md.
4. Đọc các file chuyên đề.
5. Kiểm tra branch/commit/status/diff.
6. Chỉ sửa source khi owner cho phép implementation.

## Bắt buộc giữ

- Không rewrite V1.
- Không nâng .NET Framework 4.8.
- Timer1 100 ms, startup processing.
- Dapper tương thích net48.
- MainDatabase trỏ jtecweb2.
- SmartManagement chỉ SELECT.
- Metadata phương án B, match per record.
- Chỉ 6 SV fields trong temp_report_seltec_dap.
- Machine dùng cột hiện tại.
- Chỉ CSV, chưa Excel.
- Không CLRMD/MemoryReaderHelper.

## Trước mỗi change

Ghi nhận:
- Entry point/event/timer.
- File state và output paths.
- Parser/record fields ảnh hưởng.
- SQL database/table/columns.
- Metadata time range và machine.
- Transaction boundary/idempotency.
- CSV/server state.
- Recovery khi process crash.
- Đảm bảo không có write sang production.

## Database rules

- Không ghi STOCKMANAGEMENT.
- Không ghi DatabaseRepairPart.
- Exception log local trừ khi jtecweb2 log table được xác nhận.
- Không hard-code database names trong nhiều câu query.
- Không chạy migration production.
- Chỉ add sáu SV columns nullable vào jtecweb2 temp table.
- Không sửa SmartManagement hoặc tạo index.

## Error handling

- No metadata khác query failure.
- SmartManagement timeout: giữ snapshot và retry.
- No matching status: dùng policy owner chốt.
- jtecweb2 write fail: rollback toàn file.
- CSV/server fail sau commit: retry đúng stage, không ghi SQL lại.

## Báo cáo

Mỗi phase ghi file/method thay đổi, SQL target, migration, tests thực chạy, record count so với V1, metadata mapping, retry/restart behavior và risks.

Cập nhật docs cùng code. Không tuyên bố đã test nếu chỉ đọc source hoặc build.
