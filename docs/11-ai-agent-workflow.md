# 11 — Quy trình làm việc dành cho AI Agent

## Mục tiêu

Agent phải hiểu phạm vi thay đổi, giữ nghiệp vụ đã xác nhận, tránh mất dữ liệu và để lại đủ thông tin cho người/agent tiếp theo.

## Khi nhận task

1. Đọc docs/README.md và tài liệu chuyên đề.
2. Kiểm tra branch, commit, git status, diff.
3. Giữ nguyên các thay đổi chưa commit của user.
4. Xác định task liên quan automatic ingestion, parser, SQL, batch import, Browse, lifecycle/UI, updater hay logging/security.
5. Nếu nhiều pipeline bị ảnh hưởng, đọc các docs chuyên đề tương ứng.

## Trước khi sửa code

Phải ghi nhận:
- Entry point / event / timer.
- Input và output files.
- Parser, DTO, CRC có bị ảnh hưởng không.
- SQL table và columns được ghi.
- Error/retry/delete hiện tại.
- Nguy cơ duplicate, overwrite hoặc mất file.
- Downstream consumer cần kiểm tra.

Không suy schema hoặc nghiệp vụ downstream từ tên biến/tên bảng.

## Khi triển khai

- Thay đổi nhỏ nhất đủ giải quyết task.
- Không trộn thay đổi nghiệp vụ và cleanup không liên quan.
- Không nhân đôi parser.
- Dùng parameterized SQL.
- Dùng using/finally cho tài nguyên.
- Giữ source file tới khi import được xác nhận bền vững.
- Xem xét idempotency cho mọi retry.
- Không commit secret, private key hoặc dữ liệu production.
- Không sửa generated files trực tiếp nếu có cách sửa designer/project settings đúng.

## Kiểm thử

Tham chiếu 12-validation-and-roadmap.md. Build đúng .NET Framework 4.8; test parser với fixture; test DB parameterization/resource cleanup; test failure/retry/duplicate/partial import. Không ghi vào production DB nếu chưa được cho phép.

Không tuyên bố đã test nếu chỉ đọc code hoặc chỉ build mà không chạy test.

## Báo cáo hoàn thành

Mỗi task/PR ghi:
1. Vấn đề và root cause.
2. Luồng cũ và mới.
3. File/method thay đổi.
4. Tác động DB/schema.
5. Test thực sự chạy và kết quả.
6. Rủi ro còn lại / điều owner cần xác nhận.
7. Cách rollback.

## Cập nhật tài liệu cùng PR

- Architecture: 02
- Config: 03
- Lifecycle/UI: 04
- Automatic ingestion: 05
- Binary parser: 06
- SQL/DataAccess: 07
- Batch/Browse/Updater: 08
- Logging/security: 09
- Constraints: 10
- Agent workflow: 11
- Validation/roadmap: 12
- Index/routing: README và AI_AGENT_GUIDE

## Cần owner xác nhận trước khi

- Đổi bảng SQL hoặc nghĩa cột.
- Đổi offset, CRC, version hoặc format.
- Thay policy skip record hay fail toàn file.
- Thay retention/archive hoặc delete behavior.
- Thay fallback khi server share down.
- Rotate signing certificate hoặc đổi publish process.
- Đổi updater production.
