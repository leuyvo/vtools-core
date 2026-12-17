# Đóng góp cho VTools Core

[English](CONTRIBUTING.en.md)

## Gửi góp ý, đề xuất tính năng hoặc báo lỗi qua GitHub Issues

1. Đăng nhập GitHub bằng tài khoản có quyền truy cập repo, rồi mở [Issues của VTools Core](https://github.com/leuyvo/vtools-core/issues).
2. Tìm xem đã có issue về cùng chủ đề chưa. Nếu có, hãy bình luận vào issue đó để bổ sung thông tin.
3. Nếu chưa có, chọn **New issue**, đặt tiêu đề ngắn gọn, viết mô tả theo gợi ý bên dưới rồi chọn **Submit new issue**.

- **Góp ý hoặc đề xuất tính năng**. Mô tả công cụ liên quan (nếu có), công việc bạn đang làm trong Revit, khó khăn gặp phải và kết quả bạn mong muốn.
- **Báo lỗi**. Ghi rõ phiên bản Revit và VTools Core, tên công cụ, các bước tái hiện, kết quả thực tế và kết quả mong đợi.
- Nếu cần gửi mô hình, snapshot hoặc nhật ký, hãy dùng dữ liệu mẫu hoặc loại bỏ thông tin cá nhân, dữ liệu dự án và nội dung thuộc phạm vi bảo mật trước khi đính kèm.

## Gửi thay đổi

- Trong pull request, mô tả mục đích của thay đổi, các phiên bản Revit liên quan và những gì bạn đã kiểm tra.
- Với mã, biểu tượng hoặc tài nguyên bên thứ ba, ghi rõ nguồn và giấy phép, đồng thời giữ các thông báo bản quyền và giấy phép bắt buộc. Khi thay đổi thành phần đi kèm bản phát hành, cập nhật [thông báo bên thứ ba](THIRD-PARTY-NOTICES.txt) theo phiên bản thực tế được đóng gói.
- Khi gửi đóng góp để đưa vào dự án, bạn xác nhận mình có quyền gửi và cấp phép cho phần đóng góp theo mục 5 của [Apache License 2.0](LICENSE). Nếu phần đóng góp thuộc quyền của công ty, khách hàng hoặc bên khác, hãy xác nhận quyền đóng góp theo giấy phép này trước khi gửi.

Nếu cần trao đổi về quyền sử dụng nội dung trong dự án, liên hệ Lê Uy Võ tại [trang cá nhân](https://leuyvo.com/about/).

## Tạo bộ cài Windows

Trên Windows, dùng .NET SDK 10 trở lên và Inno Setup 7. Chạy lệnh sau từ thư mục gốc của kho mã. Thay đường dẫn `ISCC.exe` bằng đường dẫn trên máy của bạn. [Tải Inno Setup](https://jrsoftware.org/inno-setup/downloads)

```powershell
.\installer\Build-Installers.ps1 -IsccPath 'C:\Program Files\Inno Setup 7\ISCC.exe'
```

Script tạo sáu bộ cài cho Revit 2022–2027 cùng tệp `SHA256SUMS.txt` trong `artifacts\installers\<phiên-bản>\`. Khi phát hành trên GitHub, đính kèm các tệp này vào mục **Assets** của bản phát hành tương ứng.
