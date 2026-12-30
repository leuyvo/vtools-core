# Rebar Image – khảo sát đường tim trong Revit 2027

**Kết quả trên mô hình thử nghiệm** — Bản sửa tạo được 165/165 PNG, tăng từ 154/165. Tất cả 154 ảnh đã tạo được trước đây trùng SHA-256 theo từng Element ID. 11 ảnh mới có bốn nội dung khác nhau, minh họa bên dưới.

## Mẫu và cách đo

Ngày 30/12/2026, dự án `2027_VV994-iDECO-DD-BR_SB-DR-CAU_TAO_TRU_T1_T8.rvt`. Element ID trong bảng chỉ có nghĩa trong dự án này.

1. Liệt kê toàn tài liệu bằng `FilteredElementCollector(doc).OfClass(typeof(Rebar))`. Đếm 165 phần tử với tổng `Quantity` bằng 1.385. Mỗi phần tử sinh một ảnh, kể cả khi đó là một bộ nhiều thanh.
2. Với mỗi phần tử, lấy vị trí đầu tiên thực sự có thanh. So sánh hai lần gọi `GetCenterlineCurves(false, s, s, IncludeOnlyPlanarCurves, position)`. Khi `s = false`, chuỗi giữ móc và bán kính uốn. Khi `s = true`, chuỗi dùng để đối chiếu với các đoạn của Shape.
3. Chạy bộ đọc hình học và `RebarImageRenderer.Save` trong Revit, dùng thư mục trống riêng cho từng bản để loại trừ việc dùng lại PNG. Đơn vị mm, khung tối đa 200 × 200 px, Arial đậm 14, nét 1 px. Ghi ID, Shape, Quantity, bước lỗi và ngoại lệ. So sánh SHA-256 theo cùng ID.
4. Kiểm tra 11 ảnh mới bằng mắt và đối chiếu nhãn với dữ liệu Revit. Với 154 ảnh đối chứng, kiểm tra hồi quy bằng mã băm. Phép thử gọi trực tiếp bộ đọc và bộ vẽ trong Revit qua add-in chẩn đoán chỉ đọc. Phạm vi là tạo PNG, chưa kiểm tra giao diện, gán ảnh hoặc tải lại trong mô hình.

## Đối chứng

DLL đã cài `7c9c3c2` và bản build từ `6d59e18` cùng tạo được 154/165 ảnh. Cả 154 cặp PNG trùng SHA-256. 11 lỗi xảy ra trong `RebarGeometryReader.Read` trước khi vẽ, ảnh hưởng 61 thanh. Năm lỗi trong nhật ký thao tác ban đầu đều thuộc nhóm M_SP. Quét toàn dự án phát hiện thêm sáu phần tử.

| Element ID | Shape | Số thanh | Dấu hiệu trước sửa |
| --- | --- | ---: | --- |
| 905529, 906459, 906469, 906479, 906489 | M_SP | 5 × 1 | Convert từ chối kiểu curve, chuỗi chính có 16 curve |
| 533418, 533744 | Rebar Shape 1 | 2 × 6 | Project báo lệch mặt phẳng, chuỗi chính có 1 curve |
| 990378, 1523266 | M_00 | 2 × 1 | Project báo lệch mặt phẳng, chuỗi chính có 9 curve |
| 987017, 987025 | M_00 | 2 × 21 | Shape khai báo 1 đoạn, chuỗi chính có 9 curve |

## Phương pháp xử lý và tiêu chí đối chiếu

Lệnh tạo ảnh gọi [ReadImage](Infrastructure/RebarGeometryReader.cs). [RebarImageProjection](Infrastructure/RebarImageProjection.cs) tính số đo trong hệ tọa độ 3D trước khi chuyển điểm sang 2D. [Bộ vẽ PNG](Services/RebarImageRenderer.cs) dành vùng chú thích riêng dưới hình cho số đo của toàn thanh. Lệnh đặt chi tiết trong view tiếp tục dùng `Read` với hình học phẳng.

### M_SP – đường xoắn được biểu diễn bằng spline

![905529 – hình chiếu đường xoắn với D, H và P](Evidence/905529.png)

Cả năm thanh trả về 16 `HermiteSpline`. Bộ đọc cũ chỉ nhận Line và Arc. Thử tìm `CylindricalHelix` cũng thất bại trên cả năm thanh. Ví dụ ở 905529, các đoạn đầu và cuối tiến dọc trục 10 mm, nhiều vòng giữa tiến 75 mm và một đoạn chuyển tiếp tiến 55 mm. Dùng chính chuỗi điểm của Revit để bảo toàn các vòng đầu và cuối.

1. Nhận diện bằng `RebarShapeDefinitionByArc.Type == Spiral`. Lấy pháp tuyến đơn vị n của Shape làm trục. Với mỗi điểm lấy mẫu, đặt v là vectơ từ điểm đầu đến điểm đó. Chiếu xuống mặt phẳng vuông góc trục bằng `v − n(v · n)`.
2. Dựng đường tròn qua gốc, điểm xa gốc nhất và điểm xa đường thẳng nối hai điểm đó nhất. Kiểm tra sai lệch bán kính của mọi điểm lấy mẫu. Giới hạn 0,5 mm là dung sai chọn cho phép kiểm tra này. Vượt giới hạn thì dừng để tránh ghi một đường kính cho hình có bán kính thay đổi.
3. Tính D bằng hai lần bán kính tim. Đọc H và P từ `RebarShapeDrivenAccessor`. Khi vẽ, nghiêng hướng chiếu với hệ số `min(0,35; P/D)` để phân biệt các vòng. Số đo được tính trước khi nghiêng.

Cả năm ca cho D = 1.039,996 mm, làm tròn thành **1.040 mm**. Đối chiếu với tham số O = 1.050 mm trừ đường kính thanh 10 mm cho chênh lệch khoảng 0,004 mm. H = 1.050 mm và P = 75 mm trùng Height và Pitch. Tổng chiều dài spline là 51.416,49 mm, trong khi Bar Length của Revit là 51.292 mm. Chưa xác định nguyên nhân chênh lệch này. Ảnh xoắn chỉ ghi D, H và P.

Tài liệu API của Autodesk mô tả [dạng Spiral](https://help.autodesk.com/view/RVT/2025/ENU/?guid=555907d2-578b-026a-347c-8900bcf538d8). Xem thêm [định nghĩa bước xoắn](https://www.revitapidocs.com/2026/9c11bf63-8235-b2bc-2f6b-7ce8af45f847.htm).

### Rebar Shape 1 – mặt phẳng xoay theo hai móc

![533418 – hai móc 300 mm, đoạn chính 840 đến 1389 mm](Evidence/533418.png)

Với điểm đầu O và pháp tuyến đơn vị n của Shape, tính `max |(p − O) · n|` trên các điểm do `Curve.Tessellate()` trả về. Độ lệch là 132,533 mm với cả hai ID, lớn hơn ngưỡng 0,003048 mm. Hai móc cùng xoay 20° ở 533418 và 340° ở 533744. Sai lệch này phù hợp với `(300 + 87,5) × sin(20°) ≈ 132,533 mm`.

Với thân thẳng một đoạn, lấy tích có hướng giữa hướng thân và vectơ từ O tới điểm đầu tiên nằm ngoài đường thẳng thân để tính lại pháp tuyến. Kiểm tra lại các điểm theo cùng ngưỡng 0,00001 ft. Cả hai ca đạt. Khoảng chiều dài đoạn chính 840,392–1.388,770 mm được ghi **840–1389**. Mỗi đuôi móc có phần thẳng 300 mm. Tổng chiều dài tim của sáu thanh mỗi bộ nằm trong khoảng 1.515,28–2.063,66 mm, bao gồm cả cung uốn.

### M_00 – FreeForm có nhiều đoạn hình học

Cả bốn phần tử là FreeForm. Shape khai báo một đoạn, thân thanh đại diện gồm hai Line và bảy Arc. Chênh lệch số đoạn này **chưa đủ để kết luận có lỗi**. Bộ đọc cũ có thể ghi từng đoạn nếu các vị trí trong bộ có cùng số lượng, thứ tự kiểu curve và hình chiếu hợp lệ.

| Bộ biến thiên 987017, 987025 | Móc ngoài mặt phẳng 990378, 1523266 |
| --- | --- |
| ![987017 – L từ 4853 đến 9195 mm](Evidence/987017.png) | ![990378 – hình chiếu xiên, L bằng 9195 mm](Evidence/990378.png) |
| Mỗi bộ có 21 thanh. Đường tim đầu tiên đồng phẳng, nhưng phép so sánh số lượng và kiểu curve giữa các vị trí thất bại. Vì vậy không thể ghép kích thước theo chỉ số đoạn. | Mỗi phần tử có một thanh. Thân uốn theo một mặt phẳng, hai đuôi móc dài 240 mm hướng ra ngoài mặt phẳng đó. Bộ đọc dừng ở bước kiểm tra mặt phẳng. |

Với hai trường hợp trên, lấy trục x dọc theo đoạn thẳng dài nhất của thân. Trục y hướng về điểm của thân xa đường thẳng này nhất, vuông góc x. Khi móc nằm ngoài mặt phẳng, thay y bằng vectơ đơn vị cùng hướng với `y + x × y`, tương ứng góc nghiêng 45°. Hình chiếu dùng để nhận dạng thanh. Không đo góc uốn hay chiều dài trực tiếp trên PNG.

Với từng vị trí có thanh, tính `L = Σ Curve.Length` trên đường tim 3D đầy đủ, kể cả móc và cung uốn. Lấy cực trị trên toàn bộ các vị trí. Hai bộ 21 thanh có L = 4.853,006–9.194,870 mm. Hai thanh đơn có L = 9.194,870 mm. Các nhãn **4853–9195** và **9195** trùng Minimum Bar Length và Maximum Bar Length trong Revit sau khi làm tròn đến mm. L là chiều dài hình học theo tim.

## Kết quả từng lượt và cách nhận biết hồi quy

| Lượt | PNG thành công | Nhận xét |
| --- | ---: | --- |
| Đối chứng | 154/165 | 11 lỗi đọc hình học |
| 1 | 156/165 | Xử lý được hai ca móc xoay. Còn năm spline và bốn FreeForm |
| 2 | 165/165 | 10 ảnh cũ bị mất nhãn từng đoạn khi dùng L cho mọi FreeForm có Shape một đoạn |
| 3 | 165/165 | Giới hạn xử lý theo mặt phẳng và khả năng ghép đoạn. 154/154 PNG cũ trùng mã băm |
| Release2027 cuối | 165/165 | Cùng danh sách ID, Shape, Quantity. 154/154 ảnh cũ trùng mã băm. 11 ảnh mới có nhãn khớp số đo trên |

Mã SHA-256 của DLL thử cuối là `315F215E8F25BCEEC4657E2D8447F36A67396D00671072B118887577F7702D3D`. Đây là bản build từ cây làm việc có thay đổi trên nền `6d59e18`. Để lặp lại phép so sánh, chạy Create vào thư mục trống, bỏ chọn Skip Assigned, kiểm tra đủ ID và so sánh `Get-FileHash` cho từng cặp PNG cùng tên trên cùng môi trường. Bốn ảnh mẫu có tiền tố SHA-256 lần lượt là `A23E9FEF6ECD` (905529), `DE34B9747844` (533418), `6DF8EE69B104` (987017) và `D2070C069594` (990378).
