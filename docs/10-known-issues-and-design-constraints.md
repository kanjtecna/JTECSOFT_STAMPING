# 10 — Known issues và design constraints

## Các quyết định phải giữ

1. V1 là baseline.
2. WinForms .NET Framework 4.8.
3. Timer1 100 ms, xử lý ngay khi startup.
4. Dapper, không nâng .NET 8.
5. Test writes vào jtecweb2.
6. SmartManagement chỉ SELECT.
7. Metadata phương án B theo từng record.
8. Chỉ temp_report_seltec_dap có SV fields.
9. Thêm đúng sáu cột SV, không SVMachine.
10. Machine dùng cột machine hiện hữu.
11. Chỉ CSV, không Excel.
12. Không CLRMD.
13. Không sửa SmartManagement hoặc tạo index trên đó.

## Các vấn đề V1 cần khắc phục

- SQL credentials hard-coded.
- SQL string concatenation.
- Không transaction toàn file.
- Retry duplicate.
- Daily .dat overwrite.
- Chỉ dựa LastWriteTime để đánh giá file.
- FileStream.Read một lần.
- DataAccess connection lifecycle chưa đúng.
- Timer1 chạy UI thread.
- ProcessSoltecFile lỗi chỉ Debug.WriteLine.
- Program exception logging ghi STOCKMANAGEMENT.
- sqlBulkCopy hard-code DatabaseRepairPart.
- asyncData ghi STOCKMANAGEMENT.ReportSeltec_DAP.

## Các điểm cần kế thừa V2

- CopyStableFile/source recheck.
- FilesAreEqual/fingerprint.
- ReadExactly.
- Transaction.
- Parameterized SQL.
- Idempotent retry.
- Upload .upload, verify, finalize.
- Local pending queue/recovery.
- Nhưng không kế thừa Timer1 1 giờ.

## Các điểm chỉ lấy từ V3

- CSV export có metadata sản xuất.

Không lấy .NET 8, CLRMD memory reader, V3 SQL schema, Excel/EPPlus.

## Metadata invariants

- Source: TimeInput, MemberInput, NameMemberInput, NumberLot, CodeProduct, NumberCable, Machine.
- Target: SVTimeInput, SVMemberInput, SVNameMemberInput, SVNumberLot, SVCodeProduct, SVNumberCable.
- Machine dùng cột machine.
- Không thêm SVMachine.
- Match status có TimeInput <= record._date; không lấy status tương lai.
- ID nguồn chỉ tie-break, không persist.

## Không được phá vỡ

- Snapshot local trước parse/SQL/upload.
- Không xóa file source đã đổi generation.
- SQL fail: rollback và giữ snapshot.
- SQL success + CSV fail: retry CSV only.
- SQL/CSV success + server offline: retry upload only.
- Không ghi production.
- Không sửa SmartManagement.
- Không thêm SV fields vào ReportSeltec_DAP.
- Không đổi IDENTITY, JSON data hoặc semantics data_date/created_at.
