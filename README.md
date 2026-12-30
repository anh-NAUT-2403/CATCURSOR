# MeoCursor

Mèo đuổi theo cuộn len trên Windows 10/11 x64.

[Tải MeoCursor.exe](https://github.com/anh-NAUT-2403/CATCURSOR/releases/latest/download/MeoCursor.exe) và lưu vào một thư mục cố định. Bản này có sẵn .NET. Mở ứng dụng, chọn mèo và nhấn **Áp dụng**. Nhấn **Khôi phục** để tắt mèo và trả lại con trỏ Windows.

## Cập nhật

Từ bản phát hành có bộ cài, chọn **MeoCursor-Setup.exe** để tiết kiệm dung lượng nếu máy có .NET Desktop Runtime 10 x64. Nếu thiếu, bộ cài sẽ đề nghị mở trang Microsoft để tải runtime. Chọn **Khôi phục** và đóng ứng dụng trước khi chạy bộ cài để nâng cấp hoặc gỡ cài đặt.

Bấm **Kiểm tra cập nhật** để so sánh với bản phát hành mới nhất trên GitHub. Khi có bản mới, tải MeoCursor.exe từ trang phát hành. Chọn **Khôi phục** trong bản cũ, đóng ứng dụng rồi thay tệp cũ. Mở lại, chọn mèo và bật lại tùy chọn khởi động nếu cần.

## Phát hành cho bạn bè

Sau khi sửa mã, đổi Version trong MeoCursor/MeoCursor.csproj và chạy các lệnh sau từ thư mục gốc. Ví dụ cho bản 1.0.1

```powershell
git add MeoCursor CatStudio Installer .github README.md
git commit -m "MeoCursor 1.0.1"
git push origin main
git tag v1.0.1
git push origin v1.0.1
```

GitHub Actions dùng số phiên bản trong thẻ để đóng gói và đính kèm EXE vào GitHub Releases. Dùng số mới mỗi lần và kiểm tra mục Actions để xem kết quả. Kho cần công khai để người dùng có thể kiểm tra cập nhật mà không đăng nhập.

[Xem cách dựng mô hình và kiểm tra chuyển động](CatStudio/README.md).
