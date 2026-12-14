# JTECSOFT_STAMPING — Bộ tài liệu bàn giao cho AI Agent

> Mục tiêu: giúp AI Agent nắm kiến trúc, luồng xử lý, hợp đồng dữ liệu và các điểm cần thận trọng trước khi sửa mã. Tài liệu này được lập từ mã nguồn nhánh `main` tại commit `955cbb86e94de8b320980c82a3a5a8072ecb05ff` (14-12-2026). Khi mã nguồn thay đổi, cần đối chiếu lại các file được dẫn trong tài liệu.

## 1. Tổng quan dự án

- Repository: https://github.com/kanjtecna/JTECSOFT_STAMPING
- Solution: `AsyncDataSoltec.sln`
- Project: `asyncDataSoltec/asyncDataSoltec.csproj`
- Ứng dụng: Windows Forms chạy nền trên máy Windows có phần mềm Soltec Pro-Lite.
- Runtime: .NET Framework 4.8, C# kiểu project MSBuild cũ (không phải SDK-style).
- Kiểu output: Windows executable (`WinExe`).
- Thư viện ngoài được khai báo: Newtonsoft.Json 13.0.3.
- CSDL đích: SQL Server, database `STOCKMANAGEMENT`.
- Thiết bị/nguồn dữ liệu: file nhị phân Soltec (đường dẫn cấu hình mặc định `C:\\Soltec\\Pro-Lite\\temp.bin`).

### Mục đích nghiệp vụ

Ứng dụng lấy dữ liệu đo/kiểm tra do Soltec ghi ra file `.bin`, giải mã định dạng file thành các record có cấu trúc, sau đó ghi các record vào SQL Server để các hệ thống báo cáo/giám sát sử dụng.

Tên máy Windows (`Environment.MachineName`) được ghi cùng dữ liệu để nhận diện máy Soltec gửi dữ liệu.

### Phạm vi mã nguồn hiện tại

Ở commit được khảo sát, repository có một solution và một project WinForms. Không thấy README, thư mục docs, test project, migration/schema SQL, hoặc project dịch vụ riêng. Vì vậy:
- Không có bằng chứng trong repository về định nghĩa schema đầy đủ của hai bảng SQL.
- Không có mã nguồn Soltec/firmware; cấu trúc file được diễn giải trực tiếp từ parser.
- Không có test tự động xác nhận parser hoặc database integration.
- Các hệ thống downstream đọc bảng SQL không thuộc repository này.

## 2. Bản đồ cấu trúc source

```text
JTECSOFT_STAMPING/
├── AsyncDataSoltec.sln
└── asyncDataSoltec/
    ├── asyncDataSoltec.csproj
    ├── Program.cs
    ├── Form1.cs
    ├── Form1.Designer.cs
    ├── Form1.resx
    ├── DataAccess.cs
    ├── App.config
    ├── config.ini
    ├── Properties/
    │   ├── AssemblyInfo.cs
    │   ├── Resources.resx
    │   ├── Resources.Designer.cs
    │   ├── Settings.settings
    │   └── Settings.Designer.cs
    ├── asyncDataSoltec_TemporaryKey.pfx
    └── launch_rocket_space_astronomy_startup_boost_icon_258727.ico
```

### Trách nhiệm từng file

| File | Trách nhiệm |
|---|---|
| `Program.cs` | Entry point, bật WinForms visual styles, chặn chạy nhiều instance bằng Mutex, bắt ngoại lệ UI thread và ghi log SQL. |
| `Form1.cs` | Bộ điều phối nghiệp vụ chính: đọc cấu hình, chạy nền bằng WinForms Timer, theo dõi file Soltec, parse nhị phân, lưu SQL, thao tác thủ công, kiểm tra cập nhật. |
| `Form1.Designer.cs` | Khai báo control, Timer, NotifyIcon và event wiring của form. |
| `Form1.resx` | Tài nguyên giao diện (icon/image). |
| `DataAccess.cs` | Lớp truy cập SQL Server dùng ADO.NET/SqlClient. |
| `config.ini` | Đường dẫn file Soltec, thư mục Soltec và thư mục server nhận dữ liệu. |
| `App.config` | Runtime .NET Framework 4.8 và appSettings đường dẫn cũ; hiện Form1 đọc `config.ini`, không đọc các key path trong App.config. |
| `asyncDataSoltec.csproj` | Target framework, references, package, compile items, publish/signing settings. |
| `Properties/*` | Assembly metadata, resources và settings do Visual Studio sinh. |

## 3. Kiến trúc và quan hệ thành phần

Kiến trúc hiện tại là WinForms đơn project, không phân lớp theo Clean Architecture/MVC. Phần lớn nghiệp vụ nằm trong `Form1.cs`.

```text
Soltec Pro-Lite
     |
     | ghi file nhị phân
     v
C:\\Soltec\\Pro-Lite\\temp.bin
     |
     v
Form1
  |-- constructor: đọc config.ini, gọi ProcessSoltecFile()
  |-- timer1 Tick: gọi ProcessSoltecFile() định kỳ
  |-- button2: gọi asyncData() để xử lý các .bin trong working directory
  |-- button Browse: copy file .bin đã chọn sang thư mục server dưới dạng .dat
  |
  +--> ConvertBinToDat() : copy nguyên bytes, không convert format
  +--> loadDat()         : parse header/record, ghi từng record vào temp table
  +--> Record_st         : DTO mô tả trường dữ liệu của một record
  +--> CRC32B            : kiểm tra CRC của record
  +--> WriteLog()        : ghi app_log.txt
  |
  v
DataAccess
  |
  v
SQL Server / STOCKMANAGEMENT
  |-- dbo.temp_report_seltec_dap
  |-- dbo.ReportSeltec_DAP
  |-- dbo.Log_Exception_Winform
  |
  v
Báo cáo/ứng dụng downstream (không nằm trong repository)
```

### Các quan hệ cần hiểu

1. `Form1` phụ thuộc trực tiếp vào `DataAccess`; không có interface/repository abstraction.
2. `Form1` gọi `ConvertBinToDat` để lưu/copy nguyên byte. Tên hàm có chữ Convert nhưng không thực hiện giải mã hay chuyển đổi cấu trúc.
3. `loadDat` nhận đường dẫn file và tự parse header + record, sau đó insert từng record vào `temp_report_seltec_dap`.
4. `asyncData` là parser riêng nằm trong Form1: tự đọc header/record và gom record vào HashSet rồi insert vào `ReportSeltec_DAP`. Đây không phải cùng một đường ghi với `loadDat`.
5. `Record_st` được serialize JSON vào cột `data`; một số trường quan trọng đồng thời được lưu riêng thành cột để truy vấn báo cáo.
6. `Program.Application_ThreadException` sử dụng `DataAccess.RunQuery` để ghi lỗi UI vào `Log_Exception_Winform`.

## 4. Cấu hình runtime

### config.ini

File được đọc tại:
`Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.ini")`

Cấu hình đang commit:

```ini
path_soltec=C:\Soltec\Pro-Lite\temp.bin
path_browse=C:\Soltec\Pro-Lite
server_path=C:\Soltec\AsyncData
```

| Key | Được dùng làm gì | Nhận xét |
|---|---|---|
| `path_soltec` | File đầu vào được theo dõi bởi `ProcessSoltecFile`. | Đường dẫn file cụ thể, không phải folder. |
| `path_browse` | Đọc và log vào biến `file_browse`. | Trong mã hiện tại chưa thấy được sử dụng tiếp. |
| `server_path` | Folder nhận file `.dat` và thư mục con `AsyncData`. | Nếu không tạo/ghi được folder này thì `ProcessSoltecFile` thử fallback local. |

Parser `ConfigReader`:
- Bỏ qua dòng trống và dòng bắt đầu bằng `#`.
- Tách dòng theo dấu `=`; chỉ nhận dòng có đúng hai phần.
- Trim key/value.
- Thiếu file hoặc key thì trả chuỗi rỗng.
- Giá trị có dấu `=` sẽ bị bỏ qua vì `Split('=')` tạo hơn hai phần.

### App.config

Khai báo .NET Framework 4.8 và các appSettings `path_soltec`, `path_browse`. Tuy nhiên constructor hiện đọc `config.ini`, do đó không được coi App.config là nguồn cấu hình đang hoạt động cho các đường dẫn trên.

### Đường dẫn đầu ra của ProcessSoltecFile

Với LastWriteTime của input là `T`:
- File tổng hợp theo ngày: `{server_path}\dd_MM_yyyy.dat`
- Bản copy thứ hai: `{server_path}\AsyncData\HH_mm_ss_dd_MM_yyyy {Machine}.dat`
- File tạm trong working directory: `{HH_mm_ss_dd_MM_yyyy}_temp.dat`

Nếu không tạo được `server_path`, code chuyển `destinationFolder` sang:
`{CurrentDirectory}\AsyncData`
Sau đó vẫn tạo thư mục con `AsyncData` bên trong folder fallback.

**Lưu ý:** `File.Copy(destFilePath, destinationPath, true)` ghi đè file tổng hợp cùng ngày. Do đó nhiều file đầu vào trong cùng ngày có thể khiến bản `.dat` tổng hợp chỉ còn nội dung của file xử lý gần nhất. Bản copy theo timestamp/machine được tạo ở thư mục con nhưng không được dùng làm input cho `loadDat`.

## 5. Khởi động và vòng đời ứng dụng

### Program.Main

1. Đăng ký `Application.ThreadException`.
2. Tạo/giữ Mutex có tên `GetDataDap`; nếu instance khác đã giữ mutex thì hiện thông báo “Chương trình đang chạy!” và thoát.
3. Bật visual styles và cấu hình text rendering.
4. Chạy `Application.Run(new Form1())`.
5. Khi message loop kết thúc, release Mutex.

Mutex name là tên cố định, không chứa user/session/machine. Không thay đổi tên nếu chưa đánh giá tác động tới khả năng chặn instance thứ hai.

### Form1 constructor

1. Gọi `InitializeComponent()`.
2. Đọc ba key từ `config.ini`.
3. Ghi ba giá trị path vào `app_log.txt`.
4. Di chuyển cửa sổ về góc dưới bên phải vùng làm việc.
5. Đặt FormBorderStyle FixedSingle và WindowState Minimized.
6. Gọi ngay `ProcessSoltecFile()` một lần khi khởi tạo.

### Ẩn cửa sổ và NotifyIcon

- `OnResize`: khi form bị minimize thì gọi `Hide()`.
- NotifyIcon được bật hiển thị trong Designer; double-click gọi handler để hiện form và đưa về Normal.
- Text trên form hướng dẫn người dùng minimize, không tắt chương trình.
- Đây là ứng dụng chạy nền bằng WinForms message loop, không phải Windows Service.

## 6. Luồng tự động: xử lý temp.bin

Đây là luồng chính trong phiên bản hiện tại.

### Trigger

- Ngay trong constructor của Form1.
- Mỗi lần `timer1_Tick` được gọi.
- Timer1 được bật trong Designer; không đặt Interval tường minh trong phần Designer đã khảo sát, vì vậy cần kiểm tra giá trị mặc định/thiết lập runtime nếu muốn xác định chính xác tần suất.

### Điều kiện vào

1. `File.Exists(file_path)` phải đúng.
2. Lấy `FileInfo.LastWriteTime`.
3. Nếu `LastWriteTime >= DateTime.Now` thì bỏ qua lượt xử lý.

Điều kiện timestamp có vẻ được dùng như một cách tránh đọc file đang được Soltec ghi, nhưng không có cơ chế lock/atomic handoff hoặc kiểm tra file size ổn định trong mã hiện tại. Agent không được khẳng định đây là bảo đảm file đã ghi xong.

### Các bước thực hiện

1. Chọn `destinationFolder = server_path`.
2. Thử tạo folder. Nếu thao tác ném exception, đặt `useLocal = true`.
3. Nếu fallback, dùng `CurrentDirectory\\AsyncData` và tạo folder nếu chưa có.
4. Tạo folder con `AsyncData` trong destination.
5. Tạo tên file tổng hợp theo ngày: `dd_MM_yyyy.dat`.
6. Tạo tên file tạm: `HH_mm_ss_dd_MM_yyyy_temp.dat` trong current directory.
7. Tạo bản copy trong thư mục con: `AsyncData\\HH_mm_ss_dd_MM_yyyy {Machine}.dat`.
8. Gọi `ConvertBinToDat(file_path, destFilePath)`: đọc toàn bộ bytes file nguồn và ghi nguyên bytes ra file đích.
9. Copy file tạm thành file tổng hợp theo ngày, cho phép overwrite.
10. Gọi `ConvertBinToDat(destinationPath, destinationPath1)` để tạo bản archive theo timestamp/machine.
11. Gọi `loadDat(destinationPath)` để parse file tổng hợp theo ngày và insert record vào bảng staging.
12. Xóa `file_path` và file tạm.
13. Ghi thông tin destination/source/temp vào `app_log.txt`.

### Khi xảy ra lỗi

Toàn bộ bước 8–13 nằm trong try/catch. Catch hiện chỉ ghi `Debug.WriteLine("ProcessSoltecFile error: ...")`, không ghi lỗi ra app_log và không ném lại.

Vì lệnh xóa input nằm sau `loadDat`, lỗi trước khi hoàn thành loadDat thường giữ lại file nguồn. Tuy nhiên nếu một số record đã insert trước khi parser gặp record lỗi, có thể đã có dữ liệu insert một phần trong SQL rồi file nguồn vẫn còn; lần retry có thể insert trùng. Không có transaction bao toàn file trong code hiện tại.

### Sơ đồ

```text
timer1 / startup
      |
      v
File temp.bin tồn tại?
  | no -> kết thúc
  v yes
LastWriteTime < now?
  | no -> kết thúc
  v yes
Tạo server folder được?
  | no -> local fallback
  v
Copy bytes temp.bin -> temp.dat
      |
      v
Copy temp.dat -> dd_MM_yyyy.dat (overwrite)
      |
      v
Copy ngày.dat -> AsyncData/timestamp + machine.dat
      |
      v
loadDat(dd_MM_yyyy.dat)
      |
      +--> validate file header
      +--> đọc từng record 896 bytes
      +--> validate record magic + CRC
      +--> parse Record_st
      +--> INSERT từng record vào temp_report_seltec_dap
      |
      v
Xóa temp.bin + temp.dat
      |
      v
Ghi app_log
```

## 7. Định dạng file nhị phân Soltec

Parser nằm trong `Form1.loadDat` và một parser gần tương tự trong `Form1.asyncData`.

### File header

Parser đọc vùng đầu file vào buffer rồi kiểm tra:

| Offset | Kích thước/đọc | Ý nghĩa quan sát từ code |
|---:|---|---|
| 0 | 8 byte | Magic string `CFMLHEAD` |
| 8 | UInt16 | Header size phải bằng 64 |
| 10–11 | 2 byte | Version bytes phải là `0, 3` |
| 12 | UInt16 | Record size phải bằng 896 |
| 14 | UInt16 | Offset vị trí bắt đầu vùng record |
| 16 | 16 byte | Firmware version, ASCII |
| 32 | 24 byte | Software version, UTF-8 |

Sau khi parse metadata, parser seek đến offset lấy từ bytes 14.

### Record

Mỗi record có độ dài 896 byte. Parser kiểm tra:
- 8 byte đầu bằng `CFMLRCRD`.
- UInt32 tại offset 892 là CRC được so sánh với CRC32 tính trên 892 byte đầu.
- Record number tại offset 8 (UInt16).
- Ngày giờ tại offset 10–15: năm = 2000 + byte[10], tiếp theo tháng, ngày, giờ, phút, giây.
- Type tại offset 16; chỉ chấp nhận 0 hoặc 1.

Các field được giải mã vào `Record_st`:

| Field | Offset | Kiểu đọc |
|---|---:|---|
| `_no` | 8 | UInt16 |
| `_date` | 10–15 | DateTime (năm 2000 + byte) |
| `_type` | 16 | byte |
| `_result` | 817 | byte |
| `_selTolerance` | 818 | byte |
| `_tolerance[0..6]` | 819,821,823,825,827,829,831 | Int16 |
| `_cnt` | 833 | byte |
| `_max` | 834 | byte |
| `_warning` | 835 | byte |
| `_good` | 836 | UInt32 |
| `_bad` | 840 | UInt32 |
| `_peak` | 844 | UInt16 |
| `_meas` | 846 | UInt16 |
| `_T1`, `_T2`, `_T3` | 848,850,852 | Int16 |
| `_TD` | 854 | UInt16 |
| `_shift` | 856 | Int16 |
| `_L1.._L4` | 858..861 | byte |
| `_MeasTimeMode` | 862 | byte |
| `_Trigger` | 863 | byte |
| `_TriggerLevel` | 864 | Int16 |
| `_TriggerDelay` | 866 | Int16 |
| `_AutoMeas` | 868 | Int16 |
| `_Alignment` | 870 | byte |
| `_RightAt` | 871 | byte |
| `_LeftAt` | 872 | byte |
| `_Adaptive` | 873 | byte |
| `_Reset` | 874 | byte |
| `_T1Start`, `_T2Start`, `_T3Start`, `_T3End` | 875..878 | byte |
| `_TeachSample` | 879 | byte |
| Type 0: `_unit`, `_calibration` | 880,881 | byte, UInt16 |
| Type 1: `_masterPeak`, `_cpk`, `_unit`, `_calibration` | 880,882,884,885 | UInt16, Int16, byte, UInt16 |

Các field `_standard`, `_wave`, `_standardMax`, `_waveMax` xuất hiện trong class `Record_st` nhưng parser hiện tại không gán giá trị cho chúng. Không được suy luận rằng chúng đang được populate.

### CRC32B

Class `CRC32B`:
- Tạo bảng 256 phần tử với polynomial constant `3988292384u` (0xEDB88320).
- Khởi tạo CRC = UInt32.MaxValue.
- Chạy từng byte qua lookup table.
- Trả về bitwise complement.
- Trong parser record, CRC tính trên 892 byte và đối chiếu UInt32 lưu ở offset 892.

Không thay đổi thuật toán, byte order hoặc phạm vi CRC nếu chưa có file mẫu và xác minh với định dạng Soltec.

### Rủi ro parser cần lưu ý

- `FileStream.Read` không bảo đảm luôn đọc đủ số byte yêu cầu trong một lần gọi. Code đang dùng một lần Read cho header và mỗi record. Nên dùng ReadExactly-compatible loop khi cải tiến.
- DateTime có thể ném exception nếu bytes ngày/tháng/giờ không hợp lệ.
- `loadDat` throw khi header/record không hợp lệ; ProcessSoltecFile catch và giữ input nhưng không ghi lỗi vào app_log.
- Parser `asyncData` khác hành vi lỗi: nhiều trường hợp invalid record chỉ continue.
- Không có transaction toàn file, không có khóa idempotency tại code.
- Không thấy giới hạn số record hoặc kiểm soát file size trước `ReadAllBytes` trong ConvertBinToDat.

## 8. Hai đường ghi dữ liệu SQL — phân biệt bắt buộc

### 8.1. Đường ghi staging: loadDat()

Được gọi từ `ProcessSoltecFile` cho file ngày `dd_MM_yyyy.dat`, và có thể được gọi ở các đoạn code cũ khác.

Với mỗi record hợp lệ:
- Serialize nguyên object `Record_st` bằng Newtonsoft.Json với Formatting.Indented.
- Insert một dòng vào `[STOCKMANAGEMENT].[dbo].[temp_report_seltec_dap]`.
- Ghi machine, warning, good, bad, peak, meas, T1/T2/T3/TD, shift, data_date, no, created_at.

Trong câu INSERT hiện tại:
- `[data]` nhận JSON.
- `[machine]` nhận tên máy Windows.
- Các field số được chuyển ToString.
- `data_date` nhận `DateTime.Now` (thời gian ghi nhận).
- `no` nhận record number.
- `created_at` nhận ngày giờ đo từ record.

**Cần xác minh schema thực tế:** tên cột `data_date` và `created_at` có thể gây hiểu nhầm vì code truyền lần lượt thời điểm xử lý và thời điểm đo. Không tự đổi thứ tự trước khi kiểm tra báo cáo/downstream và schema.

### 8.2. Đường ghi final/report: asyncData()

Được gọi từ handler `button2_Click`.

1. Lấy mọi file `*.bin` trong `Directory.GetCurrentDirectory()` (không phải `path_soltec`).
2. Với từng file, tạo file `.dat` cùng base name bằng copy bytes.
3. Tạo folder `complete`; nếu file cùng tên chưa tồn tại thì move file `.bin` vào `complete`.
4. Đọc file dat; validate header magic, header size, version, record size.
5. Seek tới record offset.
6. Đọc từng record 896 bytes, validate magic và CRC; các record không hợp lệ bị continue.
7. Parse record loại 0/1, thêm vào HashSet.
8. Sau khi duyệt, GroupBy theo `(_no, _date)`, lấy Last cho mỗi nhóm.
9. Serialize record và insert vào `[STOCKMANAGEMENT].[dbo].[ReportSeltec_DAP]`.
10. Dùng thời điểm hiện tại làm `now`; code đưa giá trị này vào cột `data_date`, còn `item._date` vào `created_at`.

Khác biệt với `loadDat`:
- Bảng đích là `ReportSeltec_DAP`, không phải `temp_report_seltec_dap`.
- Dedupe trong memory theo số record + thời điểm đo.
- Sau khi thao tác có xóa file dat và bin trong một số nhánh.
- `asyncData` không phải tác vụ tự chạy bởi timer trong code hiện tại; button handler gọi nó.

### 8.3. Rủi ro quan trọng trong asyncData

- File `.bin` được move vào `complete` trước khi parse thành công. Lỗi parse có thể khiến file gốc không còn ở working directory và file trong complete trở thành bản cần phục hồi.
- Nếu file cùng tên đã tồn tại trong complete, code continue; file nguồn chưa được move và không được xử lý trong nhánh đó.
- `FileStream` đóng trong luồng thành công nhưng không được đặt trong using/finally; continue/exception có thể giữ handle đến khi GC.
- Các câu SQL được dựng bằng string.Format; JSON có dấu nháy đơn hoặc dữ liệu string đặc biệt có thể làm hỏng SQL hoặc tạo SQL injection.
- HashSet/GroupBy dedupe chỉ tồn tại trong một lần chạy; không ngăn duplicate khi bấm lại hoặc khi SQL đã ghi một phần.
- `Record_st.Equals` so sánh `_no` và `_date`, còn GetHashCode chỉ dùng `_no`; hợp lệ về quy tắc hash (equal objects cùng hash) nhưng có thể gây nhiều collision.
- Vòng lặp insert không dùng transaction/bulk insert.

### 8.4. Bảng SQL có thể xuất hiện trong hệ thống

| Bảng | Nơi ghi | Chức năng suy ra từ cách dùng |
|---|---|---|
| `STOCKMANAGEMENT.dbo.temp_report_seltec_dap` | `loadDat()` | Bảng staging/tạm cho record lấy tự động. |
| `STOCKMANAGEMENT.dbo.ReportSeltec_DAP` | `asyncData()` | Bảng báo cáo/final cho luồng import hàng loạt. |
| `STOCKMANAGEMENT.dbo.Log_Exception_Winform` | `Program.Application_ThreadException` | Lưu exception UI thread. |

Đây là suy luận theo tên bảng và vị trí sử dụng, chưa phải xác nhận schema/ý nghĩa nghiệp vụ từ database. Không có DDL trong repository.

## 9. DataAccess.cs — cách truy cập SQL

Connection string được hard-code trong source:
`SERVER=192.168.160.30; Uid=sa;Pwd=jtec123;Database=STOCKMANAGEMENT`

Các method:
- `RunQuery(string)`: mở connection dùng chung của instance, chạy SqlDataAdapter.Fill và trả DataTable; CommandTimeout = 1800 giây.
- `OpenConnect()` / `CloseConnect()`: mở/đóng connection field `con`; khi đóng gọi ClearPool.
- `ExcuteQuery(string)`: tạo SqlCommand nhưng không gán Connection và không thực thi command; hiện có dấu hiệu method lỗi/chưa hoàn thiện.
- `ExecuteNonQuery(string, params object[])`: tạo command nhưng không gán connection field `con`; gọi `command.Connection.Open()` khi Connection có thể null; cách truyền params là cặp tên/giá trị qua AddWithValue.
- `ExecuteScalar(string)`: tương tự tạo command không gán connection; không đóng connection.
- `GetDataTabale(string)`: tạo command gắn `con`, fill DataTable.
- `sqlBulkCopy(DataTable, string)`: tham số destination không được sử dụng; DestinationTableName hard-code thành `[DatabaseRepairPart].[dbo].[Status]`; không thấy đóng/dispose SqlBulkCopy/connection trong method.

**Thực tế hiện tại:** Form1 dùng chủ yếu `RunQuery` để INSERT. Đừng giả định các method còn lại đang được dùng hoặc hoạt động đúng.

## 10. Giao diện và thao tác người dùng

Các control trong Designer:
- Label nhắc người dùng minimize và không tắt.
- PictureBox/icon minh họa NotifyIcon.
- `timer1`: Enabled = true, Tick → `ProcessSoltecFile()`.
- `timer2`: Enabled = true, Interval = 900000 ms (15 phút), Tick handler rỗng.
- `timer3`: Enabled = true, Interval = 900000 ms (15 phút), Tick handler chỉ còn code comment.
- `NotifyIcon`: Visible = true, double-click → show form.
- TextBox `txtFilePath`.
- Button `button1`: Browse file .bin.
- Handler `button2_Click`: được gắn trong code, gọi asyncData và xóa file trong complete theo điều kiện ngày.

Do Designer chỉ cho thấy button1; cần xem event wiring/runtime nếu thay đổi UI để tránh nhầm button nào là thao tác import.

### Browse file

- Mở OpenFileDialog tại `CurrentDirectory\complete`.
- Chỉ lọc file `.bin`.
- Khi chọn file: hiển thị path vào TextBox; tạo destination theo `server_path\dd_MM_yyyy.dat`; copy bytes qua file tạm và copy đè destination; xóa temp; hiện MessageBox thành công.
- Handler này không gọi `loadDat` và không insert SQL.
- Không có kiểm tra `server_path` tồn tại/khả năng ghi hoặc fallback trong handler Browse.

### button2_Click

1. Ghi lại thời điểm hiện tại.
2. Gọi `asyncData()`.
3. Tính `newDate = currentDateTime.AddDays(-29)`.
4. Nếu folder `complete` tồn tại, duyệt `*.bin`; xóa file nếu LastWriteTime.Date trùng đúng ngày newDate.Date.

Chú ý: logic xóa là đúng một ngày (ngày cách hiện tại 29 ngày), không phải xóa tất cả file cũ hơn 29 ngày.

### button2_Click_1

- Đưa cửa sổ về góc phải dưới.
- Minimize form.
- Nếu file `file_path` tồn tại thì toggle biến `CheckReadfile`; khi chuyển từ 0 sang 1 gọi ngay `ProcessSoltecFile()`.
- Không có tác dụng dừng timer1; biến chỉ tham gia handler này. Vì vậy không mô tả đây là bật/tắt polling nếu chưa sửa/kiểm tra thêm.

## 11. Cập nhật phiên bản

`Form1_Load` gọi `checkUpdate()`.

Luồng:
1. Đọc dòng đầu của `CurrentDirectory\PathUpdate.txt` thành pathsource.
2. Tách path theo dấu backslash và Ping phần tử thứ ba (IP/host).
3. Nếu Ping thành công, so sánh LastWriteTime file trên share với file exe hiện tại.
4. Tìm file exe trong current directory, bỏ qua `AutoUpdate.exe`, lấy file exe đầu tiên.
5. Nếu source mới hơn, hỏi người dùng có cập nhật không.
6. Nếu đồng ý, chạy `AutoUpdate.exe`, gọi Application.Exit rồi tìm process `asyncDataSoltec` và Kill.

Các phụ thuộc ngoài repository:
- `PathUpdate.txt`
- đường dẫn cập nhật mạng được ghi trong file này
- `AutoUpdate.exe`
- share/network path có file cập nhật

Không có source `AutoUpdate.exe` hoặc mẫu `PathUpdate.txt` trong repo được khảo sát; quy trình update không thể xác minh end-to-end.

## 12. Logging và xử lý lỗi

### app_log.txt

`WriteLog` append vào file ở thư mục executable:
- timestamp yyyy-MM-dd HH:mm:ss
- nội dung message
- mọi exception trong chính WriteLog bị nuốt.

Hiện log được ghi khi khởi tạo config và khi ProcessSoltecFile hoàn tất thành công. Lỗi ProcessSoltecFile chỉ Debug.WriteLine.

### SQL exception log

`Program.Application_ThreadException` lấy exception UI thread và dựng INSERT vào `Log_Exception_Winform`; field app là `GetDataDap`, machine là tên máy, exception lấy StackTrace, created_at lấy DateTime.Now.

### Những lỗi chưa được bao phủ rõ

- Exception từ non-UI background/task (không thấy Task worker cụ thể).
- Exception trong timer handler có thể phụ thuộc WinForms ThreadException.
- Lỗi SQL có thể bị catch ở ProcessSoltecFile rồi chỉ ghi Debug.
- Không có log mức độ, correlation/file name, retry count, hoặc trạng thái từng record.
- Câu SQL logging exception cũng nối chuỗi trực tiếp.

## 13. Bảo mật và độ tin cậy — các vấn đề phải nhận diện trước khi sửa

Đây là các phát hiện từ source hiện tại, không phải khuyến nghị thay đổi nghiệp vụ tự động.

### P0 — Thông tin xác thực trong repository

Connection string SQL chứa hostname/IP, user `sa` và password dạng plaintext. Cần coi credential đã lộ trong source control:
- Không lặp lại password trong tài liệu, issue, log hoặc câu trả lời.
- Cần phối hợp chủ hệ thống để rotate credential và chuyển cấu hình ra khỏi source.
- Đánh giá quyền của SQL login theo least privilege; ứng dụng chỉ cần quyền trên các bảng cần dùng.
- Không đưa credential thật vào appsettings/config sample.

Ngoài ra repository chứa file `.pfx` dùng ký manifest. Cần xác minh đây có phải private signing key thật, có password hay không và có bị dùng ngoài mục đích test. Không xóa hoặc rotate khi chưa kiểm tra quy trình phát hành.

### P1 — SQL injection / dữ liệu lỗi

Các INSERT dùng string.Format nối chuỗi, bao gồm JSON. Dữ liệu JSON có dấu nháy đơn sẽ làm câu SQL lỗi; dữ liệu không tin cậy có thể tạo SQL injection. Khi sửa, dùng SqlParameter có kiểu/độ dài rõ ràng. Không chỉ thay dấu nháy bằng escape thủ công.

### P1 — Connection/resource lifecycle

- Tất cả SqlConnection/SqlCommand/SqlDataAdapter/FileStream/SqlBulkCopy cần using.
- Một số method DataAccess tạo SqlCommand không gán connection.
- ExecuteScalar không dispose/close.
- RunQuery không bảo đảm CloseConnect khi Fill ném exception.
- sqlBulkCopy không dùng destination argument và hard-code bảng.

### P1 — Tính toàn vẹn import

- Parser insert từng record nhưng không transaction toàn file.
- Retry có thể ghi trùng record đã insert trước lỗi.
- File nguồn có thể bị overwrite trong daily aggregate.
- Cần thiết kế idempotency key từ machine + record no + measurement timestamp (chỉ là hướng đề xuất; cần xác nhận business key với chủ hệ thống và schema).
- Chỉ xóa/đánh dấu input đã xử lý sau khi commit dữ liệu và xác nhận archive thành công.

### P2 — Binary parser

- Cần đọc đủ byte bằng vòng lặp, không dựa vào một lần FileStream.Read.
- Kiểm tra file size, offset, record count, offset + length tránh overflow/out-of-range.
- Cần phân biệt record hỏng: fail whole file hay skip record; hai luồng hiện không thống nhất.
- Cần có test với file mẫu hợp lệ, file bị truncate, sai header, sai CRC, type không hỗ trợ, ngày giờ không hợp lệ.

### P2 — Đồng thời

Timer và các thao tác người dùng đều chạy trên UI thread nên thao tác nặng có thể đóng băng UI. Nếu chuyển sang background cần có single-flight lock để tránh hai lần quét cùng xử lý một input. Đồng thời cần tránh đọc file trong khi Soltec đang ghi.

## 14. Những điều không được giả định

1. Không được gọi `ConvertBinToDat` là parser/converter; hiện tại nó copy nguyên bytes.
2. Không được coi `loadDat` và `asyncData` là cùng luồng: khác bảng đích, dedupe, xử lý lỗi và trigger.
3. Không được cho rằng nút Browse import SQL; nó chỉ copy file lên thư mục server.
4. Không được cho rằng timer2/timer3 đang làm việc; handler hiện rỗng/comment.
5. Không được cho rằng file daily .dat là archive bất biến; nó bị overwrite.
6. Không được cho rằng app là Windows Service; đây là WinForms minimize-to-tray.
7. Không được tự đổi thứ tự cột `data_date` / `created_at` nếu chưa xác minh downstream.
8. Không được đổi định dạng binary/CRC/offset nếu chưa test file Soltec mẫu.
9. Không được thêm schema hoặc mô tả kiểu cột SQL như sự thật khi repo không có DDL.
10. Không được đưa password hoặc dữ liệu nhạy cảm vào tài liệu.

## 15. Hướng dẫn cho AI Agent khi nhận task

### Bước 1 — Xác nhận trạng thái source

- Đọc tài liệu này.
- Kiểm tra branch và commit hiện tại; không mặc định source local giống main.
- Đọc `Form1.cs`, `DataAccess.cs`, `Program.cs` ở vùng liên quan.
- Kiểm tra git diff/status trước khi sửa; giữ nguyên thay đổi chưa commit của người dùng.
- Xác minh task thuộc automatic pipeline, manual batch import, browse/copy, update hay database access.

### Bước 2 — Vẽ tác động trước khi sửa

Mỗi thay đổi cần liệt kê:
- entry point/event bị ảnh hưởng;
- file input và file output;
- parser/record fields có ảnh hưởng;
- bảng SQL và cột bị ghi;
- cách xử lý lỗi/retry;
- khả năng tạo duplicate hoặc mất file;
- tương thích với downstream consumers.

### Bước 3 — Giữ nghiệp vụ trong khi cải thiện kỹ thuật

Ưu tiên:
1. Thêm test/fixture cho parser trước khi thay parser.
2. Dùng parameterized SQL và quản lý connection/resource đúng vòng đời.
3. Xác minh schema SQL và downstream trước khi đổi tên/ý nghĩa cột.
4. Thiết kế transaction/idempotency cho import trước khi thêm retry.
5. Tạo cơ chế file handoff an toàn trước khi chuyển polling sang background.
6. Tách parser và data access khỏi Form1 theo từng bước nhỏ, không rewrite toàn bộ khi task không yêu cầu.
7. Ghi log có thông tin file/machine/record và exception, không log credential.

### Bước 4 — Kiểm thử tối thiểu

- Build Debug và Release trên Windows/Visual Studio với .NET Framework 4.8 targeting pack.
- Chạy parser với file Soltec thực tế đã được ẩn thông tin sản xuất nếu cần.
- So sánh số record parse được với dữ liệu nguồn/phần mềm Soltec.
- Xác minh CRC/header và record count.
- Test SQL connection thất bại, permission thiếu, timeout, dữ liệu có dấu nháy đơn.
- Test file bị ghi dở, file trùng tên, mất mạng tới server share, SQL ngắt giữa import.
- Test chạy hai instance và thao tác timer cùng lúc.
- Xác nhận downstream report vẫn đọc đúng dữ liệu.
- Không test ghi production DB nếu chưa được phép; dùng DB test/backup.

### Bước 5 — Báo cáo hoàn thành

Mỗi PR/commit nên ghi:
- vấn đề và nguyên nhân gốc;
- luồng trước/sau;
- file và method thay đổi;
- thay đổi dữ liệu/schema nếu có;
- test đã chạy và kết quả;
- rủi ro còn lại;
- cách rollback.

## 16. Kế hoạch cải tiến theo thứ tự ưu tiên

Không phải yêu cầu tự động triển khai; dùng để lập kế hoạch khi được giao.

### Phase A — Chặn rủi ro dữ liệu/bảo mật
- Rotate SQL credential và đưa secrets ra khỏi source.
- Parameterize mọi SQL statement.
- Sửa DataAccess lifecycle/connection assignment.
- Ghi log lỗi đầy đủ, không nuốt exception.

### Phase B — Bảo đảm parser
- Tách SoltecBinaryParser khỏi Form1.
- Xây dựng FileStream.ReadExactly helper tương thích .NET Framework 4.8.
- Validate length/offset/type/CRC.
- Tạo test fixtures và golden-file tests.
- Đảm bảo parser hai luồng dùng chung implementation.

### Phase C — Bảo đảm import
- Chốt quy tắc staging/final và ý nghĩa timestamp/cột.
- Xác định business key và unique constraint phù hợp.
- Transaction theo file hoặc theo batch rõ ràng.
- Có trạng thái processing/archive/failed; không xóa nguồn trước khi xác nhận commit.
- Không overwrite dữ liệu ngày nếu yêu cầu cần lưu mọi lần capture.

### Phase D — Tách kiến trúc và vận hành
- Tách Config, Parser, ImportService, Repository và UI.
- Chạy polling background có cancellation và single-flight.
- Bổ sung health/status UI hoặc log vận hành.
- Xác định rõ chế độ chạy startup, minimize-to-tray và restart sau lỗi.
- Xây quy trình triển khai/update có version/checksum/rollback.

## 17. Thông tin còn cần xác minh ngoài repository

Agent cần hỏi/kiểm tra tại môi trường thật trước khi thay đổi các nội dung sau:
- DDL, index, unique key, trigger và datatype của ba bảng SQL.
- Hệ thống nào đọc `temp_report_seltec_dap` và `ReportSeltec_DAP`; staging có được job khác chuyển dữ liệu hay không.
- Ý nghĩa chính xác của `data_date` và `created_at`.
- File `temp.bin` do Soltec ghi theo cơ chế truncate/rewrite/atomic rename hay append.
- Đặc tả chính thức của file CFML và CRC.
- Tần suất Timer1 mong muốn và yêu cầu SLA lấy dữ liệu.
- `PathUpdate.txt`, `AutoUpdate.exe`, mạng share và quy trình triển khai.
- Hành vi nghiệp vụ mong muốn khi có record sai CRC hoặc record type không hỗ trợ.
- Có cần giữ nguyên file archive, retention policy và cách khôi phục sau import lỗi.

## 18. File tham chiếu gốc

Các file cần mở khi cần kiểm chứng chi tiết:
- `asyncDataSoltec/Form1.cs`: constructor, `ProcessSoltecFile`, `loadDat`, `asyncData`, `Record_st`, `CRC32B`, `checkUpdate`, event handlers.
- `asyncDataSoltec/DataAccess.cs`: connection string và các phương thức SQL.
- `asyncDataSoltec/Program.cs`: mutex, entry point, exception handler.
- `asyncDataSoltec/Form1.Designer.cs`: controls, timer intervals, event wiring.
- `asyncDataSoltec/config.ini`: runtime paths.
- `asyncDataSoltec/App.config`: .NET runtime và appSettings cũ.
- `asyncDataSoltec/asyncDataSoltec.csproj`: framework, dependencies, output/publish/signing.
- `AsyncDataSoltec.sln`: solution/project mapping.

---

## Quy tắc duy trì tài liệu

Khi thay đổi luồng hoặc cấu trúc:
1. Cập nhật tài liệu cùng PR với code.
2. Cập nhật sơ đồ luồng, bảng SQL, cấu hình và cảnh báo rủi ro.
3. Ghi commit SHA đã đối chiếu.
4. Không đánh dấu một hành vi là “đã xác nhận” nếu mới chỉ suy luận từ tên biến/bảng.
5. Không ghi secrets, connection string thực hoặc dữ liệu mẫu nhạy cảm.
