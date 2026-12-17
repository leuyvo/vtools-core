# Adapter Revit API

[English](README.en.md)

Giao diện [IRevitApiAdapter](IRevitApiAdapter.cs) định nghĩa các thao tác dùng chung như đọc thông tin tài liệu, đọc tham số, đo diện tích và gán tham số dùng chung (Shared Parameter). Lớp [RevitApiAdapterBase](RevitApiAdapterBase.cs) triển khai phần xử lý chung. [RevitApiAdapterFactory](RevitApiAdapterFactory.cs) chọn adapter theo bản Revit đang chạy. Gateway lấy adapter qua `IRevitContext.Api`.

Ví dụ đọc tiêu đề tài liệu từ cửa sổ modeless:

```csharp
string title = await context.Executor.RunAsync(app =>
{
    var document = app.ActiveUIDocument?.Document;
    if (document is null)
    {
        return string.Empty;
    }

    var info = context.Api.GetDocumentInfo(document);
    return info.TryGetValue("Title", out var value) ? value : string.Empty;
});
```

Xử lý các điểm khác nhau giữa các phiên bản API trong adapter, lớp tương thích hoặc nhánh biên dịch có điều kiện. Khi thêm một bản Revit, cập nhật bộ chọn adapter, cấu hình solution và các điều kiện chọn nền tảng .NET cùng bộ thư viện Revit API trong [tệp dự án](../../VToolsV4.csproj).

[Tool1](../../Tool1/README.md) minh họa cách dùng adapter trong một lệnh mẫu.
