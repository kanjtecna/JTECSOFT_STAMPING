# 10 — Known issues và design constraints

## Các quyết định phải giữ

1. V1 là baseline.
2. WinForms .NET Framework 4.8.
3. Timer1 100 ms; intake gọi ngay khi startup.
4. Rename-first là cơ chế tiếp nhận file: rename temp.bin ổn định trong cùng thư mục sang tên duy nhất trước khi parse.
5. Dapper, không nâng .NET 8.
6. Test writes vào jtecweb2; connection string bị từ chối nếu Initial Catalog khác jtecweb2.
7. SmartManagement chỉ SELECT.
8. Metadata phương án B: latest TimeInput <= từng record._date; ID lớn hơn thắng khi TimeInput trùng.
9. Bổ sung SVMetadataID và sáu cột metadata vào temp_report_seltec_dap.
10. Machine dùng cột machine hiện hữu; không SVMachine.
11. Không metadata: cả bảy SV fields NULL; query lỗi thì giữ file retry.
12. Chỉ CSV UTF-8, một CSV cho mỗi file đã rename; không Excel.
13. Không CLRMD.
14. Không sửa SmartManagement hoặc tạo index trên đó.

## Những vấn đề V1 đã xử lý trong nhánh nâng cấp

- Credentials hard-coded trong DataAccess được loại bỏ; dùng JTEC_MAIN_DATABASE hoặc MainDatabase.
- Program exception logging chuyển sang local Logs.
- Luồng cũ asyncData/loadDat bị khóa vì ghi STOCKMANAGEMENT.
- Timer1 được đặt Interval=100 ms tường minh.
- ProcessSoltecFile thay bằng Poll Rename-first.
- SoltecBinaryParser mới có ReadExactly và validate binary.
- Dapper parameterized SQL, transaction toàn file và idempotency.
- CSV per snapshot, archive .upload + SHA-256 finalize.
- InComplete recovery sau restart.

## Độ chính xác của tham chiếu V2

Source V2 được xem xét có:
- FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite).
- Parse trực tiếp file đang có.
- ProcessFolderAsync parse trước rồi mới MoveAndRenameFile sau khi SaveToDbAsync.

Source đó không có CopyStableFile, FilesAreEqual hoặc ReadExactly. Không mô tả các helper này là chức năng V2 đã có; code nhánh nâng cấp tự bổ sung ReadExactly, hash verify và rename-first.

## Rename-first — giả định sản xuất

Owner yêu cầu triển khai với giả định Pro-Lite đóng file sau khi ghi và tạo lại temp.bin sau khi generation cũ được rename.

- Chỉ rename sau ít nhất hai poll 100 ms có cùng Length và LastWriteTimeUtc.
- Mở guard với FileShare.Delete; nếu writer còn mở và không cho rename, giữ nguồn và retry.
- File.Move trong cùng thư mục/volume sang tên timestamp + Machine + token.
- Không xóa file mang tên temp.bin.
- Parse và xử lý file đã rename trong worker tuần tự nền.
- Nếu Soltec tiếp tục ghi generation đã rename hoặc không tạo temp.bin mới: dừng production rollout, đổi sang snapshot-copy hoặc giao thức xuất file khác do Soltec hỗ trợ.

Rename-first là assumption được owner chấp thuận để implement, chưa phải hành vi Pro-Lite đã được nghiệm thu. Timer 100 ms không bảo đảm bắt mọi generation nếu Soltec ghi đè nhiều lần nhanh hơn chu kỳ tiếp nhận.

## Metadata invariants

- Source: ID, TimeInput, MemberInput, NameMemberInput, NumberLot, CodeProduct, NumberCable, Machine.
- Target: SVMetadataID, SVTimeInput, SVMemberInput, SVNameMemberInput, SVNumberLot, SVCodeProduct, SVNumberCable.
- Source ID được convert sang bigint để lưu; xác minh type numeric trước migration.
- Machine dùng cột machine.
- Match status có TimeInput <= record._date; không lấy status tương lai.
- TimeInput NULL không tham gia.
- No match: giữ Soltec record và bảy SV fields NULL.
- Metadata query failure: giữ binary trong InComplete để retry.

## Không được phá vỡ

- Không parse trực tiếp temp.bin.
- Không xóa temp.bin mới hoặc generation đã rename trước archive verify.
- SQL fail: rollback toàn file và giữ binary để retry.
- SQL success + CSV fail: retry SQL idempotently và tái tạo CSV.
- SQL/CSV success + server offline: giữ local InComplete; retry archive.
- Không ghi STOCKMANAGEMENT production hoặc DatabaseRepairPart.
- Không sửa SmartManagement.
- Không thêm SV fields vào ReportSeltec_DAP.
- Không đổi IDENTITY, JSON data hoặc semantics data_date/created_at.
- Không merge main/deploy trước build + nghiệm thu trên máy Soltec.
