# Copy Parameter

[English](README.en.md)

Sao chép hàng loạt giá trị từ tham số nguồn sang tham số đích trên các phần tử đã chọn trong Revit. Công cụ giúp đồng bộ dữ liệu trước khi lập bảng thống kê (Schedule) hoặc xuất báo cáo.

Mở **VTools Core → Parameters → Copy Parameter** trong Revit.

## Cách dùng

Dùng các phần tử đang được chọn hoặc chọn trực tiếp trong mô hình. Thêm các cặp tham số nguồn và đích, rồi bấm **Kiểm tra đích**. Xem số đích ghi được trên tổng số phần tử cho từng cặp trước khi bấm **Sao chép**.

## Kết quả

Lệnh ghi giá trị vào tham số đích và hiển thị kết quả. Tham số đích phải cho phép ghi và tương thích với tham số nguồn về kiểu lưu trữ cũng như đơn vị hoặc loại đại lượng, tùy trường hợp.

[Xem mã xử lý](Infrastructure/RevitCopyParameterGateway.cs).
