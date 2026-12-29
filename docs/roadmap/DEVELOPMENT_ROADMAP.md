# VTools Core · Lộ trình phát triển

[Đánh giá và nghiên cứu](CODEBASE_ASSESSMENT.md) · [Backlog](FEATURE_BACKLOG.md) · [10 kế hoạch đầu](INITIAL_FEATURE_PLANS.md)

**Quyết định đề xuất.** Phát hành nhóm kiểm dữ liệu trước, bổ sung ghi có preview, rồi mới đưa phép tính QS và phối hợp link vào các đợt lớn. Một maintainer chỉ theo đuổi một tính năng lớn mỗi lần. Thứ tự dưới đây dành cho MVP. Chưa cam kết ngày phát hành. Trong cùng Level, xét dependency và dữ liệu mẫu sẵn sàng, sau đó User Value, tái sử dụng, chi phí và khả năng mở đường cho việc kế tiếp.

## Phase 1 · Quick Wins

**Thứ tự 1–5.** F01 Missing Parameters → F02 Export UniqueId → F03 Change Filters → F04 Duplicate Values → F05 Export to CSV.

**Đích và đầu ra.** BIM coordinator tìm được trường thiếu và mã trùng, QS nối được dòng xuất với element, reviewer lọc đúng phần thay đổi. Mỗi mục dựa trực tiếp vào module hiện hành. Không có dependency chéo bắt buộc. CSV hoạt động với cột sẵn có khi chưa bật UniqueId.

**Rủi ro và kiểm tra.** Dữ liệu số 0, giá trị chưa gán, parameter trùng tên, phần tử biến mất, CSV đa dòng và report nhiều mã. Đối chiếu chính xác tập ID, số dòng và nội dung xuất với tập chuẩn nhỏ. Dùng kết quả thực đo để xem xét lại điểm Value.

**Phát hành.** Từng tùy chọn riêng trong UI hiện có, có thể phát hành F02 hoặc F03 nếu F01 còn chờ mẫu. Giữ mặc định file cũ. Chưa tách engine.

## Phase 2 · Existing Feature Extensions

**Thứ tự 6–10.** F06 Copy Preview → F07 Batch Edit Parameters → F08 Find & Replace Parameters → F09 Parameter Mapping → F10 Selection Presets.

**Thứ tự 11–16.** F16 Quantity By Zone → F11 Parameter Change History → F12 Color By Parameter → F14 Surface Quantity → F13 Element Coordinates → F15 Tile Waste Report.

**Đích và dependency.** F06 cấp bảng quyết định ghi cho F07/F09, F08 phụ thuộc F07. F10 tận dụng cùng đợt kiểm preset VI/EN. F16 có giá trị cao nhưng cần mẫu mass, link lặp và xác nhận cặp ID long trước khi vào lịch. Lịch cơ sở giả định bộ mẫu sẵn sàng sau F10. F11 dùng bộ lọc F03. F14 chốt mặt gốc để F21 kiểm được sai lệch.

**Rủi ro và kiểm tra.** Thử đổi document, Set lỗi, commit bị từ chối, rollback, hủy ở dòng cuối và Undo. Đối chiếu F11 khi đổi locale. F12 chỉ tô view mới. Với F16 so thể tích hộp chuẩn, cột qua ngưỡng 50%, link xoay, hai instance cùng file, hai ID khác phần cao và trường hợp không có solid. Tách kết quả đo thực và kết quả phân bổ. Với F15 so tổng diện tích viên gốc, phần dùng và hao hụt.

**Phát hành.** Bản đầu gồm preview, tiếp theo các mode ghi sau khi kiểm Undo. Lưu preset có version khi đã kiểm đọc file cũ. Phát hành từng báo cáo hình học riêng, trước tiên chỉ đọc. Tách quy tắc parameter khi F07 có caller thứ hai.

## Phase 3 · Independent Features

**Thứ tự 17–19.** F21 Quantity Verification → F26 Quantity Comparison → F23 Import From Excel.

**Thứ tự 20–26.** F17 Warning Manager → F18 Naming Checker → F19 Batch Rename → F20 Room Validation → F22 Select Intersecting Elements → F24 Auto Numbering → F25 Duplicate Elements.

**Đích và dependency.** Duy trì báo cáo QS truy nguyên tới dòng nguồn. F21 cần F14 và bảng đo do QS duyệt. F26 thêm snapshot số từ F11 và F21. F23 nhận workbook do phiên bản hỗ trợ xuất, yêu cầu F02, F07, metadata document, khóa parameter và baseline từng ô. F17 cùng F01/F04 cấp dữ liệu F18. F24 dùng bước ghi F07. F22 cấp tập ứng viên F25.

**Rủi ro và kiểm tra.** So số gốc trước làm tròn với schedule cùng phạm vi. Đánh dấu không so được khi thiếu đơn vị hoặc đổi quy tắc. Thử import file sai nguồn, dòng lặp, Excel đổi kiểu, công thức, giá trị cũ đã đổi. F19 cần ca hoán đổi hai tên, F20 cần phòng hở và lỗ, F25 cần hai phần tử cùng vị trí khác phase. Đo số cặp trước/sau lọc thô và thời gian trên mẫu thực.

**Phát hành.** Báo cáo QS từng phiên bản. F23 có bản chỉ preview trước quyền ghi. Mở QC theo từng rule có nguồn lỗi và hành động chọn lại. Gộp dữ liệu finding và so sánh trong component nhỏ khi có caller thứ hai.

## Phase 4 · Advanced Features

**Thứ tự 27–30.** F40 Net Concrete Volume → F38 Plastering Quantity → F30 Clash Detection → F33 MEP Opening.

**Thứ tự 31–39.** F32 Grid & Level Compare → F27 Floor Finishing By Room → F28 Section By Element → F31 Element By Room → F34 Excavation Slope → F35 Skirting By Room → F36 Geometry Changes → F39 Create Waterproofing → F29 Batch Create Sheets.

**Đích và dependency.** F40 dựa F21/F25 để tránh trừ giao hai lần. F38 chốt quy tắc lỗ trước F39. F30 dùng F22/F25 và transform đã thử, F33 chỉ đề nghị opening khi đã có cặp tin cậy. F32 kiểm datum. F27 dựa F20, cấp biên cho F35/F39. F31 cần F16/F20. F28 tạo view mẫu cho F29. F34 cần mẫu địa hình theo năm, F36 cần snapshot F11.

**Rủi ro và kiểm tra.** Lập mẫu có lỗ, mặt tiếp xúc, link unloaded, link mirrored, nhiều phase, dầm xiên và đối tượng chạy lại. Kiểm hệ tọa độ bằng điểm chuẩn. Đối chiếu từng cặp giao với danh sách do chuyên gia đánh dấu, thống kê bỏ sót và báo nhầm. Kiểm tên view, phạm vi crop và viewport trùng trên bản in. Mỗi workflow ghi phải có cách nhận diện kết quả cũ và rollback.

**Phát hành.** PoC từng loại host trước khi cho phép tạo. Công bố phạm vi loại phần tử đã thử và trả lý do với loại ngoài phạm vi. Tách truy vấn không gian và phép đo giao khi hai gateway cho cùng kết quả trên bộ chuẩn. Dừng mở rộng nếu phép đo chưa giải thích được sai số.

## Phase 5 · Research & Long-term Features

**Mục tiêu.** Giảm bất định bằng một thử nghiệm mỗi lần. Các mục sau giữ Defer. Thứ tự là hàng đợi nghiên cứu có điều kiện, không tính vào 39 MVP. Mở lại các Level thấp bị hoãn khi có đầu vào, trước khi đầu tư hệ thống dài hạn.

| Thứ tự nghiên cứu | Đầu vào và thử nghiệm | Điều kiện đi tiếp |
|---|---|---|
| F51 → F52 → F57 → F58 | F07/F09, mẫu spec, binding, sheet và view. Thử tính cùng đơn vị, đọc GUID, export một định dạng và khoảng cách giữa hai điểm | Bảo toàn dữ liệu và đơn vị, xác nhận API từng năm, có nhu cầu vượt công cụ sẵn có |
| F47 → F48 → F49 → F55 → F56 | F25/F32/F31/F28, mẫu join, cửa, phòng, bản vẽ. Chụp trạng thái trước và sau khi chạy lại | Giữ quan hệ host, số lượng, ràng buộc và trình bày đã duyệt |
| F53 → F43 → F44 → F54 | F26/F36/F30, BOQ và cặp model đã gán nhãn. Kiểm ánh xạ mã, gợi ý ghép, timeline rồi xuất một issue | QS duyệt tổng, reviewer đo tỷ lệ ghép nhầm, xác định trách nhiệm cập nhật và chuẩn trao đổi |
| F45 → F37 → F41 → F46 | F16/F40/F14/F15 cùng catalog, lịch và tồn kho. Thử một zone, một mặt panel, một dải gạch, một chu kỳ luân chuyển | Chuyên gia xác nhận khả thi và có lợi so phương án thủ công. F46 cần cả F37/F45 |
| F50 → F42 | Bộ mẫu cover do kỹ sư duyệt và chuỗi bóng chuẩn theo giờ | Sai số nằm trong ngưỡng thống nhất trước PoC, xác định được ca ngoài phạm vi |

**Phát hành.** Giữ prototype độc lập đến khi có dữ liệu chuẩn, người phụ trách bảo trì và kết quả lặp lại. Chỉ đưa một MVP qua quy trình phát hành sau khi chấm điểm lại. Chưa lập engine lịch thi công, tối ưu hoặc đồng bộ.

## Thời điểm tách shared components

Các tên dưới đây chỉ phạm vi trách nhiệm. [Bảng module](CODEBASE_ASSESSMENT.md) dẫn tới implementation và giới hạn từng method.

| Component | Nguồn và consumer | Mức tách, thời điểm và đánh đổi |
|---|---|---|
| Parameter Management Engine | ResolveParameter ở Copy, Property Selection và Export. F06/F07/F09/F23 | Từ F06 định nghĩa khóa, lý do bỏ qua và dữ liệu preview. F07 dùng chung quyết định ghi. Ít sai đích, phải duy trì chính sách nghiêm hơn khi ghi so với hiển thị |
| Excel Import/Export Engine | ExportSchedule, ExcelExportService, CatchChangesReportExporter. F02/F05/F23 | Giữ CSV là writer riêng. Khi F23 có workbook mẫu, tách schema và parser DTO có version. Lợi ích là phát hiện file cũ, chi phí là fixture theo locale |
| Geometry Engine | SolidManager, ElementExtensions.GetUnionSolid, TryIntersect của Tiles. F14/F16/F40 | Bọc kết quả Boolean và tolerance ở caller đầu, chỉ dùng chung sau đối chiếu caller thứ hai. Tránh mất lỗi, phải kiểm lại khác biệt fallback |
| Spatial Query Engine | MassByZone.BuildCollector, OffsetWall.GetBoundingBoxCorners. F22/F25/F30/F31 | Tách cặp ID, transform, lọc hộp và xác nhận giao khi F25 dùng lại F22. Giảm số cặp, tăng yêu cầu kiểm cache và link reload |
| Quantity Calculation Engine | CalculateFormwork, ProcessSingleElement. F14/F16/F21/F38/F40 | F21 tách dòng đo gồm nguồn, đơn vị, gross, deduction, net và phiên bản quy tắc. Tái lập phép tính có chi phí quản lý quy ước QS. Giữ rule vật liệu riêng |
| Rule-Based Validation Engine | PropertySelectionValue, ReportLogViewModel và warning F17. F01/F04/F18/F20 | F18 chuẩn hóa finding có rule, severity, ID và lý do. Dùng hàm C# đơn giản để dễ kiểm, hoãn ngôn ngữ biểu thức vì chi phí hỗ trợ |
| Model Comparison Engine | SnapshotModels, CatchChangesSnapshotStore. F11/F26/F36 | F11 liệt kê delta có kiểu. F26 tách so sánh DTO và migration khi có hai nguồn. Tăng truy nguyên, tốn dung lượng và cần đọc baseline cũ |
| View & Documentation Engine | GetUniqueViewName, ConfigureView và CreateColored3DView. F12/F19/F28/F29 | Chia sẻ kiểm tên khi F19 gặp cùng nhu cầu, cấu hình view khi F28 có loại thứ hai. Giảm trùng tên nhưng phải giữ quy tắc reference và dimension riêng |

## Ribbon và đóng góp

Giữ vị trí 13 panel theo [Application.cs](../../VToolsV4/Application.cs). Wall và Formwork đã có hai lệnh mỗi panel. Mười mục đầu đều là tùy chọn, tab hoặc hành động trên kết quả. F01/F04/F10 thuộc Selection, F02/F05 thuộc Export, F03 thuộc Changes, F06–F09 thuộc Parameters. Khi F23 có import, thêm hành động trong Export theo workbook nguồn. Với F17/F18 chỉ mở một điểm vào Quality nếu người dùng cần chạy độc lập nhiều rule. Tương tự với Documentation cho F19/F29 và Coordination cho F30/F33. Kiểm khả năng tìm lệnh, nhãn VI/EN và thu gọn ở màn hình hẹp trước khi thêm panel. Giữ Tools ở Debug.

| Người đóng góp | Phần việc có thể giao | Bằng chứng cần bàn giao |
|---|---|---|
| Good first issue | F03 nhãn và bộ lọc Deleted | Ảnh hai ngôn ngữ, ca không có kết quả |
| Beginner contributor | F02 cờ hiển thị và header | Workbook cũ và mới, tổ hợp cờ |
| Intermediate contributor | F05 writer, F08 thay chuỗi | Mẫu round-trip và ca chuỗi biên |
| Experienced Revit API developer | F16 cặp ID, F22 giao, F30 transform | RVT tối giản, tập ID chuẩn và số đo |
| Domain expert | F21/F38/F40 quy tắc QS | Bảng tính tay, đơn vị, ngưỡng và ngoại lệ |
| Core maintainer | F06/F07 transaction, F23 schema, điều phối release | Kết quả rollback, đọc file cũ và ma trận sáu năm |

## Executive summary

- **5 việc đơn giản nhất** gồm F02 Export UniqueId và F03 Change Filters (XS), F01 Missing Parameters, F04 Duplicate Values và F05 CSV (S). F01 đứng đầu lịch vì phát hiện dữ liệu thiếu trước khi xuất.
- **5 mục giá trị cao** chọn trong nhóm 5/5 theo độ phủ workflow và khả năng mở đường gồm F01 Missing Parameters, F06 Copy Preview, F07 Batch Edit, F16 Quantity By Zone và F21 Quantity Verification. Hai mục QS cần dữ liệu chuẩn trước khi cam kết.
- **5 mục tận dụng code tốt nhất** gồm F01 Missing Parameters, F02 Export UniqueId, F03 Change Filters, F06 Copy Preview và F04 Duplicate Values. Bốn mục đầu đạt 5/5, F04 được chọn trong nhóm 4/5 vì đã có sẵn tập ID theo giá trị.
- **Ưu tiên dùng chung** cho định danh parameter và preview trước, tiếp đến là dòng đo QS có nguồn và trạng thái Boolean, rồi truy vấn không gian. Chỉ tách parser workbook khi F23 có mẫu nhập.
- **Chưa triển khai** F37 và F41–F58 khi thiếu điều kiện ở Phase 5. Loại F59/F60 trùng thao tác native và F61 vì thiếu chuẩn CAD.
- **Thứ tự khuyến nghị** bắt đầu F01 → F02 → F03 → F04 → F05, tiếp F06 → F07 → F08 → F09 → F10. Sau đó ưu tiên báo cáo zone và mặt, kiểm QS, đối chiếu snapshot, nhập có preview rồi mới mở rộng hình học liên mô hình.
