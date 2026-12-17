# Create Tiles

[English](README.en.md)

Bố trí gạch lát hoặc ốp trong Revit. Lệnh xác định viên nguyên và viên phải cắt dựa trên viên gạch định vị và hình dạng của vùng cần lát hoặc ốp.

Mở **VTools Core → Tiles → Create Tiles** trong Revit.

## Cách dùng

Nạp một family thuộc nhóm **Generic Model** có các tham số kiểu `Width`, `Height`, `Thickness` và `Joint Width`. Chọn family và kiểu gạch để đặt viên gạch định vị theo phòng (Room) hoặc sàn (Floor). Sau đó chọn các viên gạch định vị và chạy lệnh tạo gạch.

## Kết quả

Lệnh tạo từng viên gạch dưới dạng `DirectShape`, ghi diện tích, kích thước và thông tin viên nguyên hay viên cắt, rồi hiển thị báo cáo.

Để dùng nút **Nạp mẫu** (**Load Sample**), hãy đặt tệp `Tile_Sample.rfa` tương thích với bản Revit đang chạy vào `%APPDATA%\Autodesk\Revit\Addins\<năm>\VTools Core\Content\CreateTiles\`. Bạn cũng có thể chọn một family tương thích đã nạp trong mô hình.

[Xem mã xử lý](Infrastructure/RevitCreateTilesGateway.cs).
