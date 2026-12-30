# Kế hoạch thiết kế VTools Core

[Mở bộ xem trước](preview.html) và chọn lệnh bên trái. Thanh điều hướng và phần prompt Stitch thuộc bộ xem trước. Các thao tác Revit là minh họa với dữ liệu giả lập.

## Phạm vi và hướng thiết kế

Đối chiếu [ribbon](../../VToolsV4/Application.cs), các View XAML và hướng dẫn của từng công cụ. Có 15 công cụ nghiệp vụ, Language và Tool 1 ở bản Debug. Rebar Shape có hai lệnh. Rebar Image và hộp chọn cột của nó nằm ngoài phạm vi.

Ưu tiên thao tác trong Revit. Bảng rộng dành cho dữ liệu nhiều dòng, hộp nhỏ cho phản hồi ngắn, đặt nhanh trực tiếp trên view. Hình minh họa và các cột dự kiến là đề xuất giao diện. Khi triển khai cần đối chiếu khả năng lấy dữ liệu trước khi chạy với ViewModel.

```
Chọn theo lô   [Nguồn • Chọn • Lấy lựa chọn]
               [Cấu hình | Bảng phần tử / báo cáo]
               [Phản hồi             Đóng • Chạy]

Đặt nhanh      [View Revit + hình tại con trỏ]
               [Nhắc chọn điểm • Esc]

Thông báo      [Ngôn ngữ mới • Phạm vi hiệu lực]
               [                            Đóng]
```

## Trình tự triển khai đề xuất

1. Dựng mẫu Copy Parameter và Calculate Formwork để chốt cách chọn nguồn, phân biệt phân tích và ghi dữ liệu. Dùng style có khóa riêng kế thừa [Styles.xaml](../../VToolsV4/Resources/Styles.xaml). Segoe UI 14, tiêu đề 18, khoảng cách 4/8/16 DIP. Nền #F5F5F5, bảng #FFFFFF, chữ #212121, dòng chọn #FFECB3, nút chính #FFC107, focus #173B51.
2. Áp dụng bảng chọn cho Property Selection, Grid Get, Offset Wall và Wall Finishing By Room. Giữ tiêu đề cột khi cuộn, căn phải số, ghi đơn vị ở đầu cột. Khi danh sách rỗng, đưa hành động lấy nguồn vào vùng bảng. Khi lỗi, nêu ID, nguyên nhân và thao tác khắc phục.
3. Xử lý Section for Beam, Rebar Shape, Modelling Formwork, Create Tiles, Excavation, Mass By Zone và Shaded On Plane theo các quyết định bên dưới. Giữ luồng chọn trong Revit, phục hồi focus khi trở lại cửa sổ. Dùng ProgressView khi lệnh có hỗ trợ tiến độ và hủy.
4. Hoàn thiện Catch Changes, Export to Excel, Language và Tool 1. Dùng tài nguyên VI/EN, giữ nguyên tên model. Khi triển khai, rà soát Tab, focus, nhãn đọc màn hình, DPI 100–200%, nhãn dài và khả năng cuộn ở 1366 × 768. Kiểm tra lần lượt trạng thái rỗng, đủ dữ liệu, đang chạy, lỗi một phần và kết thúc.

## Quyết định cho từng lệnh

| Lệnh | Nội dung cần duyệt |
|---|---|
| [Copy Parameter](preview.html#CopyParameter) | Kiểm tra chiều sao chép và khả năng ghi của từng đích trước khi chạy. |
| [Property Selection](preview.html#PropertySelection) | Hiển thị số phần tử khớp ngay khi đổi nhóm giá trị. Giữ bộ lọc khi định vị trong Revit. |
| [Grid Get](preview.html#GridGet) | Đặt ngưỡng cạnh hai nhóm trục. Cho phép định vị dòng vượt ngưỡng để kiểm tra. |
| [Offset Wall](preview.html#OffsetWall) | Tách giá trị bù thêm khỏi offset đỉnh. Hiện nguồn và chế độ áp dụng trước khi cập nhật. |
| [Wall Finishing By Room](preview.html#WallFinishingByRoom) | Đặt kiểu nối và chiều cao cạnh danh sách phòng. Hiện lý do với phòng hở biên. |
| [Section for Beam](preview.html#BeamViewSection) | Cho phép cấu hình riêng hai hướng và xem tên phát sinh từ mẫu để nhận ra tên trùng. |
| [Rebar Shape](preview.html#RebarShape) | Minh họa thao tác trong view khi có cấu hình đặt nhanh. Khi cần cấu hình, mở Tùy chọn hình dạng. |
| [Rebar Shape Options](preview.html#RebarShapeOptions) | Đặt lựa chọn kiểu cạnh từng tùy chọn tự động. Hiển thị rõ trạng thái thay thế khi đặt. |
| [Calculate Formwork](preview.html#FormworkManager) | Tách phân tích và ghi tham số. Đổi bộ lọc sẽ yêu cầu phân tích lại trước khi lưu. |
| [Modelling Formwork](preview.html#ModellingFormwork) | Gắn ID với file nguồn để phân biệt cấu kiện liên kết và tấm tạo ra trong mô hình chính. |
| [Create Tiles](preview.html#CreateTiles) | Tách thao tác đặt viên gốc và lát hàng loạt. Đánh dấu phòng thiếu viên định vị. |
| [Excavation](preview.html#Excavation) | Giữ thể tích đào và đắp ở hai cột độc lập. Cho phép truy về vùng và địa hình nguồn. |
| [Catch Changes](preview.html#CatchChanges) | Đối chiếu theo UniqueId. Với phần tử đã xóa, chuyển thao tác định vị sang vị trí cũ. |
| [Export to Excel](preview.html#ExportToExcel) | Tách hai tab Từ bảng thống kê và Từ phần tử. Chỉ cho sắp cột với nguồn phần tử. |
| [Mass By Zone](preview.html#MassByZone) | Hiện đồng thời danh sách Mass và nguồn liên kết. Phân biệt ID trùng giữa các file. |
| [Shaded On Plane](preview.html#ShadedOnPlane) | Hiển thị ngữ cảnh mặt trời của view 3D và mặt phẳng nhận bóng. Báo khi view không phù hợp. |
| [Language](preview.html#LanguageSwitcher) | Các cửa sổ hỗ trợ đa ngôn ngữ sẽ dùng tiếng Việt trong phiên này. Nhấn lại Language để chuyển sang tiếng Anh. |
| [Tool 1 · Debug](preview.html#Tool1) | Hiển thị mỗi mục trên một dòng nhập, tiến độ và kết quả chấm điểm. Chỉ có trong Debug. |
