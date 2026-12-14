# 08 — Batch import, Browse và cập nhật ứng dụng

## Batch import: asyncData()

Method asyncData() nằm trong Form1.cs và được gọi từ method button2_Click. Tuy nhiên snapshot Form1.Designer.cs không khai báo button2 hoặc wiring tương ứng; do đó không khẳng định đây là thao tác UI đang hiện diện.

### Flow

1. Quét mọi *.bin trong Directory.GetCurrentDirectory().
2. Tạo file .dat cùng basename bằng ConvertBinToDat() (copy nguyên bytes).
3. Tạo folder complete.
4. Nếu file cùng tên chưa tồn tại trong complete, move .bin vào complete.
5. Đọc file .dat, validate header.
6. Đọc record 896 bytes, validate signature và CRC.
7. Parse record type 0/1, thêm vào HashSet.
8. GroupBy theo (_no, _date), lấy Last.
9. Serialize JSON và insert vào ReportSeltec_DAP.
10. File .dat bị xóa sau một số nhánh; .bin đã move vào complete.

## Khác biệt so với automatic

- Không đọc path_soltec.
- Đọc *.bin từ CurrentDirectory.
- Ghi ReportSeltec_DAP, không phải temp_report_seltec_dap.
- Dedupe in-memory theo record no + timestamp.
- Một số invalid records bị skip thay vì throw.
- File bin move vào complete trước khi parse hoàn tất.

## Rủi ro batch

- Parse fail sau khi move làm file gốc rời khỏi working directory; cần tìm trong complete.
- Nếu tên file đã tồn tại trong complete, source hiện continue và không xử lý file đó.
- HashSet chỉ có tác dụng trong một lần chạy.
- SQL lỗi giữa batch có thể tạo partial data.
- FileStream không luôn được đóng bằng using/finally.
- SQL string concatenation dễ lỗi với JSON có quote.

## Cleanup complete

Cuối button2_Click:
- Tính currentDateTime.AddDays(-29).
- Duyệt *.bin trong complete.
- Chỉ xóa file có LastWriteTime.Date đúng bằng ngày tính ra.

Không phải xóa tất cả file cũ hơn 29 ngày. Xác minh nghiệp vụ trước khi sửa retention.

## Browse file

button1_Click:
1. Mở dialog tại CurrentDirectory\complete, filter *.bin.
2. Gán path file được chọn vào txtFilePath.
3. Lấy LastWriteTime.
4. Tạo destination server_path\dd_MM_yyyy.dat.
5. Copy bytes qua temp .dat, copy đè destination.
6. Xóa temp, hiện MessageBox.

Browse không gọi loadDat() và không insert SQL. Không có fallback local như ProcessSoltecFile.

## button2_Click_1

Handler này di chuyển form/minimize, kiểm tra file_path, toggle CheckReadfile và có thể gọi ProcessSoltecFile(). Designer snapshot không thấy control/event wiring tương ứng; phải xác minh khi làm task UI.

## Cập nhật ứng dụng

Form1_Load gọi checkUpdate().

Luồng:
1. Đọc dòng đầu CurrentDirectory\PathUpdate.txt.
2. Tách path bằng backslash.
3. Ping phần tử thứ ba.
4. Nếu ping thành công, so sánh LastWriteTime source và executable local.
5. Liệt kê *.exe trong current directory, bỏ qua AutoUpdate.exe, lấy file exe đầu tiên.
6. Nếu source mới hơn, hỏi user.
7. Nếu đồng ý, chạy AutoUpdate.exe, gọi Application.Exit(), sau đó tìm process asyncDataSoltec và Kill.

Phụ thuộc ngoài repository:
- PathUpdate.txt
- Network share và executable nguồn
- AutoUpdate.exe

Không có source AutoUpdate.exe hoặc mẫu PathUpdate.txt trong repo. Không thể xác minh end-to-end.

## Rủi ro updater

- Catch rộng và nuốt lỗi.
- LastWriteTime không xác minh checksum/integrity.
- Chọn file exe đầu tiên có thể không ổn định khi có nhiều executable.
- Kill theo process name có thể nhầm instance cùng tên.
- Không thấy rollback hoặc post-update verification.
