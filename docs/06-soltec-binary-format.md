# 06 — Định dạng file nhị phân Soltec

## Binary contract giữ nguyên

Parser nâng cấp giữ nguyên mapping Record_st của V1 và bổ sung ReadExactly/validation mới. Source V2 được kiểm tra không có ReadExactly; không mô tả helper này là chức năng kế thừa đã tồn tại trong source V2.

| Thành phần | Giá trị |
|---|---|
| Header signature | CFMLHEAD |
| Header size | 64 |
| Version bytes | 0, 3 |
| Record size | 896 bytes |
| Record signature | CFMLRCRD |
| CRC | 892 byte đầu, UInt32 tại offset 892 |
| Record type | 0 hoặc 1 |
| Record time | byte 10–15; year = 2000 + byte[10] |

## Header mapping

| Offset | Kiểu | Ý nghĩa |
|---:|---|---|
| 0 | 8 bytes | CFMLHEAD |
| 8 | UInt16 | 64 |
| 10–11 | 2 bytes | version 0,3 |
| 12 | UInt16 | 896 |
| 14 | UInt16 | offset bắt đầu record |
| 16 | 16 bytes | firmware version ASCII |
| 32 | 24 bytes | software version UTF-8 |

## Record mapping

Giữ Record_st của V1:
- no: offset 8, UInt16.
- date/time: offset 10–15.
- type: 16.
- result: 817; selected tolerance: 818.
- tolerance: 819, 821, 823, 825, 827, 829, 831.
- cnt/max/warning: 833/834/835.
- good/bad: 836/840.
- peak/meas: 844/846.
- T1/T2/T3: 848/850/852.
- TD: 854; shift: 856.
- L1..L4: 858..861.
- measurement/trigger/alignment flags: 862..879.
- type 0: unit 880, calibration 881.
- type 1: masterPeak 880, cpk 882, unit 884, calibration 885.

Các field _standard, _wave, _standardMax, _waveMax hiện được khai báo nhưng parser chưa gán; không coi là dữ liệu đã đọc.

## Rename-first intake contract

Parser chỉ đọc file đã được ứng dụng rename khỏi tên cố định temp.bin. Ứng dụng đợi Length và LastWriteTimeUtc ổn định qua ít nhất hai poll 100 ms, mở file guard với FileShare.Delete (không share Read/Write), rồi File.Move trong cùng thư mục/volume sang tên duy nhất. Đây là cách giải phóng temp.bin cho Soltec tạo generation mới.

Giả định cần nghiệm thu: Soltec đã đóng file và tạo lại temp.bin sau rename; nếu Soltec giữ writer handle, tiếp tục ghi file đã rename hoặc không tạo file mới, phải dừng production rollout.

## Parser implementation

- ReadExactly-style loop cho header và từng record.
- Validate file size trước seek.
- Validate offset >= header size và <= file length.
- Validate payload là bội số 896 byte; reject record cuối bị truncate.
- Validate CFMLHEAD, version, record size, CFMLRCRD, type 0/1 và CRC32.
- Parse toàn file trước khi bắt đầu SQL transaction.
- Invalid binary chuyển Error, không chèn một phần records.
- Parser giữ mapping V1; metadata được ghép sau parser, không sửa payload JSON Soltec.

## Metadata

Metadata không nằm trong binary. Sau khi parse, Dapper query SmartManagement theo Machine và min/max record time; match latest TimeInput <= Record_st._date. ID nguồn lưu vào SVMetadataID; sáu field còn lại lưu SVTimeInput, SVMemberInput, SVNameMemberInput, SVNumberLot, SVCodeProduct, SVNumberCable.

## Kiểm thử

Cần golden fixture hợp lệ để đối chiếu record count, no/date, CRC, warning/good/bad/peak/meas/T1/T2/T3/TD/shift và type-specific fields. Test truncated file, invalid magic, wrong version/size, invalid offset, CRC mismatch, unsupported type và invalid DateTime.
