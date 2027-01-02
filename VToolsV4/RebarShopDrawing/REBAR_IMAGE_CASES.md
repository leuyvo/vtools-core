# Rebar Image – khảo sát đường tim trong Revit 2027

## Bản sửa sau khảo sát NK_XL1

### Kết quả ngày 30/12/2026, Revit 2027

**2.282/2.282 PNG được tạo mới.** Chạy trực tiếp `ReadImage` và `RebarImageRenderer.Save` trên NK_XL1 đang mở và bản sao cục bộ VV994. Mỗi lượt dùng thư mục trống. Cỡ chữ 14, nét 1, mm. Đối chiếu danh sách ID với lần đo trước và kiểm tra từng tệp đầu ra. Lượt này chưa thử giao diện ribbon, Apply hoặc Reload.

| Mô hình | Khung tối đa | Số thanh | Đối chứng trước sửa | Lượt cuối | Lỗi |
| --- | --- | ---: | ---: | ---: | ---: |
| NK_XL1 | 300 × 300 | 42.094 | 2.082 ảnh hiện hữu, gồm 2.061 tệp dùng lại | 2.117 | 0 |
| VV994 | 200 × 200 | 1.385 | 165 | 165 | 0 |

NK_XL1 đã tạo được ảnh cho 31 ID lỗi hình học và 4 ID lỗi nhãn, kể cả 14332320 với 104 đoạn thân. Đối chiếu các cực trị với dữ liệu từng vị trí đã thu trước sửa cho 270 khoảng L, 63 khoảng Rloc và 4 khoảng R. Mọi sai lệch đều dưới 0,01 mm. Đây là kiểm tra kết quả tổng hợp từ Revit API. Ảnh mẫu được xem trực tiếp, chưa kiểm tra bằng mắt từng ảnh trong toàn bộ 2.282 ảnh.

| Ca | Ảnh thực tế sau sửa | Cách đọc |
| --- | --- | --- |
| 14333406 | ![Cung tròn](Evidence/NK-14333406.png) | Sáu thanh có R từ 18.725 đến 19.346 mm. θ từ 11,2° đến 32,27°. |
| 14354569 | ![Nhiều cung](Evidence/NK-14354569.png) | Rloc từ 42.253 đến 232.754 mm trên toàn bộ các cung của 24 thanh. Bảng đo bên dưới chỉ lấy R tại vị trí đầu. |
| 14354575 | ![Hai cung](Evidence/NK-14354575.png) | R1 và R2 theo thứ tự cung của thân. |
| 14332096 | ![Hình chiếu 3D](Evidence/NK-14332096.png) | Ghi 3D, C và L. Dữ liệu thân của cả bộ không đạt điều kiện ghi R≈. |
| 14332094 | ![Tóm tắt thay nhãn lặp](Evidence/NK-14332094.png) | Giữ khoảng dây cung và chiều dài toàn thanh. |
| 14332320 | ![104 đoạn](Evidence/NK-14332320.png) | Hai số cùng hiển thị 15.601 mm sau làm tròn. C đo hai đầu thân, L cộng các đoạn tim. |
| 990378 (VV994) | ![Móc lệch mặt phẳng](Evidence/VV-990378.png) | Ở lượt đầu, hai móc chồng lên chân chữ U. Lượt cuối lấy cạnh thẳng dài nhất làm trục nghiêng khi cạnh dài hơn dây, làm rõ hai móc. |

NK_XL1 có 1.819 ảnh dùng cách ghi từng đoạn, 197 ảnh C/L, 32 ảnh C/f/L, 63 ảnh Rloc/C/L, 4 ảnh R/θ/C/f/L và 2 ảnh R1/R2/C/L. Không bộ nào đạt điều kiện hiển thị R≈ trên cả bộ trong lần chạy này. VV994 có 157/165 PNG trùng từng byte với bản trước. Tám ảnh đổi sang tóm tắt Rloc, C, L là 987017, 987025, 990378, 990429, 990438, 990444, 1523266 và 1523296.

DLL Release2027 có MVID `c8a091f7-2c1e-4e0a-8471-32f54858a54f`, SHA-256 `27FB09167569A8271515BD1919976EBF75F4F7D748809462224A4480F8D5DCF2`. Bản Release2022 đã biên dịch, chưa chạy trên Revit 2022.

### Cách xử lý trong mã nguồn

Các số liệu trong hai phần NK_XL1 và VV994 bên dưới ghi nhận từng phiên bản tại thời điểm đo. Phần này mô tả bản sửa mới trong [bộ đọc](Infrastructure/RebarGeometryReader.cs), [phép chiếu](Infrastructure/RebarImageProjection.cs) và [bộ đo đường cong](Infrastructure/RebarCurveMeasures.cs).

### Quy ước và điều kiện áp dụng

- **L** là tổng chiều dài đường tim 3D ở từng vị trí thực có thanh, kể cả móc, cung bo và đoạn nối. Các thông số còn lại đo trên chuỗi thân đã bỏ móc và bo. Mỗi khoảng là cực trị riêng của đại lượng đó. Muốn kiểm tra một thanh cụ thể phải lấy các giá trị cùng vị trí.
- **R, θ, s** dành cho thân cung tròn. Chỉ gộp các Arc nối tiếp có cùng hướng pháp tuyến, tâm, bán kính và đầu mút trùng trong dung sai 0,00001 ft. Tính θ = s/R rồi đổi sang độ. Ghi s riêng khi chiều dài cung khác L. Với góc lớn hơn 180°, dùng f = R(1 − cos(θ/2)). Vòng kín không có dây cung phân biệt hai đầu.
- **R1, R2, R3** là bán kính các cung thân theo thứ tự khi mọi vị trí cùng có hai hoặc ba cung. **Rloc** là khoảng bán kính cục bộ trên các cung thân khi chuỗi phức tạp hơn. Nếu một vị trí thiếu cung, không suy rộng bán kính của vị trí khác cho cả bộ.
- **C** là khoảng cách giữa hai đầu thân. Với chuỗi Line phẳng, các đỉnh phải ở cùng phía và tiến dọc dây trước khi ghi **f**, độ lệch vuông góc lớn nhất của các đỉnh đến dây. Nhãn **3D** cho biết thanh đại diện lệch khỏi mặt phẳng chiếu ban đầu. Kích thước được tính trước phép chiếu.
- **R≈** là bán kính xấp xỉ qua các đỉnh chuỗi Line. Đặt hai đầu dây tại (±C/2, 0), tâm tại (0, k). Cực tiểu hóa tổng bình phương phần dư của phương trình đường tròn cho `k = Σ[y(x² + y² − C²/4)] / (2Σy²)`, sau đó `R≈ = √(C²/4 + k²)`. Chỉ nhận khi có ít nhất 5 đỉnh kể cả hai đầu, f ≥ 5 mm, tâm phía đối diện phần lồi hoặc nằm trên dây trong dung sai và sai lệch bán kính lớn nhất tại đỉnh ≤ min(0,5 mm, 1% f). Đây là các ngưỡng của thuật toán hiển thị. Giá trị này mô tả đường tròn qua đỉnh, không dùng làm bán kính uốn tại chỗ nối.
- **n×** dùng khi mọi vị trí có cùng số đoạn thẳng từ ba trở lên, và các đoạn trong từng thanh có chiều dài bằng nhau trong 10⁻⁸ ft trước làm tròn. Với chuỗi dài, ảnh ưu tiên tóm tắt C, f, R và L khi có đủ dữ liệu, tránh dồn hàng chục nhãn vào khung.

Chuỗi toàn Arc hoặc FreeForm có Shape một đoạn nhưng thân thực tế từ sáu đoạn trở lên dùng hình chiếu tổng hợp. Dùng dây cung làm trục x, ưu tiên cạnh thẳng dài nhất nếu cạnh đó dài hơn dây. Nếu không có cạnh phù hợp và dây ngắn dưới 10% khoảng cách xa nhất từ điểm đầu, dùng hai lượt tìm điểm xa để chọn trục ổn định. Trục y theo độ lệch lớn nhất khỏi x. Khi đường tim ra ngoài mặt phẳng, nghiêng hướng chiếu 45°. Các thanh thông thường tiếp tục dùng nhãn từng đoạn và có thêm vị trí đặt nhãn tại ¼ và ¾ đoạn thẳng khi các vị trí ở giữa đều không đủ chỗ.

### Kiểm tra độc lập phép khớp bán kính

Gọi trực tiếp FitRadius của bản Release2027 với C = 1.200 mm, f = 200 mm và năm đỉnh có hoành độ −600, −300, 0, 300, 600 mm. Tung độ bằng √(1.000² − x²) − 800 mm. Kết quả R≈ = 1.000 mm khớp với C²/(8f) + f/2. Khi tăng tung độ đỉnh x = 300 mm thêm 2 mm, hàm loại kết quả. Đây là dữ liệu hình học dựng để đối chứng thuật toán.

### Đề xuất nghiên cứu tiếp theo

| Dạng | Nhận dạng và phép đo | Kiểm chứng đề xuất |
| --- | --- | --- |
| Ellipse và cung ellipse | Đọc bán trục a, b và miền tham số. Ghi a, b, chiều dài cung. Tích phân tốc độ √(a²sin²t + b²cos²t). Bán kính cong cục bộ bằng (a²sin²t + b²cos²t)³ᐟ²/(ab). | Khi a = b, đối chiếu với đường tròn. Với ellipse kín, kiểm tra bằng tích phân elliptic loại hai. [NIST DLMF §19.30](https://dlmf.nist.gov/19.30) |
| HermiteSpline, NURBS, chữ S | Dùng đạo hàm bậc một và hai. Lấy mẫu dày hơn khi tiếp tuyến đổi nhanh. Với đường phẳng, tách tại nơi độ cong có dấu đổi dấu. Ghi khoảng ρ theo từng nhánh và sai số lấy mẫu. | So chiều dài tích phân với Curve.Length. Tăng mật độ lấy mẫu đến khi cực trị ổn định. Tách đoạn thẳng và điểm kỳ dị. [Autodesk ComputeDerivatives](https://help.autodesk.com/cloudhelp/2027/ENU/Revit-API-MainReference/files/html/93092a44-85f1-15be-a618-817c763f8994.htm), [MathWorld Curvature](https://mathworld.wolfram.com/Curvature.html) |
| Xoắn côn, xoắn biến bước và vòng kết thúc | Theo dõi bán kính r và cao độ z theo góc quay liên tục φ. Bước cục bộ P = 2π dz/dφ. Tích phân √(r² + (dr/dφ)² + (dz/dφ)²) theo φ. Tách vòng kết thúc trước khi thống kê bước. | Với N vòng trụ đều, so với N√((2πr)² + P²). Dùng lại M_SP để điều tra chênh lệch giữa chiều dài spline và Bar Length. [MathWorld Helix](https://mathworld.wolfram.com/Helix.html) |
| Chuỗi nhiều tâm, góc gãy và cung chuyển tiếp | Kiểm tra liên tục vị trí và tiếp tuyến riêng. Tách khối theo tâm, hướng cong và nơi tiếp tuyến gián đoạn. Đánh số cung trên hình và lập bảng theo vị trí thanh, R, θ và s. | Đối chiếu tổng chiều dài từng khối với chuỗi gốc, đảo chiều duyệt để kiểm tra thứ tự. Ưu tiên 14354569 với 128 cung ở vị trí đầu. |
| Thép đa mặt phẳng, móc lệch, đai không gian | Lấy cả đoạn nối bằng IncludeAllMultiplanarCurves. Tách cụm phẳng, ghi góc nhị diện qua hai pháp tuyến. Bổ sung hình chiếu phụ khi các đoạn chồng nhau. | So sánh số đoạn và chiều dài với IncludeOnlyPlanarCurves. Kiểm tra từng đoạn nối chỉ xuất hiện một lần trong L. [Autodesk GetCenterlineCurves](https://help.autodesk.com/view/RVT/2025/ENU/?guid=7be7e413-bfac-bbd3-17b6-ff2008771afa) |

Các hướng nghiên cứu trên cần mẫu đối chứng riêng. Ưu tiên chuỗi nhiều tâm và hình chiếu phụ vì đã có ví dụ thực tế trong hai dự án.

## NK_XL1 – truy vết PNG thiếu ngày 30/12/2026

Mô hình đang mở là `2027_NK_XL1-iDECO-CD-SP-DR-BTCT_MAM_GIAO_SO_2.rvt`. DLL cài đặt có SHA-256 `315F215E8F25BCEEC4657E2D8447F36A67396D00671072B118887577F7702D3D`, trùng bản kiểm tra cuối trên VV994. Các ID dưới đây thuộc NK_XL1.

### Đối chiếu nhật ký và thư mục ảnh

Nguồn là `RebarShopDrawing_20261230.txt`, journal Revit `journal.0020.txt` và thư mục `Project Content/Rebar Images` cạnh RVT. Đối chiếu theo tên `<ElementId>.png` vì thư mục này còn chứa 30 ảnh từ lượt trước trên mô hình khác.

| Create | Số dòng | Tạo mới | Dùng lại | Lỗi hình học | Lỗi bố trí nhãn |
| --- | ---: | ---: | ---: | ---: | ---: |
| 11:49:51–11:50:32 | 2.117 | 2.061 | 0 | 31 | 25 |
| 11:53:43–11:54:19 | 2.117 | 21 | 2.061 | 31 | 4 |

Hai lượt đều tắt Overwrite, không bỏ qua hoặc hủy dòng nào. Cả 21 ID được khôi phục từng lỗi ở bước vẽ. Tất cả 35 ID còn lỗi đều thiếu tệp trên đĩa. Cấu hình lưu sau lượt cuối là 300 × 300 px, cỡ chữ 14, nét 1, đơn vị mm. Log không lưu cỡ ảnh của từng lượt.

- **31 ca hình học** — `14332179`, `14332264`, `14354569`, `14354570`, `14354578–14354580`, `14354591–14354592`, `14550932–14550952`, `14550954`. [FreeForm](Infrastructure/RebarImageProjection.cs) đòi hỏi thân có ít nhất một Line và chuỗi đầy đủ chỉ gồm Line hoặc Arc. Lỗi này phát sinh trước khi dựng PNG.
- **4 ca bố trí nhãn** — `14332200`, `14332201`, `14332320`, `14332321`. [Save](Services/RebarImageRenderer.cs) báo tăng kích thước hoặc giảm cỡ chữ. Bộ vẽ thử sáu vị trí dọc pháp tuyến tại giữa đoạn. Nếu khung thiếu chỗ hoặc mọi vị trí đều vượt biên hay đè nhãn khác, thao tác dừng trước khi ghi tệp.

Trong [gateway](Infrastructure/RevitRebarImageGateway.cs), `Row` đặt trạng thái PNG theo `File.Exists`. Sau lỗi Create, cột PNG hiển thị `PNG file is missing.`, còn cột Error lưu ngoại lệ. Refresh dựng lại dòng nên có thể mất lỗi gốc. Apply và Reload cũng kiểm tra sự tồn tại của tệp trước khi nhập ảnh. Nhật ký của hai lô NK_XL1 ghi nhận lỗi tại Create.

### Đo kiểm trực tiếp sau khi mở lại mô hình NK_XL1

Add-in chẩn đoán chỉ đọc đã gọi `ReadImage` của DLL đang nạp (MVID `c9e2c256-5b53-439c-abd4-28fcbfe4351f`) cho 2.117 Rebar, tổng Quantity 42.094 thanh. Kiểm tra theo ID trên đĩa cho thấy 2.082 PNG hiện hữu và 35 PNG thiếu, tương ứng 213 thanh. Chỉ thử vẽ lại 56 ID từng lỗi và ghi vào thư mục tạm. Phép thử dừng ở Create, chưa gán ảnh vào mô hình.

**31 bộ M_00, 193 thanh.** Ở vị trí đầu có thanh của cả 31 bộ, chuỗi thân và chuỗi đầy đủ đều chỉ có Arc. Thân có từ 5 đến 128 cung. Lệnh `main.OfType<Line>().OrderByDescending(...).FirstOrDefault()` trả về null, nên hàm FreeForm dừng trước khi chọn trục chiếu. Thay kích thước ảnh không tác động được đến bước này. Trong cả 193 vị trí đều có ít nhất hai bán kính cung thân khác nhau khi ghi tới 0,001 mm.

| ID | Vị trí có thanh | Số curve thân tại vị trí 0 | Khoảng R từng cung ở vị trí 0 (mm) | Khoảng L toàn bộ set (mm) |
| --- | ---: | ---: | ---: | ---: |
| 14332179 | 13 | 8 | 104.699,540–115.895,726 | 24.312,412–29.805,384 |
| 14354569 | 24 | 128 | 152.400,941–229.236,599 | 24.412,808–31.959,350 |

**25 ca bố trí nhãn.** Giữ cỡ chữ 14, nét 1 và đơn vị mm. Dùng cùng dữ liệu hình học cho năm lần gọi Save trên mỗi ID. Các số dưới đây là số tệp tạo thành công theo khung tối đa, ảnh thực được cắt theo nội dung.

| Nhóm | 200² | 300² | 400² | 600² | 800² |
| --- | ---: | ---: | ---: | ---: | ---: |
| 21 ID đã có PNG sau lần Create thứ hai | 0 | 21 | 21 | 21 | 21 |
| 14332200, 14332201 – thân có 54 Line | 0 | 0 | 0 | 2 | 2 |
| 14332320, 14332321 – thân có 104 Line | 0 | 0 | 0 | 0 | 2 |

![14332320 ở khung 800 px, các nhãn 150 lặp dày](Evidence/14332320-800.png)

Đây là các cỡ đã thử, chưa xác định ngưỡng nhỏ nhất. Tăng khổ giải quyết được lỗi ghi tệp cho bốn ID nhưng nhiều nhãn sau làm tròn đều hiện 150. Cần kiểm tra chiều dài gốc và tính liên tục trước khi gộp.

### Đề xuất xử lý

1. Hiện nguyên nhân Create ngay trong dòng lỗi và giữ đến khi thử lại. Cho phép lọc và chạy lại riêng các dòng lỗi. Ghi log tên tài liệu, thư mục, kích thước ảnh, cỡ chữ, ID, loại curve và bước thất bại.
2. Kiểm tra trước Apply hoặc Reload, liệt kê ID thiếu kèm đường dẫn. Dùng thư mục riêng theo mô hình để tránh dùng lại ảnh sai khi hai dự án có cùng Element ID. Khi thay thông số ảnh, hiển thị số tệp sẽ được dùng lại.
3. Khi thiếu chỗ, thử dời nhãn dọc đoạn, thêm đường dẫn hoặc chuyển số đo xuống vùng chú thích. Giữ đúng đơn vị và giá trị, báo rõ nếu khung vẫn quá nhỏ.
4. Cho phép thân toàn Arc dùng dây nối hai đầu làm trục x. Khi hai đầu gần trùng nhau, chọn cặp điểm lấy mẫu cách xa nhau. Lấy phương vuông góc x hướng đến điểm xa đường thẳng này nhất làm trục y. Kiểm tra độ lệch mặt phẳng của cả thân và móc. Với thanh không phẳng, chọn hình chiếu biểu diễn và ghi rõ 3D. Tính kích thước trên dữ liệu gốc trước phép chiếu. Kiểm tra lại cả 31 ID và so sánh các ảnh vốn đã đạt trong cùng điều kiện.

### Thép cong – cách đọc ảnh hiện tại

| 14332096 | 14332094 |
| --- | --- |
| ![Ảnh gốc chỉ ghi chiều dài](Evidence/14332096.png) | ![Ảnh gốc lặp nhiều nhãn gần nhau](Evidence/14332094.png) |
| Tổng chiều dài biến thiên 14.808–17.524 mm | Nhiều đoạn có cùng khoảng chiều dài hiển thị |

Nhánh FreeForm dự phòng lấy `L = Σ Curve.Length` trên đường tim đầy đủ tại từng vị trí có thanh rồi xuất duy nhất `ImageMeasure("L", min, max)`. Đây là nguyên nhân dòng L đứng riêng. Nhánh Arc thông thường cũng ưu tiên tham số chiều dài cung hoặc chu vi. Chỉ biết L chưa xác định được R vì nhiều cặp bán kính và góc có cùng tích. Ảnh đã chiếu, nén và cắt khung nên mọi phép đo phải lấy từ đường tim 3D.

Đo được **214 bộ chỉ ghi L** (6.110 thanh). Trong đó 172 bộ không trả về Arc nào trong chuỗi thân ở mọi vị trí. 42 bộ có cả Line và Arc ở thanh đại diện. Các cung bo hoặc móc của chuỗi đầy đủ có thể có bán kính riêng.

Ví dụ 14332096 có 18 thanh, mỗi thân gồm 10 đoạn và không có Arc. L đo được từ 14.808,357 đến 17.523,856 mm, khớp nhãn ảnh. Với ca này nên giữ `L=14808–17524` và bổ sung dây cung, độ võng nếu thân phẳng và cong một phía. Muốn ghi bán kính tương đương, cần khớp đường tròn qua các đỉnh thân trong mặt phẳng đã kiểm tra, báo sai lệch lớn nhất và dùng ký hiệu `R≈` khi đạt dung sai được chấp nhận. Phép đo hiện tại chưa thu tọa độ đỉnh để xác nhận giá trị xấp xỉ này.

### Đề xuất quy ước nhãn theo hình học

1. Tách thân, móc và phần bo. Dùng chuỗi thân để phân loại. Dùng chuỗi đầy đủ để tính L. Xét mọi vị trí thực sự có thanh trước khi tổng hợp. R là bán kính **tim**.
2. Với một cung tròn, đọc `R = Arc.Radius`, `s = Arc.Length`, `θ = s/R` (radian). Hiển thị `R` và `θ × 180/π` theo độ ở dòng đầu, L ở dòng dưới. Giữ riêng s khi thanh có thêm đoạn thẳng hoặc móc. Kiểm tra chéo dây cung bằng `c = 2R sin(θ/2)`. Công thức dùng s giữ được góc lớn hơn 180°.
3. Với nhiều cung, chỉ gộp khi liên tiếp, cùng mặt phẳng, tâm, bán kính và chiều quay trong dung sai đã chọn, tiếp tuyến liên tục. Cộng độ dài cung trước khi tính góc. Khi có nhiều tâm hoặc bán kính, ghi `R₁, R₂, …` theo thứ tự và nối nhãn tới cung tương ứng. Chuyển danh sách dài sang bảng chi tiết. Chỉ rút gọn thành `n × s` nếu các đoạn thực sự bằng nhau trước làm tròn.
4. Với bộ biến thiên, nếu mỗi thanh là một cung và R cố định, ghi R một lần và khoảng góc. Nếu R thay đổi, dùng `Rmin–Rmax` giữa các thanh và giữ cặp R, θ, L theo vị trí trong chi tiết để tránh ghép nhầm hai cực trị. Nếu bán kính thay đổi dọc cùng một thanh, ghi rõ `R biến thiên`. Với spline trơn, có thể khảo sát bán kính cong cục bộ `ρ(t) = ‖r′(t)‖³ / ‖r′(t) × r″(t)‖`. Loại các điểm đạo hàm suy biến và xử lý đoạn thẳng riêng. Ghi rõ khoảng lấy mẫu khi chỉ có kết quả xấp xỉ.
5. Khi chưa chứng minh được cung tròn, dùng L kèm dây cung c và độ võng lớn nhất f cho phần cong phẳng đơn. Nếu dùng `R = c²/(8f) + f/2` để ước lượng, phải kiểm tra độ phẳng và sai lệch bán kính trên toàn đường cong. Khi f gần 0, sai số của R tăng nhanh. Không suy ra một R duy nhất cho đường cong không gian từ hình chiếu.

## VV994 – đối chứng lần sửa đầu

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
