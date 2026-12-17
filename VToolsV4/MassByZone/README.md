# Mass By Zone

[English](README.en.md)

Chia hình học của cấu kiện trong mô hình Revit liên kết theo các vùng Mass để bóc tách khối lượng theo khu vực.

Mở **VTools Core → Mass → Mass By Zone** trong Revit.

## Cách dùng

Chọn các khối Mass làm ranh giới khu vực, chọn một hoặc nhiều mô hình Revit liên kết, rồi chọn các cấu kiện cần chia.

## Kết quả

Lệnh tạo `DirectShape` cho từng phần giao giữa cấu kiện và vùng Mass, kèm tên vùng, diện tích và thể tích. Khi đối chiếu khối lượng, hãy kiểm tra cách tính đối với cấu kiện đứng và các vùng chồng lấn.

[Xem mã xử lý](Infrastructure/MassByZoneRevitGateway.cs).
