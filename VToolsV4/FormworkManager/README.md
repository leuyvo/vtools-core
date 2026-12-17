# Formwork Manager

[English](README.en.md)

Phân tích diện tích cốp pha và thể tích cấu kiện trong mô hình hiện tại, có xét diện tích tiếp xúc với cấu kiện lân cận.

Trong tab **VTools Core**, mở **Formwork → Calculate Formwork**. Với giao diện tiếng Việt, chọn **Cốp pha → Tính toán Cốp pha**.

## Cách dùng

Dùng các phần tử đang được chọn, chọn nhóm đối tượng (Category) và bộ lọc phù hợp, rồi bấm **Analyze Selection**. Xem kết quả từng cấu kiện trước khi bấm **Save To Parameters**. Hai nút này có nhãn tương ứng là **Phân tích lựa chọn** và **Lưu Vào Parameter** trong giao diện tiếng Việt.

## Kết quả

Báo cáo hiển thị diện tích cốp pha ban đầu, diện tích tiếp xúc và diện tích còn lại sau khi trừ phần tiếp xúc. Khi lưu, lệnh ghi kết quả vào các tham số dùng chung (Shared Parameters) `LUV.FM.*` của phần tử.

[Xem mã xử lý](Infrastructure/FormworkRevitGateway.cs).
