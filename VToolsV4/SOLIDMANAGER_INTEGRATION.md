# SolidManager trong Formwork Manager

[English](SOLIDMANAGER_INTEGRATION.en.md)

[SolidManager](Core/_Class/README.md) trích xuất các khối hình học (`Solid`) từ phần tử Revit, kể cả khi chúng nằm trong các `GeometryInstance` lồng nhau. Lớp này cũng cung cấp các thao tác trên mặt và các phép Boolean. Các phép đo dùng đơn vị nội bộ của Revit. Dùng `UnitUtils` để đổi sang mét vuông hoặc mét khối trước khi hiển thị kết quả.

[FormworkRevitGateway](FormworkManager/Infrastructure/FormworkRevitGateway.cs) xử lý quy trình từ phân tích cấu kiện đến ghi tham số. Gateway xác định các mặt cần tính cốp pha, tìm cấu kiện có khả năng tiếp xúc và tính diện tích theo từng nhóm cấu kiện. Trước khi ghi tham số, hãy xem báo cáo phân tích để phát hiện khối hình học không hợp lệ hoặc trường hợp Revit không thực hiện được phép Boolean.

Xem [hướng dẫn Formwork Manager](FormworkManager/README.md) để biết đầu vào và kết quả của lệnh.
