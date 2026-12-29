# COMToEthernet

## Thêm setting mới vào App.config

Chỉ sửa `COMToEthernet/App.config` là chưa đủ. Khi nâng cấp, bộ cài giữ nguyên `%APPDATA%\COMToEthernet\App.config` mà người dùng đã chỉnh, nên các máy đang chạy sẽ không có setting mới. Phải làm đủ các bước:

1. Thêm key và giá trị mặc định vào `COMToEthernet/App.config` (dùng cho máy cài mới).
2. Trong `Form1.cs`, đọc setting bằng `settings.GetValueOrDefault("TenKey")` và luôn có giá trị mặc định khi thiếu key hoặc giá trị sai. Setting dùng khi kết nối thì đọc trong `Connect()`, setting hiển thị trên form thì đọc trong `Form1_Load()`.
3. Trong `Connect()`, ghi key vào `settings` trước `ConfigStore.Save(settings)` để file cũ tự được bổ sung key còn thiếu.
4. Kiểm thử với một file `App.config` cũ chưa có key mới: app chạy bằng giá trị mặc định, sau khi Connect thì key mới được thêm vào và các giá trị cũ không đổi.

Mẫu để làm theo: `FrameTimeout` và `ResponseTimeout`.

## Tăng phiên bản khi phát hành

Không sửa tay số phiên bản. Mở terminal ở thư mục gốc project và chạy một trong hai lệnh:

Tự tăng số cuối (ví dụ 1.0.10 → 1.0.11):

```powershell
powershell -ExecutionPolicy Bypass -File .\set-version.ps1
```

Đặt số cụ thể (phải cao hơn bản hiện tại):

```powershell
powershell -ExecutionPolicy Bypass -File .\set-version.ps1 1.1.0
```

Sau đó:

1. Nếu Visual Studio đang mở và hỏi, chọn **Reload**.
2. Build lại project bộ cài `COMToEthernetIns` trong Visual Studio.
3. Commit.

Script cập nhật `Version` trong csproj cùng `ProductVersion`, `ProductCode` và `PackageCode` của bộ cài. Nhãn phiên bản trên form tự lấy theo `Version`. File exe/dll phải tăng phiên bản cùng bộ cài, nếu không Windows Installer có thể giữ lại file cũ khi nâng cấp.
