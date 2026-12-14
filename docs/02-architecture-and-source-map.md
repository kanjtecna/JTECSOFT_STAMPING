# 02 — Kiến trúc và bản đồ source

## Kiến trúc hiện tại

Ứng dụng là WinForms đơn project. Phần lớn orchestration, file I/O, binary parsing và database calls nằm trong Form1.cs. DataAccess.cs chỉ là helper SQL, chưa phải tầng repository độc lập.

## Sơ đồ thành phần

Soltec Pro-Lite
→ path_soltec / temp.bin
→ Form1
→ ProcessSoltecFile() hoặc asyncData()
→ ConvertBinToDat() / loadDat() / Record_st / CRC32B
→ DataAccess.cs
→ SQL Server / STOCKMANAGEMENT
→ báo cáo hoặc consumer bên ngoài repository.

Form1 cũng phụ trách UI, Timer, Browse handler và checkUpdate().

## Quan hệ phụ thuộc

- Program.cs tạo Form1 và đăng ký UI ThreadException.
- Form1 đọc config, quản lý Timer và gọi các method xử lý.
- Form1 gọi trực tiếp DataAccess; không có DI container hoặc repository interface.
- loadDat() tự parse file, sau đó gọi DataAccess.RunQuery().
- asyncData() có parser riêng và gọi DataAccess.RunQuery().
- Record_st được serialize JSON trước khi ghi SQL.
- CRC32B kiểm tra CRC từng record.
- Các consumer downstream của bảng SQL không nằm trong repository.

## Cấu trúc source

| Path | Trách nhiệm |
|---|---|
| AsyncDataSoltec.sln | Solution mapping |
| asyncDataSoltec/Program.cs | Entry point, Mutex, exception handler |
| asyncDataSoltec/Form1.cs | Nghiệp vụ chính, parser, I/O, SQL, update |
| asyncDataSoltec/Form1.Designer.cs | Controls, Timer, NotifyIcon, event wiring |
| asyncDataSoltec/Form1.resx | Tài nguyên Form |
| asyncDataSoltec/DataAccess.cs | SQL helper |
| asyncDataSoltec/config.ini | Runtime paths |
| asyncDataSoltec/App.config | Runtime .NET và appSettings legacy |
| asyncDataSoltec/asyncDataSoltec.csproj | Target framework, references, package, publish |
| asyncDataSoltec/Properties/* | Assembly/resource/settings generated |

## Method trọng tâm trong Form1.cs

| Method/class | Vai trò |
|---|---|
| Form1() | Đọc config, gọi ProcessSoltecFile() ngay khi khởi tạo |
| timer1_Tick | Gọi lại ProcessSoltecFile() |
| ProcessSoltecFile() | Automatic file ingestion pipeline |
| ConvertBinToDat() | Copy nguyên bytes |
| loadDat() | Parse và ghi staging table |
| asyncData() | Batch parse/import vào report table |
| Record_st | DTO record |
| CRC32B | CRC calculator |
| checkUpdate() | Kiểm tra bản cập nhật |
| PingToAddress() | Ping host |
| WriteLog() | Ghi app_log.txt |

## Đặc điểm kiến trúc cần nhớ

- Không có dependency injection.
- Không có application service riêng.
- Không có abstraction cho file source, parser hoặc repository.
- Hai parser lặp logic decode.
- File I/O, SQL và UI events cùng nằm trong Form1.
- Snapshot không có test project.

Khi refactor, tách dần theo trách nhiệm (configuration, parser, import service, repository, UI), giữ baseline bằng test và tránh rewrite không cần thiết.
