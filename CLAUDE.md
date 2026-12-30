# COMToEthernet

## Cấu trúc

- `Gateway.cs`: một kênh COM–TCP. Không được đụng tới giao diện.
- `ChannelManager.cs`: danh sách kênh, Start/Stop và áp dụng cấu hình mới.
- `Views/`: Dashboard tự đọc trạng thái mỗi 500 ms; Settings sửa JSON trực tiếp.
- Cấu hình: `%APPDATA%\COMToEthernet\appsettings.json`, có bản dự phòng `.bak`. App tự tạo file này ở lần chạy đầu tiên, bộ cài không chứa nó.

## Thêm setting mới

1. Thêm thuộc tính có giá trị mặc định vào `AppSettings` (chung) hoặc `ChannelSettings` (từng kênh) trong `AppSettings.cs`. File cũ thiếu key sẽ tự dùng giá trị mặc định, và key được ghi vào file ở lần Save kế tiếp.
2. Setting của kênh cần kiểm tra giá trị trong `ChannelSettings.GetError()`.
3. Không đổi tên thuộc tính đã có: tên đó là key trong file của các máy đang chạy.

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
