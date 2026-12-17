# Kiến trúc VTools Core

[English](ARCHITECTURE.en.md)

Add-in dùng chung một dự án C#/WPF cho Revit 2022–2027. Mỗi cấu hình biên dịch chọn bộ thư viện Revit API và nền tảng .NET tương ứng với năm phát hành.

| Revit | Framework |
| --- | --- |
| 2022–2024 | .NET Framework 4.8 |
| 2025–2026 | .NET 8 |
| 2027 | .NET 10 |

## Cách Revit nạp và chạy add-in

- [Manifest](VToolsCore.addin) đăng ký `VToolsV4.Application` trong assembly `VToolsCore.dll`.
- [Application.cs](Application.cs) nạp tài nguyên WPF, tạo tab trên ribbon và đăng ký lệnh cho từng mô-đun.
- [Commands](Commands) chứa các lệnh triển khai `IExternalCommand`. Các lệnh mở cửa sổ thường dùng [BaseCommand](Core/BaseCommand.cs) để nhận `IRevitContext` và chuyển tiếp cho mô-đun.
- Các kiểu giao diện WPF dùng chung nằm trong [Resources/Styles.xaml](Resources/Styles.xaml). Chuỗi tiếng Anh và tiếng Việt nằm trong hai tệp `Strings*.resx`.

Xem hướng dẫn cài đặt và danh sách chức năng trong [README của kho mã nguồn](../README.md). Khi sửa manifest, tham khảo [hướng dẫn đăng ký add-in của Autodesk](https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API/files/Revit_API_Developers_Guide/Introduction/Add_In_Integration/Revit_API_Revit_API_Developers_Guide_Introduction_Add_In_Integration_Add_in_Registration_html.html).

## Phụ thuộc giữa các lớp

```text
Revit ribbon → Command → Composition → View + ViewModel
                                            ↓
                                 Use case / port + DTO
                                            ↑
                                     Revit gateway
                                            ↓
                              IRevitContext.Executor
```

ViewModel lưu trạng thái giao diện và gọi các thao tác qua những giao diện trong `Ports`. Gateway làm việc trực tiếp với `Document`, `Element`, `Solid` và `Transaction`. Khi thao tác bắt đầu từ cửa sổ modeless, gateway gọi Revit API trong hàm callback của executor và chuyển kết quả thành DTO để trả về giao diện. Các use case và quy tắc viết bằng C# thuần có thể dùng lại trong nhiều luồng xử lý mà không cần tạo đối tượng Revit.

[Core](Core/README.md) chứa executor, adapter, phần bản địa hóa, phần theo dõi tiến độ, hệ thống ghi nhật ký và các hàm tiện ích. Khi bổ sung chức năng, xem [hướng dẫn tổ chức mô-đun](FEATURE_MIGRATION_PROMPT.md).

## Tổ chức Formwork Manager

`Models` chứa các kiểu dữ liệu, `Ports` định nghĩa các giao diện và `Infrastructure` triển khai các thao tác với Revit API. `Views` và `ViewModels` phụ trách giao diện. Khi tách thêm logic nghiệp vụ, giữ phần xử lý hình học Revit và ghi tham số trong gateway. Đặt các phép tính thuần C# trong lớp nghiệp vụ hoặc service, rồi nối các thành phần trong `Composition`. Giao diện quản lý cửa sổ tiến độ. Lớp thực thi tác vụ cập nhật tiến độ và nhận yêu cầu hủy.

Xem [Formwork Manager](FormworkManager/README.md) và [hướng dẫn SolidManager](Core/_Class/README.md).
