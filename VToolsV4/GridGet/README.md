# Grid Get

[English](README.en.md)

Xác định vị trí các phần tử so với lưới trục và ghi mô tả vị trí vào tham số dùng chung `LUV.Grid_Location`.

Mở **VTools Core → Grid → Grid Get** trong Revit.

## Cách dùng

Kiểm tra các trục trong danh sách, lấy các phần tử đang được chọn và đặt ngưỡng khoảng cách trước khi chạy lệnh.

## Kết quả

Lệnh chia các trục thẳng thành hai nhóm theo hướng và tính khoảng cách trên mặt phẳng XY. Từ báo cáo, bạn có thể định vị phần tử trong mô hình để kiểm tra kết quả.

[Xem mã xử lý](Infrastructure/RevitGridGetGateway.cs).
