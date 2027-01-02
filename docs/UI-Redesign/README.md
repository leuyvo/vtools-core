# Kế hoạch thiết kế VTools Core

[Mở bộ đối chiếu](preview.html) và chọn lệnh bên trái để xem mockup Stitch cạnh ảnh Revit. Mỗi mục có liên kết tới [bộ mockup Stitch](stitch.html). Nút **Ảnh WPF trước và sau** mở lịch sử redesign ở các mục có ảnh của những lần trước.

[Rà soát lại từng màn hình theo Stitch và theme WPF](STITCH-THEME-AUDIT.md) ghi sai lệch của cả 18 mục và DLL mà các phiên Revit đang nạp.

## Kết quả rà soát ngày 01/01/2027

Trước lượt rà soát, mã WPF đã có cho cả bốn bước. Bộ đối chiếu trực tiếp mới có 5 màn hình. Lượt này rà soát đủ 18 mockup, bổ sung ảnh cho từng mục và chỉnh các sai lệch về bố cục, thao tác chính và hiển thị ở cửa sổ thấp.

| Lệnh | Kết quả đối chiếu |
|---|---|
| [Copy Parameter](preview.html#CopyParameter) | Khung 1120 × 650 DIP, thao tác chọn và sửa cặp ở trên, phạm vi bên trái và bảng ánh xạ bên phải. |
| [Property Selection](preview.html#PropertySelection) | Giữ bảng giá trị và số lượng theo tham số trong view. WPF lấy nhóm giá trị từ phạm vi hiện tại. Danh mục tường trong Stitch minh họa dữ liệu. |
| [Grid Get](preview.html#GridGet) | Ngưỡng nằm cạnh hai nhóm hướng xác định từ mô hình. Bảng ghi khoảng cách lớn nhất và trạng thái vượt ngưỡng sau khi tính. |
| [Offset Wall](preview.html#OffsetWall) | Nguồn, chế độ và giá trị bù nằm cạnh bảng tường. Cột offset hiển thị giá trị đỉnh hiện tại. Dầm hoặc sàn tham chiếu phụ thuộc kết quả xử lý hình học. |
| [Wall Finishing By Room](preview.html#WallFinishingByRoom) | Kiểu tường, chiều cao và tùy chọn nối nằm cạnh bảng biên phòng. WPF giữ riêng kiểu tường kiến trúc và kết cấu. |
| [Section for Beam](preview.html#BeamViewSection) | Đưa thao tác chọn dầm, xem tên và lưu cấu hình lên thanh trên. Bảng tên là tab đầu tiên, cạnh cấu hình riêng cho mỗi hướng. |
| [Rebar Shape](preview.html#RebarShape) | Đặt nhanh dùng view Revit, lời nhắc chọn thanh rồi chọn điểm và phím Esc. Hình nét đứt tại con trỏ và bảng nổi vẫn là minh họa trong Stitch. |
| [Rebar Shape Options](preview.html#RebarShapeOptions) | Tách thiết lập bên trái, kiểu ghi chú và sơ đồ chữ U bên phải. Nút Đặt hình dạng và trạng thái thay thế nằm ở chân cửa sổ. |
| [Calculate Formwork](preview.html#FormworkManager) | Khung 1120 × 650 DIP, bảng diện tích gốc, tiếp xúc và còn lại. Phân tích và lưu vào tham số là hai thao tác riêng. |
| [Modelling Formwork](preview.html#ModellingFormwork) | Bảng ghi tài liệu và ID nguồn, có sơ đồ tấm thành và đáy. Hình minh họa không thay đổi theo hình học cấu kiện. |
| [Create Tiles](preview.html#CreateTiles) | Bảng viên định vị lấy ID từ mô hình và đánh dấu nguồn thiếu. Sơ đồ thu gọn ở cửa sổ thấp để bảng còn chỗ hiển thị. |
| [Excavation](preview.html#Excavation) | Báo cáo theo vùng tách thể tích đào và đắp. Báo cáo chi tiết giữ ID địa hình nguồn. |
| [Catch Changes](preview.html#CatchChanges) | Đưa lưu mốc, chọn tệp mốc, định vị và xuất báo cáo lên thanh trên. Nút So sánh nằm cạnh Đóng. WPF dùng tệp mốc thật và báo cáo trước/sau theo phần tử. |
| [Export to Excel](preview.html#ExportToExcel) | Hai tab nguồn có tệp đích riêng. Tab phần tử hiển thị chữ cột, tham số và giá trị ví dụ đã đọc lúc lấy nguồn. Nút xuất nằm ở chân cửa sổ. |
| [Mass By Zone](preview.html#MassByZone) | Bảng dùng chung cho Mass và phần tử nguồn. ID vùng được gắn vào từng dòng sau khi chia. |
| [Shaded On Plane](preview.html#ShadedOnPlane) | Hiển thị view 3D, góc mặt trời và mặt phẳng nhận bóng. WPF lấy góc từ view và điền diện tích sau khi tính. |
| [Language](preview.html#LanguageSwitcher) | Hộp WPF rộng 460 DIP, nút Đóng màu hổ phách và thông báo phạm vi áp dụng trong phiên. |
| [Tool 1](preview.html#Tool1) | Khung 1120 × 650 DIP. Ô nhập và tiến độ nằm bên trái, bảng điểm bên phải. WPF giữ cột Quyết định để giải thích kết quả chấm. |

Đã mở các lệnh qua ribbon trong Revit 2025.4 ở mức hiển thị 150%, trên bản sao mô hình VTools Phase 1. Rebar Shape vào luồng chọn trực tiếp và thoát bằng Esc. Ảnh đặt nhanh trên STR_Rebar lấy từ bước 3. Catch Changes lưu mốc gồm 2 phần tử và so sánh lại với kết quả không đổi. Export to Excel xuất một sàn, đọc lại workbook và kiểm tra bảng xem trước sau khi đổi thứ tự. Cả hai đều hiện `Comments` ở cột B và `Area` ở cột C. Language hiện đúng thông báo Việt và Anh. Tool 1 chấm hai mục mẫu được 8 và 3 điểm. Đã thử cửa sổ khoảng 672 × 360 DIP để kiểm tra khả năng hiển thị ở vùng làm việc nhỏ.

`Debug2024`, `Debug2025`, `Release2022` và `Release2025` đã build thành công. Các cấu hình Revit 2025 có cảnh báo tham chiếu `MSB3277` có từ bản trước lượt rà soát. Lượt này chưa chạy lại toàn bộ thao tác ghi hoặc tạo hình học, lỗi một phần, trình đọc màn hình và từng mức DPI vật lý 100–200%.

## Phạm vi và hướng thiết kế

Đối chiếu [ribbon](../../VToolsV4/Application.cs), các View XAML và hướng dẫn của từng công cụ. Có 15 công cụ nghiệp vụ, Language và Tool 1 ở bản Debug. Rebar Shape có hai lệnh. Rebar Image và hộp chọn cột của nó nằm ngoài phạm vi.

Ưu tiên thao tác trong Revit. Bảng rộng dành cho dữ liệu nhiều dòng, hộp nhỏ cho phản hồi ngắn, đặt nhanh trực tiếp trên view. Hình minh họa và các cột dự kiến là đề xuất giao diện. Khi triển khai cần đối chiếu khả năng lấy dữ liệu trước khi chạy với ViewModel.

```
Chọn theo lô   [Nguồn • Chọn • Lấy lựa chọn]
               [Cấu hình | Bảng phần tử / báo cáo]
               [Phản hồi             Đóng • Chạy]

Đặt nhanh      [View Revit + hình tại con trỏ]
               [Nhắc chọn điểm • Esc]

Thông báo      [Ngôn ngữ mới • Phạm vi hiệu lực]
               [                            Đóng]
```

## Trình tự triển khai đề xuất

1. Dựng mẫu Copy Parameter và Calculate Formwork để chốt cách chọn nguồn, phân biệt phân tích và ghi dữ liệu. Dùng style có khóa riêng kế thừa [Styles.xaml](../../VToolsV4/Resources/Styles.xaml). Segoe UI 14, tiêu đề 18, khoảng cách 4/8/16 DIP. Nền #F5F5F5, bảng #FFFFFF, chữ #212121, dòng chọn #FFECB3, nút chính #FFC107, focus #173B51.
2. Áp dụng bảng chọn cho Property Selection, Grid Get, Offset Wall và Wall Finishing By Room. Giữ tiêu đề cột khi cuộn, căn phải số, ghi đơn vị ở đầu cột. Khi danh sách rỗng, đưa hành động lấy nguồn vào vùng bảng. Khi lỗi, nêu ID, nguyên nhân và thao tác khắc phục.
3. Xử lý Section for Beam, Rebar Shape, Modelling Formwork, Create Tiles, Excavation, Mass By Zone và Shaded On Plane theo các quyết định bên dưới. Giữ luồng chọn trong Revit, phục hồi focus khi trở lại cửa sổ. Dùng ProgressView khi lệnh có hỗ trợ tiến độ và hủy.
4. Hoàn thiện Catch Changes, Export to Excel, Language và Tool 1. Dùng tài nguyên VI/EN, giữ nguyên tên model. Khi triển khai, rà soát Tab, focus, nhãn đọc màn hình, DPI 100–200%, nhãn dài và khả năng cuộn ở 1366 × 768. Kiểm tra lần lượt trạng thái rỗng, đủ dữ liệu, đang chạy, lỗi một phần và kết thúc.

Mã WPF của cả bốn bước đã có trong repo. Ở bước 2, Grid Get hiển thị khoảng cách lớn nhất sau khi tính, Offset Wall hiển thị offset đỉnh hiện tại theo mm, và Wall Finishing By Room giữ phòng đã đặt nhưng hở biên trong danh sách để người dùng kiểm tra.

## Kết quả bước 3

Mở [bộ xem trước](preview.html#BeamViewSection) và chọn **Ảnh WPF trước và sau** để xem ảnh trước và sau của tám lệnh, kèm ảnh các tab thay đổi. Ảnh trước dùng VTools Core `4.0.0+7c9c3c2`. Ảnh sau dùng `Debug2025` build từ cây làm việc bước 3 trên commit `b0db733`. Hai bản dùng Revit 2025.4, giao diện tiếng Anh và mô hình VTools Phase 1 ở trạng thái chưa chọn dữ liệu. Ảnh tên trùng và chế độ đặt nhanh dùng riêng bản sao STR_Rebar. Ảnh ngữ cảnh mặt trời dùng view 3D mặc định của VTools Phase 1.

Đã mở cả tám lệnh từ ribbon. Trên STR_Rebar, Section for Beam tạo một mặt cắt dọc và ba mặt cắt ngang từ một dầm. Khi xem trước lần nữa, cả nhóm tên đã tạo được báo trùng. Esc trong luồng chọn dầm trả tiêu điểm về nút chọn. Rebar Shape vào thẳng chế độ chọn thép khi bật đặt nhanh, và Shape Options đổi thông báo ngay khi bật thay thế. Shaded On Plane báo khi mở từ mặt bằng và đọc được góc mặt trời sau khi chuyển sang view 3D và cập nhật.

Các ảnh Modelling Formwork, Create Tiles, Excavation và Mass By Zone ghi lại trạng thái chưa có dữ liệu đầu vào. Lượt chạy thử chưa kiểm tra kết quả tạo hình học của các lệnh đó, điểm đặt thép, hay kết quả tính bóng.

### Bố cục năm cửa sổ theo mockup Stitch

Modelling Formwork, Create Tiles, Excavation, Mass By Zone và Shaded On Plane dùng khung 1120 × 650 DIP, thanh thao tác phía trên, thiết lập khoảng 28% bên trái, bảng khoảng 72% bên phải và nút chạy ở chân cửa sổ. Khi chọn một trong năm lệnh trong [bộ xem trước](preview.html#ModellingFormwork), mockup Stitch và ảnh Revit mới hiện cạnh nhau ngay đầu trang. Nút **Ảnh WPF trước và sau** dẫn tới đối chiếu giữa hai bản WPF.

Ảnh bố cục mới chụp ở Revit 2025.4 bằng tiếng Việt, từ bản `Debug2025` của lần sửa bố cục trên mô hình VTools Phase 1. Đã mở cả năm lệnh. Các ảnh chính ngoài Shaded On Plane ghi lại trạng thái ban đầu. Với Shaded On Plane, ảnh chính chụp ở view 3D sau khi lấy một sàn đang chọn. Có ảnh bổ sung cho cảnh báo ở mặt bằng, tab Gạch nguồn và báo cáo chi tiết. Mockup Stitch dùng dữ liệu minh họa.

- Modelling Formwork và Create Tiles có sơ đồ minh họa dưới bảng. Create Tiles hiển thị ID viên gốc lấy từ mô hình cho phòng hoặc sàn đã chọn.
- Excavation hiện một dòng cho mỗi vùng. Hai cột đào và đắp lấy từ báo cáo sau khi tính.
- Mass By Zone hiện danh sách Mass và nguồn đã chọn trên cùng một bảng. Báo cáo ghi vùng của từng phần tử sau khi chia.
- Shaded On Plane gộp nguồn trong mô hình chính và nguồn liên kết trong một bảng. Diện tích từng nguồn xuất hiện sau khi chiếu bóng. Diện tích hợp nhất nằm ở chân cửa sổ.

## Kết quả bước 4

Chọn **Ảnh WPF trước và sau** trong từng mục để xem ảnh Revit. Ảnh trước dùng VTools Core `4.0.0+7c9c3c2`. Ảnh sau dùng cấu hình `Debug2025` từ cây làm việc bước 4 trên commit `b0db733`. Các ảnh chính dùng tiếng Việt trên mô hình mẫu VTools Phase 1 trong Revit 2025.4. Bộ ảnh được chụp trước lượt chỉnh cuối về độ rộng cột và nhãn nút.

- [Catch Changes](preview.html#CatchChanges) đặt tệp mốc và thao tác so sánh cạnh báo cáo. Đã lưu bản chụp hai phần tử và đối chiếu lại với kết quả không đổi. Với mốc mô phỏng một `UniqueId` khác, báo cáo hiện một dòng thêm và một dòng xóa. Đã định vị phần tử còn tồn tại và phóng tới vùng tọa độ cũ của dòng đã xóa.
- [Export to Excel](preview.html#ExportToExcel) bố trí riêng nguồn và tệp đích của hai tab xuất. Chỉ tab Từ phần tử có danh sách thứ tự cột. Đã chọn một sàn trực tiếp trong Revit, đưa `Comments` lên trước `Area` và đọc lại workbook để xác nhận thứ tự. Mô hình này không có bảng thống kê, nên lượt nạp chỉ kiểm tra trường hợp danh sách rỗng.
- [Language](preview.html#LanguageSwitcher) hiển thị ngôn ngữ vừa chọn và phạm vi áp dụng trong phiên Revit. Đã chuyển Việt sang Anh và Anh sang Việt từ ribbon.
- [Tool 1](preview.html#Tool1) mở thẳng ô nhập nhiều dòng, có nút điền mẫu, tiến độ và bảng chấm điểm. Đã chạy hai mục mẫu, được 8 và 3 điểm, trong đó một mục cần phê duyệt.

`Debug2024`, `Debug2025` và `Release2025` đã build thành công. Lượt chạy này chưa kiểm tra ghi nhiều workbook khi lỗi một phần, trình đọc màn hình hoặc đủ các mức DPI 100–200% ở 1366 × 768.

## Đối chiếu giao diện ở bước 3 và 4

Mỗi lệnh ở hai bước này dùng cách đối chiếu như [Grid Get](preview.html#GridGet).

1. Chụp giao diện trước khi sửa và ghi rõ phiên bản hoặc commit dùng để chụp.
2. Giữ mẫu thiết kế trong [preview.html](preview.html). Sau khi triển khai, chụp lại ở cùng ngôn ngữ, dữ liệu mẫu và trạng thái thao tác khi có thể. Chụp thêm các tab có thay đổi cần đối chiếu.
3. Lưu ảnh trong [screenshots](screenshots/) và đặt ảnh trước và sau cạnh nhau dưới mẫu thiết kế của từng lệnh, kèm liên kết mở ảnh gốc. Ghi rõ khác biệt về dữ liệu hoặc trạng thái nếu chúng ảnh hưởng đến việc so sánh.

Với lệnh thao tác trực tiếp trên view Revit, chụp tại bước thao tác cần đối chiếu. Với lệnh chỉ hiện thông báo, chụp phản hồi người dùng nhìn thấy. Khi dùng dữ liệu mô phỏng, ghi rõ phạm vi đã kiểm tra.

## Quyết định cho từng lệnh

| Lệnh | Nội dung cần duyệt |
|---|---|
| [Copy Parameter](preview.html#CopyParameter) | Kiểm tra chiều sao chép và khả năng ghi của từng đích trước khi chạy. |
| [Property Selection](preview.html#PropertySelection) | Hiển thị số phần tử khớp ngay khi đổi nhóm giá trị. Giữ bộ lọc khi định vị trong Revit. |
| [Grid Get](preview.html#GridGet) | Đặt ngưỡng cạnh hai nhóm trục. Cho phép định vị dòng vượt ngưỡng để kiểm tra. |
| [Offset Wall](preview.html#OffsetWall) | Tách giá trị bù thêm khỏi offset đỉnh. Hiện nguồn và chế độ áp dụng trước khi cập nhật. |
| [Wall Finishing By Room](preview.html#WallFinishingByRoom) | Đặt kiểu nối và chiều cao cạnh danh sách phòng. Hiện lý do với phòng hở biên. |
| [Section for Beam](preview.html#BeamViewSection) | Cho phép cấu hình riêng hai hướng và xem tên phát sinh từ mẫu để nhận ra tên trùng. |
| [Rebar Shape](preview.html#RebarShape) | Minh họa thao tác trong view khi có cấu hình đặt nhanh. Khi cần cấu hình, mở Tùy chọn hình dạng. |
| [Rebar Shape Options](preview.html#RebarShapeOptions) | Đặt lựa chọn kiểu cạnh từng tùy chọn tự động. Hiển thị rõ trạng thái thay thế khi đặt. |
| [Calculate Formwork](preview.html#FormworkManager) | Tách phân tích và ghi tham số. Đổi bộ lọc sẽ yêu cầu phân tích lại trước khi lưu. |
| [Modelling Formwork](preview.html#ModellingFormwork) | Gắn ID với file nguồn để phân biệt cấu kiện liên kết và tấm tạo ra trong mô hình chính. |
| [Create Tiles](preview.html#CreateTiles) | Tách thao tác đặt viên gốc và lát hàng loạt. Đánh dấu phòng thiếu viên định vị. |
| [Excavation](preview.html#Excavation) | Giữ thể tích đào và đắp ở hai cột độc lập. Cho phép truy về vùng và địa hình nguồn. |
| [Catch Changes](preview.html#CatchChanges) | Đối chiếu theo UniqueId. Với phần tử đã xóa, chuyển thao tác định vị sang vị trí cũ. |
| [Export to Excel](preview.html#ExportToExcel) | Tách hai tab Từ bảng thống kê và Từ phần tử. Chỉ cho sắp cột với nguồn phần tử. |
| [Mass By Zone](preview.html#MassByZone) | Hiện đồng thời danh sách Mass và nguồn liên kết. Phân biệt ID trùng giữa các file. |
| [Shaded On Plane](preview.html#ShadedOnPlane) | Hiển thị ngữ cảnh mặt trời của view 3D và mặt phẳng nhận bóng. Báo khi view không phù hợp. |
| [Language](preview.html#LanguageSwitcher) | Các cửa sổ hỗ trợ đa ngôn ngữ sẽ dùng tiếng Việt trong phiên này. Nhấn lại Language để chuyển sang tiếng Anh. |
| [Tool 1 · Debug](preview.html#Tool1) | Hiển thị mỗi mục trên một dòng nhập, tiến độ và kết quả chấm điểm. Chỉ có trong Debug. |
