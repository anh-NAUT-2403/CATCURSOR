# MeoCursor

Mèo đuổi theo cuộn len trên Windows 10/11 x64.

[Tải MeoCursor.exe](https://github.com/anh-NAUT-2403/CATCURSOR/releases/latest/download/MeoCursor.exe) và lưu vào một thư mục cố định. Bản này có sẵn .NET. Mở ứng dụng, chọn mèo và nhấn **Áp dụng**. Nhấn **Khôi phục** để tắt mèo và trả lại con trỏ Windows.

## Cập nhật

Từ v1.0.3, ứng dụng tự kiểm tra khi mở cửa sổ cài đặt. Bạn cũng có thể nhấn **Kiểm tra cập nhật**. Chọn **Yes** khi có bản mới để tải, kiểm tra và khởi động lại ngay trong app. Giữ thư mục ứng dụng ở vị trí bạn có quyền ghi.

Nếu đang dùng v1.0.2 trở về trước, cần nâng cấp thủ công một lần. Chọn **Khôi phục**, đóng ứng dụng rồi chạy [bộ cài](https://github.com/anh-NAUT-2403/CATCURSOR/releases/latest/download/MeoCursor-Setup.exe) hoặc thay file chạy độc lập. Bộ cài cần .NET Desktop Runtime 10 x64. MeoCursor-Light.exe dành cho trình cập nhật của bản cài đặt.

## Phát hành cho bạn bè

Sau khi sửa mã, đổi Version trong MeoCursor/MeoCursor.csproj và chạy các lệnh sau từ thư mục gốc. Ví dụ cho bản 1.0.4

```powershell
git add MeoCursor CatStudio Installer .github README.md
git commit -m "MeoCursor 1.0.4"
git push origin main
git tag v1.0.4
git push origin v1.0.4
```

GitHub Actions dùng số phiên bản trong thẻ để đóng gói và đính kèm EXE vào GitHub Releases. Dùng số mới mỗi lần và kiểm tra mục Actions để xem kết quả. Kho cần công khai để người dùng có thể kiểm tra cập nhật mà không đăng nhập.

[Xem cách dựng mô hình và kiểm tra chuyển động](CatStudio/README.md).
