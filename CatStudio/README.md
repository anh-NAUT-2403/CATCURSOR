# CatStudio

Công cụ dựng ảnh và kiểm tra MeoCursor trên Windows với .NET 10 và WPF. Các lệnh dưới đây chạy từ thư mục CatStudio. App sử dụng trực tiếp ảnh PNG trong MeoCursor/Assets nên khi mở app không cần chạy công cụ này.

## Dựng lại ảnh sau khi sửa mô hình

```powershell
dotnet run -c Release
dotnet run -c Release -- --bake
dotnet build ../MeoCursor -c Release
```

Lệnh đầu tạo preview.png để kiểm tra các góc nhìn. Lệnh thứ hai thay thế ba bộ ảnh chuyển động và ba ảnh xem trước. Thêm white, orange hoặc gray sau --bake để chỉ dựng lại một bé. CatSheet.cs quy định kích thước ô, số góc và số khung của từng tư thế. Khi thay đổi thông số này, cần dựng lại cả ba bộ ảnh.

## Kiểm tra bản Release

```powershell
dotnet run -c Release -- --check ../MeoCursor/bin/Release/net10.0-windows/MeoCursor.dll
dotnet run -c Release -- --demo ../MeoCursor/bin/Release/net10.0-windows/MeoCursor.dll
```

Lệnh --check mô phỏng chuyển động, mở tài nguyên WPF và đo thời gian dựng khung ngoài màn hình. Lệnh --demo cần FFmpeg trong PATH và tạo lại MeoCursor-preview.mp4. Cả hai đều giữ nguyên con trỏ và thiết lập khởi động của Windows.
