# Shaded On Plane

[English](README.en.md)

Dựng bóng đổ của các phần tử lên mặt phẳng ngang để xem phạm vi và đo diện tích bóng đổ.

Mở **VTools Core → Shading → Shaded On Plane** trong Revit.

## Cách dùng

Mở khung nhìn 3D đã thiết lập vị trí mặt trời. Chọn cao độ (Level) làm mặt phẳng chiếu, rồi chọn các phần tử trong mô hình hiện tại hoặc mô hình Revit liên kết.

## Kết quả

Lệnh tạo `DirectShape` biểu diễn vùng bóng đổ theo vị trí mặt trời của khung nhìn, rồi ghi diện tích vào tham số `LUV.Shading_Area`.

[Xem mã xử lý](Infrastructure/RevitShadedOnPlaneGateway.cs).
