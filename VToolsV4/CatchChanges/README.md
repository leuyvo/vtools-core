# Catch Changes

[English](README.en.md)

So sánh trạng thái mô hình Revit tại hai thời điểm để nhận diện phần tử được thêm, xóa hoặc thay đổi.

Mở **VTools Core → Changes → Catch Changes** trong Revit.

## Cách dùng

Lưu một bản ghi trạng thái mô hình (snapshot) làm mốc. Khi cần kiểm tra thay đổi, mở mô hình cần đối chiếu và nạp lại bản ghi. Lệnh dùng `UniqueId` để đối chiếu các phần tử và so sánh dữ liệu đã lưu với dữ liệu hiện tại.

## Kết quả

Bạn có thể xem danh sách thay đổi, tạo khung nhìn 3D tô màu theo loại thay đổi và xuất báo cáo Excel. Lệnh phát hiện thay đổi dựa trên các phần tử và dữ liệu thuộc phạm vi đã ghi lại.

[Xem mã xử lý](Infrastructure/RevitCatchChangesGateway.cs).
