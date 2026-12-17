# Offset Wall

[English](README.en.md)

Điều chỉnh đỉnh tường theo sàn hoặc dầm kết cấu giao với tường, phục vụ việc phối hợp mô hình kiến trúc và kết cấu.

Mở **VTools Core → Wall → Offset Wall** trong Revit.

## Cách dùng

Chọn tường cần xử lý và xác định phạm vi tìm cấu kiện tham chiếu trong khung nhìn hoặc mô hình Revit liên kết. Chọn chế độ xử lý và nhập độ lệch bổ sung nếu cần.

## Kết quả

Lệnh cập nhật độ lệch đỉnh tường (Top Offset) và có thể chỉnh biên dạng tường, tùy chế độ. Báo cáo liệt kê các trường hợp lệnh không tìm được giao điểm hoặc Revit không thể cập nhật tường.

[Xem mã xử lý](Infrastructure/RevitOffsetWallGateway.cs).
