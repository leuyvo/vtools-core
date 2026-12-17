# Tool1

[English](README.en.md)

Tool1 minh họa cách phát triển một lệnh WPF theo mô hình MVVM. Lệnh tính điểm từng hạng mục dựa trên mức ưu tiên, rủi ro và công sức cần bỏ ra, rồi hiển thị tiến độ và kết quả. Kết quả kèm tên mô hình và phiên bản Revit mà lệnh đọc qua adapter.

## Chạy mẫu

1. Biên dịch với cấu hình Debug tương ứng với bản Revit đang dùng, ví dụ `Debug2025`.
2. Mở một mô hình rồi vào **VTools Core → Tools → Tool 1 / Công cụ 1**.
3. Nhập từng hạng mục trên một dòng, ví dụ `Item A | priority=high | risk=high | effort=2`, rồi chạy.

Hạng mục trong ví dụ được 8 điểm và cần phê duyệt theo quy tắc mẫu. Các mức `high`, `medium` và `low` tương ứng với 3, 2 và 1 điểm. Nhập `effort` dưới dạng số nguyên từ 1 đến 5.

Để lần theo luồng xử lý, xem [Tool1Command](../Commands/Tool1Command.cs), [Tool1ViewModel](ViewModels/Tool1ViewModel.cs) và [quy tắc tính điểm](Models/Tool1Model.cs).
