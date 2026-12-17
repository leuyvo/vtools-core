# Modelling Formwork

[English](README.en.md)

Dựng mô hình cốp pha dựa trên các mặt của cấu kiện kết cấu trong mô hình Revit liên kết.

Trong tab **VTools Core**, chọn **Modelling Formwork** trong nhóm **Formwork** hoặc **Cốp pha**, tùy ngôn ngữ hiển thị.

## Cách dùng

Chọn cấu kiện trong mô hình liên kết. Đặt độ dày cốp pha, chọn cách tách tấm và chỉ định các tham số cần sao chép sang phần tử kết quả.

## Kết quả

Lệnh tạo các phần tử `DirectShape` trong mô hình hiện tại theo vị trí của cấu kiện trong mô hình liên kết. Bạn có thể xem diện tích và các trường hợp xử lý lỗi trong báo cáo, rồi xuất báo cáo khi cần.

[Xem mã xử lý](Infrastructure/RevitModellingFormworkGateway.cs).
