# Hạ tầng dùng chung

[English](README.en.md)

| Thành phần | Trách nhiệm |
| --- | --- |
| [BaseCommand](BaseCommand.cs) | Nhận `UIApplication`, tạo `RevitContext` và mở cửa sổ của lệnh. |
| [IRevitContext](IRevitContext.cs) | Cung cấp executor, adapter và các thao tác chung với phiên Revit. |
| [IRevitExecutor](IRevitExecutor.cs) và [RevitExternalEventRunner](RevitExternalEventRunner.cs) | Chạy callback trong `ExternalEvent` của Revit và trả kết quả cho tác vụ đang chờ. |
| [Adapters](Adapters/README.md) | Cung cấp giao diện chung để xử lý khác biệt API giữa các bản Revit. |
| [ViewModels](ViewModels) và [ProgressView](Views/PROGRESS_USAGE.md) | Hỗ trợ liên kết dữ liệu, xử lý lệnh WPF và hiển thị tiến độ. |
| [LocalizationManager](LocalizationManager.cs) và [LocalizeExtension](LocalizeExtension.cs) | Đọc tài nguyên tiếng Anh và tiếng Việt, rồi cập nhật chuỗi hiển thị qua binding. |
| [Logging](Logging) | Ghi nhật ký theo bản Revit và cung cấp dữ liệu cho báo cáo. |
| [SolidManager](_Class/README.md) | Trích xuất và xử lý các khối hình học (`Solid`) của Revit. |

Dùng `context.Executor.RunAsync(...)` để gọi Revit API từ cửa sổ modeless. Thực hiện các thao tác với `Document` hoặc `Element` trong callback, rồi trả về dữ liệu mà giao diện cần. Cơ chế cũ `RevitHandler` chạy qua sự kiện `Idling`.

## Bản địa hóa WPF

Trong XAML, khai báo `xmlns:core="clr-namespace:VToolsV4.Core"` và dùng `{core:Localize Key}` để nhãn cập nhật theo ngôn ngữ hiện tại. Với nhãn đi kèm số đếm hoặc giá trị đo, có thể dùng hai `Run` để nhãn và giá trị cập nhật qua các binding riêng. [Ví dụ trong Create Tiles](../CreateTiles/Views/CreateTilesView.xaml)

Trong code-behind, dùng `LocalizationManager.Instance.GetString(key, args)` để lấy chuỗi theo ngôn ngữ lúc tạo thông báo. Tái sử dụng khóa cùng nghĩa khi có thể. Thêm khóa mới vào cả hai tệp tài nguyên và dùng cùng chỉ số đối số ở hai bản dịch. [Tài nguyên tiếng Anh mặc định](../Resources/Strings.resx) · [Tài nguyên tiếng Việt](../Resources/Strings.vi.resx)

Đợt rà soát 16 view đã build thành công với `Debug2022` và `Debug2025`. Cả 286 khóa được kiểm tra đều khớp giữa tài nguyên đã biên dịch của `Debug2025` và hai tệp `.resx`. Việc đổi ngôn ngữ và bố cục khi mở cửa sổ trong Revit chưa được kiểm tra. [Hướng dẫn rà soát](../../docs/ai/skills/localize-wpf-views/SKILL.md) · [Phạm vi bản dịch](../../docs/LanguageSwitcher/README.md#phạm-vi-bản-dịch)
