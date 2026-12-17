---
name: localize-wpf-views
description: Rà soát và bản địa hóa chuỗi hiển thị trong WPF XAML và code-behind của VTools Core. Dùng khi cần tìm nhãn, tooltip, tiêu đề, nút hoặc thông báo giao diện chưa hỗ trợ tiếng Anh và tiếng Việt.
---

# Đa ngôn ngữ cho giao diện WPF

## Rà soát phạm vi được giao

- Đọc các tệp `.xaml` và `.xaml.cs` trong phạm vi yêu cầu. Tìm văn bản trực tiếp trong `Text`, `Content`, `Header`, `Title`, `ToolTip`, inline như `Run` và thuộc tính trợ năng. Xem cả tiền tố và hậu tố bằng chữ trong `StringFormat`, cùng nội dung hộp thoại tạo trong code-behind.
- Với dữ liệu hiển thị qua binding, lần theo nguồn khi cần để biết chuỗi đến từ tài nguyên, ViewModel, ứng dụng chủ hay dữ liệu dự án. Giữ nguyên tên do người dùng đặt, ID Revit, đơn vị đo và giá trị kỹ thuật. Nếu nguồn của chuỗi giao diện nằm ngoài phạm vi sửa, ghi rõ vị trí còn sót.
- Kiểm tra các khóa đang được view sử dụng và tìm khóa hiện có cùng nghĩa trước khi thêm bản dịch. Dùng tiền tố của tính năng cho các khóa riêng.

## Áp dụng tài nguyên của VTools Core

- Với XAML, dùng `{core:Localize Key}` từ namespace `clr-namespace:VToolsV4.Core`. Binding do [LocalizeExtension.cs](../../../../VToolsV4/Core/LocalizeExtension.cs) tạo sẽ cập nhật chuỗi khi [LocalizationManager.cs](../../../../VToolsV4/Core/LocalizationManager.cs) đổi ngôn ngữ.
- Với thông báo được tạo trong C#, dùng `LocalizationManager.Instance.GetString(key)` hoặc truyền đối số định dạng qua `GetString(key, args)`. Giữ cả câu trong tài nguyên khi trật tự từ có thể thay đổi theo ngôn ngữ và dùng cùng chỉ số đối số trong hai bản dịch.
- Đặt chuỗi mặc định tiếng Anh trong [Strings.resx](../../../../VToolsV4/Resources/Strings.resx) và chuỗi tiếng Việt trong [Strings.vi.resx](../../../../VToolsV4/Resources/Strings.vi.resx). Trong XAML, với nhãn và giá trị có cùng thứ tự ở hai ngôn ngữ, có thể dùng hai `Run` để nhãn đổi ngôn ngữ và giá trị tiếp tục nhận cập nhật qua binding. Ví dụ `Formwork_ErrorCountLabel` giữ dấu hai chấm và khoảng trắng cuối bằng `xml:space="preserve"`. [FormworkManagerView.xaml](../../../../VToolsV4/FormworkManager/Views/FormworkManagerView.xaml)
- Giữ command và binding hiện có. Khi bản dịch dài hơn dễ bị cắt trong nút có chiều rộng cố định, cân nhắc dùng `MinWidth` để nút tự giãn.

## Kiểm tra thay đổi

- Đọc lại diff và quét lại các chuỗi ghi cứng trong phạm vi. Kiểm tra XAML và RESX hợp lệ, mỗi khóa của view có đúng một giá trị không rỗng trong từng RESX, và các chuỗi định dạng dùng đủ đối số.
- Khi có thể build, chọn cấu hình Revit đã có dependency. Kiểm tra tài nguyên đã biên dịch bằng cách so sánh chuỗi đọc được với giá trị trong từng RESX để phát hiện trường hợp bản Việt rơi về tiếng Anh. Nếu build tự tạo thay đổi trong `Strings.Designer.cs`, kiểm tra diff và chỉ giữ thay đổi có liên quan đến cách mã gọi tài nguyên.
- Khi có phiên Revit phù hợp và việc chạy đã được cho phép, đổi Anh–Việt khi view đang mở để kiểm tra nhãn, tooltip, bố cục và giá trị động. Nêu rõ đã kiểm tra tài nguyên, build hay giao diện trong Revit.
