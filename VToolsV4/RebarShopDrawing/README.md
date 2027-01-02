# Rebar Shop Drawing

Hai công cụ trong panel **Rebar** của VTools Core hỗ trợ tạo chi tiết cốt thép trên view và tạo ảnh PNG cho bảng thống kê.

## Rebar Shape

1. Bấm mũi tên dưới **Rebar Shape** và chọn **Shape Options** để chọn Line Style, đơn vị, kiểu chữ và kiểu tag.
2. Bật các tùy chọn ghi kích thước, tạo tag, Group hoặc thay thế hình cũ nếu cần.
3. Nhấn **Đặt hình**, chọn thanh Rebar và điểm đặt trong view. Lặp lại hoặc nhấn Esc để kết thúc.
4. Bấm phần chính của **Rebar Shape** để dùng lại công cụ. Khi bật **1 Click** và cấu hình hợp lệ, lệnh chuyển ngay sang bước chọn thép. Trong các trường hợp còn lại, lệnh mở cửa sổ thiết lập.

Mỗi lần tạo thành công là một bước Undo. Nếu chọn thay thế hình cũ, công cụ nhận diện hình được tạo cho cùng Rebar trong view hiện tại, kể cả Detail Group V2 theo tên quy ước.

## Rebar Image

Mở [hướng dẫn Rebar Image](Help/index.html) hoặc bấm **Hướng dẫn** trong cửa sổ công cụ để xem thao tác và cách đọc kích thước trên ảnh.

1. Chọn Rebar trực tiếp, chọn cấu kiện Host hoặc chọn các category Host trong danh sách rồi tải danh sách.
2. Mở **Cài đặt ảnh** để chọn đơn vị, kích thước ảnh tối đa, cỡ chữ và độ dày nét. Trên bảng thép, mở **Cột tham số** để tìm và chọn nhiều tham số, rồi bấm **Áp dụng**. Mỗi tham số thành một cột ở cuối bảng. Ô có dấu **—** khi thanh chưa có giá trị cho tham số đó.
3. Với dự án cục bộ, ảnh mặc định nằm trong `Project Content/Rebar Images/<tên RVT không có đuôi>` cạnh dự án. Dùng **Duyệt** để chọn thư mục cũ nếu cần dùng lại PNG.
4. Nhấn **Tạo PNG** để sinh file `<ElementId>.png`. Chọn dòng để xem ảnh, dùng các nút thu phóng hoặc **Mở PNG** để xem trong Paint. Bấm **Ẩn xem trước PNG** để dùng toàn bộ chiều rộng cho bảng.
5. Nhấn **Gán ảnh** để import ảnh và gán vào parameter Image của Rebar.
6. Dùng **Tải lại** và chọn thư mục ảnh khi cần cập nhật những Rebar đã có ảnh.

Khi tắt ghi đè, công cụ sử dụng file PNG đã có cho Rebar chưa gán ảnh. Khi bật ghi đè hoặc tải lại, công cụ tạo ImageType mới trong transaction của Rebar đích để bảo toàn các tham chiếu ảnh cũ. Mỗi lô Apply/Reload thành công được gom thành một bước Undo. Kết quả PNG nằm trên hệ thống file.

Khi tạo ảnh lỗi, chọn dòng hoặc trỏ chuột vào dòng để đọc chi tiết. Làm mới cùng đường dẫn giữ lỗi tạo ảnh. Chọn **Chỉ xử lý dòng lỗi đang hiện** để lọc và chạy lại các dòng lỗi khớp ô tìm kiếm. Khi tắt lựa chọn này, thao tác áp dụng cho cả danh sách. Nếu lần tạo trước thất bại khi đã có tệp cũ, bật **Ghi đè** và tạo lại trước khi gán.

## Nhật ký

Chọn **Open Log** trong cửa sổ Rebar Shape hoặc Rebar Image để xem nhật ký chung của hai lệnh. Nhật ký ghi kết quả đặt hình theo mã thanh thép, số thanh đã nạp và tổng kết các lô tạo, gán hoặc tải lại ảnh. Khi có lỗi, nhật ký ghi mã thanh thép nếu xác định được.

Nhật ký được lưu theo ngày tại `%APPDATA%\Autodesk\Revit\Addins\<năm>\VTools Core\Content\Logs\RebarShopDrawing`.

## Hình học và cấu hình

- Hai công cụ dùng chung snapshot tim thép, đoạn, hook và quy tắc làm tròn. Thanh đại diện là thanh có mặt đầu tiên trong set. Kích thước thay đổi được thể hiện theo Min–Max.
- Cấu hình JSON được lưu theo phiên bản Revit qua `FolderConstants`. Cấu hình XML V2 cần nhập lại qua giao diện.
- Xử lý Rebar đồng phẳng theo phạm vi mô tả tại [kế hoạch migration](MIGRATION_PLAN.md). Các trường hợp thiếu kích thước đáng tin cậy hoặc hình học không hỗ trợ sẽ báo lỗi theo Rebar.
- Rebar Image còn hỗ trợ thép xoắn trụ, móc xoay đồng phẳng và một số thanh FreeForm có hình học phức tạp. Xem [quy ước kích thước và các ca NK_XL1, VV994](REBAR_IMAGE_CASES.md).

## Kiểm tra triển khai

Mã nguồn đã được build trên các cấu hình Debug2022, Debug2023, Debug2024, Debug2025, Debug2026 và Debug2027. Trạng thái chạy thực tế và các tình huống kiểm tra trong Revit được ghi ở cuối kế hoạch migration.
