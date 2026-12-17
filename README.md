# VTools Core

[English](README.en.md)

VTools Core là bộ công cụ mã nguồn mở cho **Autodesk Revit 2022–2027**, hỗ trợ dựng mô hình, bóc tách khối lượng và xử lý dữ liệu BIM.

## Tải và cài đặt

1. Mở [GitHub Releases](https://github.com/leuyvo/vtools-core/releases) và chọn bản phát hành bạn muốn cài. Trong mục **Assets**, tải tệp `VToolsCore-<phiên-bản>-Revit<năm>-Setup.exe` đúng với năm của Revit. Ví dụ, với Revit 2025 và VTools Core 4.0.0, chọn `VToolsCore-4.0.0-Revit2025-Setup.exe`.
2. Đóng Revit, chạy tệp `Setup.exe` vừa tải và hoàn tất trình cài đặt. Bộ cài dành cho tài khoản Windows hiện tại và không yêu cầu quyền quản trị, mã nguồn hay .NET SDK.
3. Mở lại Revit, mở một mô hình và chọn tab **VTools Core** trên ribbon.

Nếu dùng nhiều phiên bản Revit trên cùng máy, chạy bộ cài tương ứng cho từng phiên bản. Để cập nhật, đóng Revit và chạy bộ cài mới cho cùng năm. Để gỡ, đóng Revit và tìm mục **VTools Core for Revit <năm> <phiên-bản>** trong **Settings → Apps → Installed apps** của Windows.

### Biên dịch và cài đặt thủ công

Trên Windows với .NET SDK 10 trở lên, chạy lệnh sau từ thư mục gốc của kho mã. Ví dụ dùng Revit 2025.

```powershell
dotnet build .\VToolsCore.sln -c Release2025 --no-incremental
```

1. Chọn cấu hình `Release<năm>` tương ứng với bản Revit đang dùng, từ `Release2022` đến `Release2027`.
2. Đóng Revit. Từ `VToolsV4\bin\<năm>\Release\`, sao chép tệp `VToolsCore_<năm>.addin` và toàn bộ thư mục `VTools Core` vào `%APPDATA%\Autodesk\Revit\Addins\<năm>\`. Ví dụ, với Revit 2027, dùng thư mục `%APPDATA%\Autodesk\Revit\Addins\2027\`. [Tài liệu đăng ký add-in của Autodesk](https://help.autodesk.com/cloudhelp/2027/ENU/Revit-API/files/Revit_API_Developers_Guide/Introduction/Getting_Started/Using_the_Autodesk_Revit_API/Revit_API_Revit_API_Developers_Guide_Introduction_Getting_Started_Using_the_Autodesk_Revit_API_Registration_of_add_ins_html.html)
3. Khởi động Revit, mở một mô hình và tìm tab **VTools Core** trên ribbon.

## Công cụ trong add-in

| Nhóm trên ribbon | Công cụ | Chức năng |
| --- | --- | --- |
| Parameters | [Copy Parameter](VToolsV4/CopyParameter/README.md) | Sao chép giá trị giữa các tham số. |
| Selection | [Property Selection](VToolsV4/PropertySelection/README.md) | Tìm và chọn phần tử theo nhóm đối tượng và giá trị tham số. |
| Grid | [Grid Get](VToolsV4/GridGet/README.md) | Xác định vị trí phần tử theo lưới trục. |
| Wall | [Offset Wall](VToolsV4/OffsetWall/README.md) | Điều chỉnh đỉnh tường theo sàn hoặc dầm kết cấu giao với tường. |
| Wall | [Wall Finishing By Room](VToolsV4/WallFinishingByRoom/README.md) | Tạo tường hoàn thiện theo biên phòng. |
| Beam | [Section for Beam](VToolsV4/BeamViewSection/README.md) | Tạo mặt cắt dầm hàng loạt. |
| Formwork / Cốp pha | [Calculate Formwork / Tính toán Cốp pha](VToolsV4/FormworkManager/README.md) | Tính diện tích cốp pha. |
| Formwork / Cốp pha | [Modelling Formwork](VToolsV4/ModellingFormwork/README.md) | Dựng cốp pha từ mô hình kết cấu liên kết. |
| Tiles | [Create Tiles](VToolsV4/CreateTiles/README.md) | Bố trí gạch lát hoặc ốp. |
| Excavation | [Excavation](VToolsV4/Excavation/README.md) | Dựng khối và tính thể tích đất đào, đắp. |
| Changes | [Catch Changes](VToolsV4/CatchChanges/README.md) | Phát hiện thay đổi giữa hai trạng thái mô hình. |
| Export | [Export to Excel](VToolsV4/ExportToExcel/README.md) | Xuất bảng thống kê hoặc dữ liệu phần tử sang Excel. |
| Mass | [Mass By Zone](VToolsV4/MassByZone/README.md) | Hỗ trợ bóc tách khối lượng theo khu vực. |
| Shading | [Shaded On Plane](VToolsV4/ShadedOnPlane/README.md) | Tính diện tích bóng đổ trên mặt phẳng ngang. |
| Settings | [Language](docs/LanguageSwitcher/README.md) | Chuyển giữa tiếng Anh và tiếng Việt cho các nhãn đã bản địa hóa trong giao diện. |
| Tools (Debug) | [Tool 1 / Công cụ 1](VToolsV4/Tool1/README.md) | Lệnh mẫu dành cho người phát triển. |

## Nguồn gốc và các mốc phát triển

VTools Core phát triển từ các công cụ Revit tôi viết để tự động hóa việc dựng mô hình và bóc tách khối lượng. Tôi bắt đầu với một macro chỉnh đỉnh tường dưới dầm, rồi viết công cụ tính diện tích cốp pha. [Bài viết về nguồn gốc dự án](https://leuyvo.com/tan-man-ve-doan-duong-cong-viec-da-qua/)

- **2017.** Le Uy Vo Revit Tools được giới thiệu với các chức năng như chỉnh tường dưới dầm, tính cốp pha và xuất bảng thống kê sang Excel. [Bài giới thiệu bộ công cụ](https://leuyvo.com/moi-su-dung-le-uy-vo-revit-tools/)
- **2018.** LUV Revit Tools v2 được giới thiệu với giao diện tiếng Việt và cài đặt qua LUV Manager. [Bài giới thiệu phiên bản 2](https://leuyvo.com/moi-su-dung-luv-revit-tools-version-2/)
- **2021.** Bộ công cụ đổi tên thành VTools. Bản v3.1 được giới thiệu trên Beyond The Model, với các công cụ như tính bóng đổ, dựng cốp pha và tạo tường hoàn thiện theo phòng. [Bài giới thiệu VTools v3.1](https://btm.leuyitc.com/thread/47/vtools-v31---free-tools-for-revit-luv-revit-tools-v31/)
- **2026.** VTools v4 được giới thiệu ngày 12/07, hỗ trợ Revit 2022–2027. [Bài giới thiệu VTools v4](https://leuyvo.com/moi-su-dung-vtools-v4-free-addins-for-revit-2022-2023-2024-2025-2026-2027/)

## Tác giả

Tôi là **Lê Uy Võ**, người khởi xướng VTools Core. Tôi từng làm kỹ sư xây dựng và hiện tập trung vào thiết kế hệ thống và kiến trúc phần mềm. [Trang cá nhân](https://leuyvo.com/about/)

- Email [leuyvo@gmail.com](mailto:leuyvo@gmail.com)
- Website [https://leuyvo.com](https://leuyvo.com)

## Đóng góp

Xem [Hướng dẫn đóng góp](CONTRIBUTING.md) để biết cách gửi góp ý, đề xuất tính năng, báo lỗi hoặc đóng góp mã nguồn.

## Tài liệu phát triển

- [Kiến trúc VTools Core](VToolsV4/ARCHITECTURE.md)
- [Tổ chức mô-đun và chuyển chức năng vào VTools Core](VToolsV4/FEATURE_MIGRATION_PROMPT.md)
- [Hạ tầng dùng chung](VToolsV4/Core/README.md)
- [Adapter Revit API](VToolsV4/Core/Adapters/README.md)
- [Hiển thị tiến độ](VToolsV4/Core/Views/PROGRESS_USAGE.md)
- [Xử lý hình học với SolidManager](VToolsV4/Core/_Class/README.md)
- [Tích hợp SolidManager trong Formwork Manager](VToolsV4/SOLIDMANAGER_INTEGRATION.md)

## Giấy phép

VTools Core dùng **Apache License 2.0**. Khi đóng gói bản phát hành, giữ các tệp `LICENSE`, `NOTICE` và `THIRD-PARTY-NOTICES.txt` trong thư mục `VTools Core` cùng với DLL. [Giấy phép](LICENSE) · [Thông báo của dự án](NOTICE) · [Thông báo bên thứ ba](THIRD-PARTY-NOTICES.txt)

### Dẫn nguồn khi tái sử dụng

Khi phân phối mã hoặc sản phẩm phái sinh, hãy giữ các thông báo và bản sao giấy phép theo điều 4 của [Apache License 2.0](LICENSE).

Nếu tích hợp mã VTools Core vào phần mềm khác, bạn có thể nêu tên chức năng và dẫn nguồn trong mục **Giới thiệu → Thành phần bên thứ ba** hoặc trong phần trợ giúp của chức năng đó. [Dự án VTools Core](https://github.com/leuyvo/vtools-core)

> Chức năng Xuất Excel sử dụng mã từ VTools Core của Lê Uy Võ (Apache-2.0).
