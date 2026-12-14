# 04 — Vòng đời ứng dụng và giao diện

## Program.Main

Program.cs:
1. Đăng ký Application.ThreadException.
2. Lấy Mutex tên cố định GetDataDap.
3. Nếu Mutex không lấy được, hiện thông báo ứng dụng đang chạy rồi thoát.
4. Bật Visual Styles.
5. Application.Run(new Form1()).
6. Khi message loop kết thúc, release Mutex.

Mutex cố định, không phân biệt user/session/machine. Không đổi tên nếu chưa đánh giá tác động.

## Form1 constructor

1. InitializeComponent().
2. Đọc config.ini.
3. Nạp file_path, file_browse, server_path.
4. Ghi path vào app_log.txt.
5. Đưa form xuống góc dưới bên phải vùng làm việc.
6. Đặt FixedSingle và Minimized.
7. Gọi ProcessSoltecFile() ngay.

Vì vậy file có sẵn có thể được xử lý ngay trong lúc tạo Form, trước khi user tương tác.

## Timer

| Timer | Designer | Handler | Hành vi |
|---|---|---|---|
| timer1 | Enabled=true; không set Interval riêng | timer1_Tick | Gọi ProcessSoltecFile() |
| timer2 | Enabled=true; Interval=900000 ms | timer2_Tick | Rỗng |
| timer3 | Enabled=true; Interval=900000 ms | timer3_Tick | Chỉ còn comment |

WinForms Timer mặc định Interval = 100 ms nếu không được gán khác. Designer snapshot không gán Interval cho timer1, do đó theo source hiện tại timer1 dùng mặc định. Kiểm tra runtime code nếu có thay đổi interval nơi khác.

Timer chạy trên UI thread; tác vụ file/SQL nặng có thể làm UI không phản hồi.

## Minimize và NotifyIcon

- OnResize: khi WindowState là Minimized thì gọi Hide().
- NotifyIcon Visible=true.
- Double-click NotifyIcon hiển thị Form và đưa WindowState về Normal.
- Label nhắc người vận hành thu nhỏ, không tắt chương trình.

Đây là WinForms app chạy trong message loop, không phải Windows Service. Khi user log off hoặc process bị kill, ứng dụng không tiếp tục chạy.

## Controls được thấy trong Designer

- label1, label2
- pictureBox1
- timer1, timer2, timer3
- notifyIcon1
- txtFilePath
- button1 caption Browse
- openFileDialog1

button1_Click là Browse handler.

Lưu ý: Form1.cs có method button2_Click và button2_Click_1, nhưng Form1.Designer.cs snapshot không khai báo button2 hoặc event binding tương ứng. Không khẳng định chúng là nút đang hiển thị/được người dùng bấm; cần xác minh lại khi làm task liên quan.

## Handler phụ

- Form1_Load gọi checkUpdate().
- pictureBox1_Click rỗng.
- openFileDialog1_FileOk rỗng.
- timer2_Tick rỗng.
- timer3_Tick chỉ comment.
- button2_Click_1 có logic toggle CheckReadfile và có thể gọi ProcessSoltecFile nhưng chưa thấy wiring trong Designer.

## Sơ đồ vòng đời

Program.Main → đăng ký exception → Mutex → Application.Run(Form1)
→ InitializeComponent → load config → minimize → ProcessSoltecFile initial call
→ message loop → timer1 Tick / Form Load / NotifyIcon events.

Event ordering cụ thể cần xét WinForms message loop; initial call trong constructor là độc lập với Timer tick.
