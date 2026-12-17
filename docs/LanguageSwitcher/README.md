# Language

[English](README.en.md)

Lệnh chuyển giữa tiếng Anh và tiếng Việt cho những giao diện có bản dịch trong phiên Revit hiện tại. Sau khi chuyển, hộp thoại xác nhận sẽ hiển thị ngôn ngữ vừa chọn. Nhãn trên ribbon được thiết lập khi add-in khởi động.

Mở **VTools Core → Settings → Language**. Bấm lại để chuyển sang ngôn ngữ còn lại.

## Phạm vi bản dịch

Tiêu đề cửa sổ, nhãn trường, nút, tab và tiêu đề cột trong 16 WPF view dùng tài nguyên Anh–Việt. Các nhãn liên kết với tài nguyên cập nhật khi đổi ngôn ngữ, kể cả nhãn đi kèm số đếm và giá trị đo. Tên phần tử, tên tham số và các giá trị lấy từ mô hình tiếp tục hiển thị theo dữ liệu Revit.

Một số nội dung do tính năng tạo vẫn có thể hiển thị bằng tiếng Anh, gồm thông báo trạng thái, nội dung báo cáo, tùy chọn tính toán và áp dụng của Offset Wall, và mô tả phạm vi lọc của Property Selection.

[Mã lệnh](../../VToolsV4/Commands/LanguageSwitcherCommand.cs) · [Hướng dẫn bản địa hóa WPF](../../VToolsV4/Core/README.md#bản-địa-hóa-wpf)
