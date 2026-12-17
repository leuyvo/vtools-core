# Excavation

[English](README.en.md)

Tính thể tích đất đào hoặc đắp và dựng các khối tương ứng theo bề mặt địa hình và phạm vi thi công.

Mở **VTools Core → Excavation → Excavation** trong Revit.

## Cách dùng

Chọn địa hình hoặc phần tử có mặt trên phù hợp để làm nguồn. Chọn các khối xác định phạm vi thi công, loại khối cần tạo và các tùy chọn tính toán.

## Kết quả

Lệnh tạo `DirectShape` từ phần giao giữa khối phạm vi thi công và khối nội suy theo bề mặt địa hình. Báo cáo hiển thị thể tích đào hoặc đắp và cho phép định vị các khối kết quả trong mô hình.

[Xem mã xử lý](Infrastructure/RevitExcavationGateway.cs).
