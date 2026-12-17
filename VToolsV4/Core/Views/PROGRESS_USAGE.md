# Hiển thị tiến độ

[English](PROGRESS_USAGE.en.md)

[ProgressView](ProgressView.xaml.cs) hiển thị trạng thái của [ProgressViewModel](../ViewModels/ProgressViewModel.cs). Dùng `IsIndeterminate` khi chưa biết tổng khối lượng công việc. Khi xác định được tỷ lệ hoàn thành, gọi `UpdateProgress`. Bật `CanCancel` để người dùng có thể yêu cầu hủy. Tác vụ kiểm tra `IsCancelled` ở những thời điểm có thể dừng, chẳng hạn giữa hai lô phần tử.

```csharp
var progress = new ProgressViewModel
{
    Title = LocalizationManager.Instance.GetString("Progress_Title"),
    IsIndeterminate = false,
    CanCancel = true
};

var window = new ProgressView(progress);
window.Show();

try
{
    await RunWorkAsync(progress);
}
finally
{
    window.Close();
}
```

Tạo và đóng cửa sổ trên luồng giao diện. Thực hiện các thao tác với Revit API trong callback của `IRevitContext.Executor`. Nếu tác vụ báo tiến độ từ luồng nền, dùng dispatcher để cập nhật binding trên luồng giao diện. Trên Revit 2022, `ProgressView.Show()` dùng cửa sổ WinForms nội bộ để tiến độ tiếp tục hiển thị trong lúc xử lý.

Tiêu đề mặc định và nút hủy có bản dịch Anh–Việt, kể cả trong cửa sổ WinForms của Revit 2022. Nếu truyền tiêu đề hoặc thông báo riêng từ tác vụ, hãy lấy chuỗi từ tài nguyên theo ngôn ngữ hiện tại trước khi gán. [Hướng dẫn bản địa hóa](../README.md#bản-địa-hóa-wpf)

[Tool1](../../Tool1/ViewModels/Tool1ViewModel.cs) minh họa cách báo tiến độ sau mỗi bước và xử lý yêu cầu hủy giữa các bước.
