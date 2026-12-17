# Hướng dẫn tổ chức và chuyển chức năng vào VTools Core

[English](FEATURE_MIGRATION_PROMPT.en.md)

Khi chuyển một chức năng vào VTools Core, hãy xác định cách gọi lệnh, quy trình thao tác trên giao diện, dữ liệu đầu vào và đầu ra, các transaction Revit, cách lưu cấu hình và tài nguyên đi kèm. Đối chiếu với một mô-đun hiện có và [kiến trúc add-in](ARCHITECTURE.md).

## Cấu trúc mô-đun

| Thư mục | Trách nhiệm |
| --- | --- |
| `Models` | DTO, trạng thái nghiệp vụ và kiểu dữ liệu thuần C# |
| `Ports` | Định nghĩa các giao diện mà ViewModel hoặc use case sử dụng |
| `Infrastructure` | Truy cập Revit API, xử lý hình học, quản lý transaction và chuyển đổi dữ liệu qua DTO |
| `Services` / `UseCases` | Tách riêng quy tắc nghiệp vụ, thao tác với tệp hoặc quy trình xử lý có đầu vào và đầu ra rõ ràng |
| `Views` / `ViewModels` | Giao diện WPF, lệnh, trạng thái để liên kết dữ liệu và báo cáo |
| `Composition` | Khởi tạo ViewModel và nối các giao diện với lớp triển khai cụ thể |

Giữ các đối tượng Revit trong gateway hoặc các lớp hạ tầng. Với thao tác từ cửa sổ modeless, gọi Revit API qua `IRevitContext.Executor`. Chuyển đổi đơn vị khi đưa dữ liệu vào hoặc lấy dữ liệu ra khỏi nơi dùng hệ đơn vị khác. Nếu mô hình đã có dữ liệu, giữ nguyên tên, kiểu và GUID của tham số dùng chung.

Đặt lớp lệnh trong `Commands` và đăng ký nút trên ribbon trong `Application.cs`. Bổ sung biểu tượng, bản dịch và tài liệu cho mô-đun khi cần. [Copy Parameter](CopyParameter/README.md) minh họa mô-đun có gateway. [Tool1](Tool1/README.md) là mẫu lệnh WPF theo mô hình MVVM.
