# 06 — Định dạng file nhị phân Soltec

## Phạm vi

Thông tin được rút từ Form1.loadDat() và Form1.asyncData(). Repository không có tài liệu binary chính thức của Soltec; đây là format mà parser hiện tại chấp nhận, không phải toàn bộ vendor specification.

## Header layout

| Offset | Kích thước | Diễn giải |
|---:|---|---|
| 0 | 8 bytes | Signature CFMLHEAD |
| 8 | UInt16 | Header size phải bằng 64 |
| 10–11 | 2 bytes | Version phải là 0, 3 |
| 12 | UInt16 | Record size phải bằng 896 |
| 14 | UInt16 | Offset bắt đầu record data |
| 16 | 16 bytes | Firmware version, ASCII |
| 32 | 24 bytes | Software version, UTF-8 |

Sau khi decode metadata, parser seek tới offset lưu tại byte 14.

## Record layout

Mỗi record có 896 bytes.

| Offset | Field | Kiểu |
|---:|---|---|
| 0 | Signature CFMLRCRD | 8 bytes |
| 8 | _no | UInt16 |
| 10–15 | _date | year=2000+byte[10], month, day, hour, minute, second |
| 16 | _type | byte, chỉ 0 hoặc 1 |
| 817 | _result | byte |
| 818 | _selTolerance | byte |
| 819,821,823,825,827,829,831 | _tolerance[0..6] | 7 × Int16 |
| 833 | _cnt | byte |
| 834 | _max | byte |
| 835 | _warning | byte |
| 836 | _good | UInt32 |
| 840 | _bad | UInt32 |
| 844 | _peak | UInt16 |
| 846 | _meas | UInt16 |
| 848,850,852 | _T1, _T2, _T3 | Int16 |
| 854 | _TD | UInt16 |
| 856 | _shift | Int16 |
| 858–861 | _L1.._L4 | 4 bytes |
| 862 | _MeasTimeMode | byte |
| 863 | _Trigger | byte |
| 864 | _TriggerLevel | Int16 |
| 866 | _TriggerDelay | Int16 |
| 868 | _AutoMeas | Int16 |
| 870 | _Alignment | byte |
| 871–874 | _RightAt, _LeftAt, _Adaptive, _Reset | 4 bytes |
| 875–878 | _T1Start, _T2Start, _T3Start, _T3End | 4 bytes |
| 879 | _TeachSample | byte |
| 880,881 (type 0) | _unit, _calibration | byte, UInt16 |
| 880,882,884,885 (type 1) | _masterPeak, _cpk, _unit, _calibration | UInt16, Int16, byte, UInt16 |
| 892 | CRC stored | UInt32 |

Các offset còn trống có thể là payload không được ánh xạ trong DTO hiện tại; không tự đặt ý nghĩa khi chưa có spec.

## Record_st

Record_st khai báo các trường nhận diện/time, kết quả/tolerance, good/bad, peak/meas, T1/T2/T3/TD, shift, L1..L4, trigger/alignment và field type-specific.

Các field được khai báo nhưng parser không gán hiện tại:
- _standard
- _wave
- _standardMax
- _waveMax

Không coi các trường này là dữ liệu đang được giải mã; có thể null/default.

## CRC32B

Source tạo lookup table 256 entries, polynomial 3988292384u (0xEDB88320), initial CRC UInt32.MaxValue, xử lý từng byte và return bitwise complement. Parser tính trên 892 bytes đầu record rồi so sánh với UInt32 tại offset 892.

Không thay polynomial, seed, final xor, byte order hoặc phạm vi byte khi chưa có file hợp lệ để đối chiếu.

## Validation

loadDat():
1. Đọc header, kiểm tra minimum header length.
2. Check CFMLHEAD.
3. Check header size 64.
4. Check version bytes 0,3.
5. Check record size 896.
6. Seek record offset.
7. Đọc 896-byte record.
8. Check CFMLRCRD và CRC.
9. Decode record number, timestamp, type và fields.
10. Throw nếu type không phải 0/1.

asyncData() thực hiện parser tương tự nhưng một số record sai signature/CRC bị skip bằng continue thay vì throw. Hai parser không cùng error policy.

## Rủi ro kỹ thuật

- FileStream.Read không bảo đảm đọc đủ count trong một lần call; source hiện đọc một lần cho header/record.
- Chưa validate đầy đủ offset + record length với file length.
- DateTime có thể throw nếu bytes không hợp lệ.
- ReadAllBytes có thể tốn memory với file lớn.
- Parser chưa có unit tests/fixtures.
- Error policy giữa automatic và batch khác nhau.

## Quy tắc thay đổi parser

1. Lấy file .bin hợp lệ đã xác nhận.
2. Ghi nhận record count, CRC, record no, timestamp và field values đối chiếu.
3. Viết golden-file tests trước refactor.
4. Dùng ReadExactly-style loop tương thích .NET Framework 4.8.
5. Validate file length, offset và record boundary.
6. Giữ signed/unsigned mapping cho tới khi có bằng chứng.
7. So sánh output trước/sau trên cùng fixture.
8. Test truncated file, invalid header, wrong version, CRC mismatch, unsupported type, invalid date.

Liên quan: 05-automatic-file-ingestion.md và 07-database-and-data-access.md.
