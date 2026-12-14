# 12 — Validation và nghiệm thu

## Preflight

- [ ] Xác nhận jtecweb2 và SmartManagement cùng SQL Server instance.
- [ ] Xác nhận quyền SELECT SmartManagement.
- [ ] Xác nhận jtecweb2 temp_report_seltec_dap DDL.
- [ ] Xác nhận ReportSeltec_DAP trong jtecweb2 nếu batch import dùng.
- [ ] Xác nhận machine string và timezone/clock.
- [ ] Lấy binary fixture hợp lệ.
- [ ] Owner xác minh Soltec file generation; hiện giữ 100 ms.

## Build/runtime

- [ ] Build Debug/Release .NET Framework 4.8.
- [ ] Dapper tương thích net48.
- [ ] Timer1 Interval = 100 ms.
- [ ] Startup xử lý file hiện có.
- [ ] Mutex và single-flight.
- [ ] UI không bị block bởi parser/SQL/upload.

## Snapshot/parser

- [ ] Source ổn định trước và sau copy.
- [ ] Không overwrite snapshot.
- [ ] ReadExactly.
- [ ] Validate header, version, size, offset.
- [ ] Validate record signature, type, CRC.
- [ ] Truncated file và invalid DateTime.
- [ ] Source đổi sau snapshot không bị xóa nhầm.
- [ ] Record count/fields khớp fixture/V1.

## Metadata

- [ ] Machine khớp Environment.MachineName.
- [ ] Dapper query một lần theo file.
- [ ] Query anchor <= MinRecordTime.
- [ ] Range status trong (Min, Max].
- [ ] Mỗi record nhận latest TimeInput <= record._date.
- [ ] Không lấy status tương lai.
- [ ] TimeInput trùng: ID lớn nhất thắng.
- [ ] File có nhiều lot.
- [ ] No match khác query timeout.
- [ ] Không có schema/index change trên SmartManagement.

## jtecweb2

- [ ] MainDatabase Initial Catalog = jtecweb2.
- [ ] Tất cả write vào jtecweb2.
- [ ] Không write STOCKMANAGEMENT.
- [ ] Không write DatabaseRepairPart.
- [ ] Chỉ temp_report_seltec_dap có SV fields.
- [ ] Sáu cột SV nullable đúng type/length/collation.
- [ ] Không SVMachine; machine hiện tại được dùng.
- [ ] id IDENTITY và JSON data không đổi.
- [ ] Parameters và transaction toàn file.
- [ ] Retry không duplicate.
- [ ] data_date/created_at semantics V1 giữ nguyên.

## CSV

- [ ] UTF-8 và escaping chuẩn.
- [ ] Không lặp header.
- [ ] Retry không append duplicate.
- [ ] CSV fail không mất snapshot.
- [ ] CSV retry không ghi SQL lại.
- [ ] Có sáu metadata fields.
- [ ] Không có Excel/EPPlus.

## Offline/recovery

- [ ] SmartManagement offline.
- [ ] jtecweb2 offline.
- [ ] Server offline.
- [ ] App kill khi Processing.
- [ ] App kill sau SQL commit trước CSV.
- [ ] App kill sau CSV trước upload.
- [ ] Restart tiếp tục đúng state.
- [ ] Không xóa snapshot chưa hoàn thành.

## Nghiệm thu

- [ ] So sánh record count với V1.
- [ ] So sánh field Soltec trên cùng input.
- [ ] Đối chiếu SV theo TimeInput.
- [ ] Xác nhận không write production.
- [ ] CSV/SQL nhất quán.
- [ ] Retry/recovery đã kiểm thử.
- [ ] Owner phê duyệt trước production deployment.
