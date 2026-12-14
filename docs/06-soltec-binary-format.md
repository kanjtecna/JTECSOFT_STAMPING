# 06 — Định dạng file nhị phân Soltec

## Binary contract giữ nguyên

Parser nâng cấp dựa trên V1, kế thừa ReadExactly và validation từ V2. Không thay format/offset/mapping khi chưa có fixture và xác minh Soltec.

| Thành phần | Giá trị |
|---|---|
| Header signature | CFMLHEAD |
| Header size | 64 |
| Version bytes | 0, 3 |
| Record size | 896 bytes |
| Record signature | CFMLRCRD |
| CRC | 892 bytes đầu, UInt32 ở offset 892 |
| Record type | 0 hoặc 1 |
| Record time | bytes 10–15; year = 2000 + byte[10] |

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

## Parser improvement

- ReadExactly-style loop cho header và từng record.
- Validate file size trước seek.
- Validate offset >= header size và <= file length.
- Validate đủ 896 bytes cho mỗi record.
- Validate magic, version, record size, type và CRC.
- Parse toàn file trước SQL transaction.
- Phân biệt EOF đúng boundary với record bị truncate.
- Dùng parser chung cho automatic và batch.
- Tương thích .NET Framework 4.8.

## Metadata

SV metadata không thuộc binary format. Parser trả Record_st; metadata được ghép sau bằng Record_st._date và query SmartManagement. Không sửa binary layout hay thay đổi payload gốc.

## Kiểm thử

Fixture hợp lệ cần đối chiếu record count, no/date, CRC, warning/good/bad/peak/meas/T1/T2/T3/TD/shift và type-specific fields. Test truncated file, invalid magic, wrong version/size, invalid offset, CRC mismatch, unsupported type và invalid DateTime.
