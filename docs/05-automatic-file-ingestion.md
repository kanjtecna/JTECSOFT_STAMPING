# 05 — Pipeline tự động xử lý file Soltec

## Mục tiêu và trigger

Pipeline theo dõi file path_soltec (mặc định C:\Soltec\Pro-Lite\temp.bin), copy file thành .dat, gọi loadDat() để parse và ghi SQL staging.

ProcessSoltecFile() được gọi:
- Một lần trong Form1 constructor.
- Mỗi lần timer1_Tick chạy.

timer1 Enabled trong Designer, không set Interval riêng; WinForms Timer default 100 ms theo source snapshot.

## Điều kiện đầu vào

1. File.Exists(file_path) phải true.
2. Lấy FileInfo.LastWriteTime.
3. Nếu LastWriteTime >= DateTime.Now thì return.
4. Thử tạo server_path; nếu exception khi tạo folder, chuyển sang fallback local.

Timestamp cũ hơn hiện tại có thể là cách né file đang ghi, nhưng không chứng minh Soltec đã hoàn tất file. Code không có lock, atomic handoff hoặc kiểm tra file size ổn định.

## Các bước chi tiết

1. destinationFolder = server_path.
2. Thử tạo directory.
3. Nếu thất bại, dùng CurrentDirectory\AsyncData.
4. Tạo folder con AsyncData bên trong destinationFolder.
5. Tạo daily path dd_MM_yyyy.dat dựa vào LastWriteTime.
6. Tạo temp path HH_mm_ss_dd_MM_yyyy_temp.dat trong working directory.
7. Tạo archive path AsyncData\HH_mm_ss_dd_MM_yyyy {Machine}.dat.
8. ConvertBinToDat(file_path, tempPath): copy nguyên bytes.
9. File.Copy(tempPath, dailyPath, true): ghi đè daily file cùng ngày.
10. ConvertBinToDat(dailyPath, archivePath): tạo bản copy timestamp/machine.
11. loadDat(dailyPath): parse và insert record.
12. Nếu không throw, xóa input và temp.
13. Ghi thông tin path vào app_log.txt.

## Sơ đồ

temp.bin exists?
→ No: return.
→ Yes: LastWriteTime < Now?
→ No: return.
→ Yes: tạo server folder hoặc local fallback.
→ Copy temp.bin sang temp.dat.
→ Copy temp.dat sang dd_MM_yyyy.dat (overwrite).
→ Copy daily file sang AsyncData/timestamp + machine file.
→ loadDat(daily file).
→ validate header, parse record 896 bytes, verify CRC, insert temp_report_seltec_dap.
→ Delete temp.bin và temp.dat.
→ Write app_log.

## ConvertBinToDat thực sự làm gì?

Method dùng File.ReadAllBytes(source) và File.WriteAllBytes(destination). Không decode binary, không đổi encoding, không remove header và không tạo CSV. Đuôi .dat chỉ là tên file đích, content vẫn là bytes nguồn.

## Daily output và archive

Daily file tên theo ngày, không có machine/time và được overwrite. Nhiều input trong cùng ngày có thể khiến daily .dat chỉ còn file được xử lý gần nhất.

Archive copy theo timestamp/machine được tạo trong folder con AsyncData. Tuy nhiên loadDat() được gọi với daily path, không phải archive path.

Fallback local có thể dẫn tới CurrentDirectory\AsyncData\AsyncData do code tạo folder con sau khi đã chuyển destinationFolder thành AsyncData.

## Lỗi và retry

Khối copy/parse/delete nằm trong try/catch. Catch chỉ Debug.WriteLine exception message; không ghi vào app_log.

Input/temp được xóa sau khi loadDat hoàn tất. Nếu loadDat insert được một số record rồi lỗi:
- input thường vẫn còn;
- một phần record đã có thể được commit;
- retry có thể insert duplicate vì không có transaction toàn file/idempotency key.

## Điểm cần xem trước khi sửa

- Timer1 chạy UI thread, interval mặc định ngắn.
- Chưa có cơ chế đảm bảo Soltec đã đóng file.
- Daily .dat overwrite.
- Không có transaction toàn file.
- Exception chỉ Debug.WriteLine.
- Fallback local chưa thấy cơ chế sync back.
- Cần phối hợp file acknowledgement, SQL commit và retry.

Liên quan: 06-soltec-binary-format.md, 07-database-and-data-access.md, 10-known-issues-and-design-constraints.md.
