# 04 — Vòng đời WinForms và Timer

## Nền tảng

Giữ WinForms .NET Framework 4.8. Không đổi sang Windows Service hoặc .NET 8.

## Startup

1. Program.Main đăng ký exception handler và lấy Mutex.
2. Application.Run tạo Form1.
3. Form1 đọc config.
4. Form1 tiếp nhận file hiện có ngay khi khởi động.
5. Timer1 tiếp tục polling.

Startup scan và Timer1 phải dùng chung single-flight gate để tránh xử lý cùng file hai lần.

## Timer1 — yêu cầu đã chốt

- Interval mục tiêu 100 ms.
- V1 hiện Enabled=true nhưng không set Interval; WinForms default là 100 ms.
- Khi nâng cấp phải set Interval=100 tường minh.
- Không dùng 1 giờ của V2 hoặc 10 giây của V3.
- Owner sẽ xác minh/cập nhật thông số phát sinh file của Soltec sau; hiện tại giữ 100 ms.

Timer1 chỉ:
1. Kiểm tra file tồn tại.
2. Lấy fingerprint nhanh.
3. Check single-flight.
4. Schedule snapshot worker.
5. Return.

Không chạy parser, Dapper, SQL transaction, CSV hoặc server upload trên UI thread.

## Background work

- Snapshot worker: stable copy, verify source.
- Processing worker: parser, metadata matcher, SQL transaction.
- CSV worker: export/retry.
- Archive worker: upload/retry.
- Recovery worker: đọc Pending/InComplete sau restart.

Workers cần giới hạn concurrency, cancellation và log rõ ràng. Không tạo Task.Run mỗi tick không kiểm soát.

## Timer2/Timer3

V1 có timer2/timer3 interval 15 phút nhưng handler hiện rỗng/comment. Có thể tái sử dụng để recovery/retry sau khi xác định nhiệm vụ, nhưng không ảnh hưởng Timer1 100 ms.

## Minimize và Mutex

Giữ NotifyIcon/minimize behavior V1. Ứng dụng vẫn cần process đang chạy trong user session; không coi là Windows Service. Không kill cưỡng bức instance đang ghi file/SQL. Recovery phải chạy được sau restart.
