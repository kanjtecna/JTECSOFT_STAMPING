# 08 — Batch import, Browse, CSV và updater

## Batch import

Giữ phân biệt V1:
- loadDat: automatic pipeline, ghi temp_report_seltec_dap.
- asyncData: batch import khác, ghi ReportSeltec_DAP.

Đợt này chỉ thêm SV metadata vào temp_report_seltec_dap. Không thêm SV columns vào ReportSeltec_DAP.

Nếu asyncData còn được dùng:
- Ghi qua MainDatabase connection string trỏ jtecweb2.
- Xác nhận dbo.ReportSeltec_DAP tồn tại trong jtecweb2.
- Không ghi STOCKMANAGEMENT production.
- Nên dùng parser chung, Dapper parameters, transaction và idempotency.

Designer V1 không thấy button2/event wiring tương ứng; không giả định batch handler là UI action đang hoạt động.

## Browse

Dùng paths cấu hình và đưa file vào queue xử lý/archive an toàn. Không báo upload thành công nếu chưa verify integrity. Không dựa CurrentDirectory ngầm.

## CSV — được triển khai

Owner chỉ yêu cầu CSV, chưa triển khai Excel.

Output dự kiến:
csv_path/{Machine}/yyyy-MM/{Machine}_yyyy-MM-dd.csv

CSV gồm các trường Soltec cần thiết và sáu metadata SV:
SVTimeInput, SVMemberInput, SVNameMemberInput, SVNumberLot, SVCodeProduct, SVNumberCable. Machine dùng cột machine hiện hữu.

Yêu cầu:
- UTF-8.
- Escape comma, quote và newline.
- Không lặp header.
- Retry không append trùng.
- CSV failure không làm mất snapshot.
- Sau khi SQL commit, retry CSV không ghi SQL lần nữa.
- CSV có trạng thái PendingCsv riêng.

Chọn cách lưu daily CSV hoặc per-snapshot fragment phải đảm bảo tính idempotent, không append mù rồi retry.

## Excel

Không thêm EPPlus, Excel button hoặc Excel report trong đợt này.

## Updater

Giữ updater V1 trừ khi task khác được duyệt. Paths updater phải cấu hình. Không kill process đang ghi dữ liệu mà không có shutdown mềm.
