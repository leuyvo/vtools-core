# Export to Excel

[English](README.en.md)

Xuất bảng thống kê (Schedule) hoặc giá trị tham số của các phần tử Revit ra tệp Excel `.xlsx`.

Mở **VTools Core → Export → Export to Excel** trong Revit.

## Cách dùng

Để xuất bảng thống kê, chọn bảng trong tab **Từ bảng thống kê** (**From Schedules**). Để xuất dữ liệu theo phần tử, mở tab **Từ phần tử** (**From Elements**), chọn phần tử và tham số cần xuất rồi sắp xếp lại các cột. Chọn nơi lưu tệp Excel.

## Kết quả

Tệp Excel chứa các hàng của bảng thống kê hoặc giá trị tham số của những phần tử đã chọn.

[Xem mã xử lý](Infrastructure/ExportToExcelRevitGateway.cs).
