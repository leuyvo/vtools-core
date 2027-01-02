# Formwork Manager

[English](README.en.md)

Phân tích diện tích cốp pha và thể tích cấu kiện trong mô hình hiện tại, có xét diện tích tiếp xúc với cấu kiện lân cận.

Trong tab **VTools Core**, mở **Formwork → Calculate Formwork**. Với giao diện tiếng Việt, chọn **Cốp pha → Tính toán Cốp pha**.

## Cách dùng

Bấm **Lấy lựa chọn** để lấy cấu kiện từ Revit. Chọn **Danh mục** và **Vật liệu** nếu cần, rồi bấm **Phân tích lựa chọn**. Kiểm tra ba cột diện tích trước khi bấm **Lưu vào tham số**. Mở **Báo cáo** để xem nhật ký hoặc chọn tham số tên cấu kiện. Khi bổ sung cấu kiện hoặc đổi thiết lập phân tích, hãy phân tích lại trước khi lưu.

## Kết quả

Báo cáo hiển thị diện tích cốp pha ban đầu, diện tích tiếp xúc và diện tích còn lại sau khi trừ phần tiếp xúc. Khi lưu, lệnh ghi kết quả vào các tham số dùng chung (Shared Parameters) `LUV.FM.*` của phần tử.

[Xem mã xử lý](Infrastructure/FormworkRevitGateway.cs).
