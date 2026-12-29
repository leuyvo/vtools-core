# Feature backlog · VTools Core

[Hiện trạng và nguồn](CODEBASE_ASSESSMENT.md) · [Thứ tự phát hành](DEVELOPMENT_ROADMAP.md) · [Chi tiết F01–F10](INITIAL_FEATURE_PLANS.md)

87 ý tưởng ban đầu và 5 đề xuất bổ sung được quy về 61 quyết định theo đầu vào hoặc đầu ra chung. ID cố định. Đọc **Recommended Order** để xếp lịch. Dấu — dành cho 19 mục Defer và 3 Reject. Merge dùng chung workflow, các phần sau mũi tên được xét lại khi MVP có kết quả. Extend bổ sung vào tool đã có. New cần workflow riêng. Refactor chỉ tính trong feature sử dụng nó.

## Cách đọc ước lượng

- User Value từ 1 (trùng tác vụ sẵn có) tới 5 (lặp nhiều, giảm kiểm tay hoặc rủi ro sai dữ liệu cho nhiều vai trò). Mức 3 hữu ích cho một nhóm. Ước lượng dựa trên quy trình ở [khảo sát](CODEBASE_ASSESSMENT.md), chưa có telemetry.
- Complexity Level ghi **MVP → đầy đủ**. 1 dùng trực tiếp dữ liệu có sẵn, 2 mở rộng workflow, 3 có logic riêng hoặc phối hợp nhiều bước, 4 có hình học, link hoặc độ chính xác cao, 5 cần nghiên cứu. Tính cả UI, transaction, tải mô hình, edge case, sáu bản API và kiểm thử. Level 1 có thể nằm trong module cũ. Mô tả trước mũi tên xác định phạm vi chấm.
- Code Reusability từ 1 (chỉ khung lệnh), 3 (có phần thu thập hoặc xuất), đến 5 (đã có DTO và gần đủ pipeline). Maintenance Cost từ 1 (logic thuần ổn định), 3 (phải duy trì mẫu và adapter), tới 5 (nhiều host, tiêu chuẩn hoặc ràng buộc hình học). Mức 2 và 4 nằm giữa hai mốc liền kề.
- Dependencies ghi điểm D1–D5 và điều kiện chính. D1 có sẵn, D2 cần điều chỉnh nội bộ, D3 cần một feature trước, D4 nhiều đầu vào, D5 cần PoC hoặc dữ liệu chuyên gia. Tên module/method tra tại [bảng hiện trạng](CODEBASE_ASSESSMENT.md). D5 và Level 5 có độ bất định cao, Level 2–4 trung bình, Level 1 thấp. Với Reject, điểm tính theo giả định vẫn tự xây.
- Estimated Effort cho MVP của một maintainer quen code, tính theo ngày công gồm UI song ngữ, xử lý lỗi, tài liệu và kiểm tra, chưa tính thời gian chờ môi trường hoặc chuyên gia. XS ≤1, S >1–3, M >3–7, L >7–15, XL >15 cần chia nhỏ. Với nghiên cứu, chỉ duyệt thí nghiệm đầu tiên trước khi ước lượng lại.

| ID | Group | Feature | Description | Action | User Value | Complexity Level | Code Reusability | Maintenance Cost | Dependencies | Estimated Effort | Recommended Order |
|---|---|---|---|---|---|---|---|---|---|---|---|
| F01 | QC | Missing Parameters | Tách thiếu và trống trong selection → bộ quy tắc nhiều trường | Extend | 5 | 1 → 2 | 5 | 1 | D1 · PropertySelection | S | 1 |
| F02 | Data | Export UniqueId | Thêm khóa text vào Excel → manifest nguồn | Extend | 5 | 1 → 2 | 5 | 1 | D1 · ExportRow | XS | 2 |
| F03 | Changes | Change Filters | Lọc trạng thái và mã → bộ lọc lưu lại | Extend | 4 | 1 → 2 | 5 | 1 | D1 · ReportElementItem | XS | 3 |
| F04 | QC | Duplicate Values | Trùng mã text theo category → khóa ghép | Extend | 4 | 1 → 2 | 4 | 1 | D1 · BuildParameterValues | S | 4 |
| F05 | Data | Export To JSON/CSV | CSV cho selection → JSON có schema | Extend | 4 | 1 → 2 | 4 | 2 | D1 · ExportSchedule | S | 5 |
| F06 | Data | Copy Preview | Xem trước text, phát hiện xung đột → mọi StorageType | Extend | 5 | 2 → 3 | 5 | 2 | D2 · CopyParameter | M | 6 |
| F07 | Data | Batch Edit Parameters | Gán text instance → nhiều kiểu và type impact | Extend | 5 | 2 → 3 | 4 | 2 | D3 · F06 | M | 7 |
| F08 | Data | Find & Replace Parameters | Thay chuỗi literal trong batch → mẫu có điều kiện | Merge | 5 | 2 → 3 | 4 | 2 | D3 · F07 | S | 8 |
| F09 | Data | Parameter Mapping / Transfer Parameters | Lưu cặp Copy theo GUID → chuyển giữa bộ dữ liệu | Extend | 4 | 2 → 3 | 4 | 2 | D3 · F06 | M | 9 |
| F10 | Selection | Selection Presets / Advanced Selection | Lưu bộ điều kiện hiện có → nhóm toán tử lồng | Extend | 4 | 2 → 3 | 4 | 2 | D2 · PropertySelection | M | 10 |
| F11 | Changes | Parameter Change History | Liệt kê mọi delta giữa hai snapshot → chuỗi baseline | Extend | 4 | 2 → 3 | 4 | 2 | D3 · F03 | M | 12 |
| F12 | Selection | Color By Parameter | Tạo view riêng theo nhóm text → legend và cập nhật | Extend | 4 | 2 → 3 | 4 | 3 | D2 · PropertySelection | M | 13 |
| F13 | Spatial | Element Coordinates | Điểm nội bộ và đơn vị → tọa độ shared | Extend | 3 | 2 → 3 | 4 | 2 | D2 · GridGet | S | 15 |
| F14 | QS | Surface Quantity | Bảng mặt phẳng gốc theo hướng → mặt phơi thực | Extend | 4 | 2 → 4 | 4 | 3 | D2 · FormworkManager | M | 14 |
| F15 | Construction | Tile Waste Report | Thống kê viên cắt theo loại → nhóm phần dư tái dùng | Extend | 3 | 2 → 4 | 4 | 3 | D2 · CreateTiles | M | 16 |
| F16 | QS | Quantity By Zone / Element By Zone | Báo cáo giao và sai lệch trước tạo khối → nhiều zone chồng | Extend | 5 | 2 → 4 | 4 | 3 | D4 · MassByZone, cặp ID long, mẫu link lặp | M | 11 |
| F17 | QC | Warning Manager | Nhóm warning và chọn đối tượng → theo dõi tồn đọng | New | 4 | 3 → 3 | 4 | 2 | D2 · GetWarnings A5 | M | 20 |
| F18 | QC | Naming Checker / Model Health Report | Tổng hợp lỗi theo quy tắc đặt tên → profile dự án | Merge | 4 | 3 → 4 | 4 | 3 | D4 · F01, F04, F17 | M | 21 |
| F19 | Docs | Batch Rename | Đổi tên view có preview va chạm → sheet và type | New | 4 | 3 → 3 | 4 | 3 | D2 · GetUniqueViewName | M | 22 |
| F20 | QC | Room Validation | Báo phòng thiếu biên, diện tích, số trùng → kiểm link | Extend | 4 | 3 → 4 | 4 | 3 | D2 · BuildRoomWorkItem | M | 23 |
| F21 | QS | Quantity Verification | So diện tích với bảng chuẩn cùng phạm vi → nhiều công thức | New | 5 | 3 → 4 | 4 | 3 | D4 · F14, quy tắc QS | L | 17 |
| F22 | Selection | Select Intersecting Elements | Chọn giao host có xác nhận solid → link và clearance | Extend | 4 | 3 → 4 | 4 | 3 | D2 · CollectIntersectingStructure | M | 24 |
| F23 | Data | Import From Excel | Workbook có baseline text và preview → ánh xạ workbook ngoài | Extend | 5 | 3 → 5 | 4 | 4 | D4 · F02, F07, ClosedXML, baseline từng ô | L | 19 |
| F24 | Data | Auto Numbering | Thứ tự chọn tường minh, phát hiện trùng → đường đi không gian | Merge | 4 | 3 → 4 | 4 | 3 | D3 · F07 | M | 25 |
| F25 | QC | Duplicate Elements / Overlapping Elements | Cùng type và vị trí là ứng viên → giao thể tích có ngưỡng | New | 4 | 3 → 4 | 3 | 4 | D3 · F22 | L | 26 |
| F26 | QS | Quantity Comparison | So snapshot QS đã chuẩn hóa → giải thích theo zone | Merge | 5 | 3 → 4 | 4 | 3 | D4 · F11, F21 | L | 18 |
| F27 | Arch | Floor Finishing By Room | Sàn phòng phẳng gồm lỗ → biên link và cao độ biến thiên | Extend | 4 | 4 → 5 | 4 | 4 | D5 · F20, PoC vòng kín | L | 32 |
| F28 | Docs | Section By Element / Batch Create Views | Mặt cắt cột thẳng → nhiều loại view | Extend | 4 | 4 → 5 | 4 | 4 | D5 · BeamViewSection, PoC trục | L | 33 |
| F29 | Docs | Batch Create Sheets / Auto Place Views / Align Viewports | Tạo sheet và đặt tại điểm chuẩn → chống chồng và căn lưới | New | 4 | 4 → 5 | 3 | 4 | D4 · F28, mẫu title block | L | 39 |
| F30 | Coord | Clash Detection / Clearance Check | Danh sách cặp host/link có dấu vết → khoảng hở theo hệ | Merge | 5 | 4 → 5 | 3 | 4 | D5 · F22, F25, PoC transform | L | 29 |
| F31 | Spatial | Element By Room / Select By Room/Zone | Điểm đại diện trong phòng hoặc zone → phần tử xuyên biên | Merge | 4 | 4 → 5 | 3 | 4 | D4 · F20, F16 | L | 34 |
| F32 | Coord | Grid & Level Compare / Level Consistency | Lệch cao độ và trục thẳng host/link → trục cong | Extend | 4 | 4 → 4 | 4 | 3 | D5 · GridGet, PoC datum | L | 31 |
| F33 | Coord | MEP Opening / Structural Opening / Wall Opening From Link / Opening Management | Đề nghị lỗ xuyên tường có khóa nguồn → duyệt, tạo và cập nhật | Merge | 5 | 4 → 5 | 3 | 5 | D5 · F30, PoC host | XL | 30 |
| F34 | Construction | Excavation Slope / Surface Slope Analysis | Đo dốc tam giác → tạo mái theo profile được duyệt | Extend | 4 | 4 → 5 | 3 | 4 | D4 · Excavation, mẫu địa hình | L | 35 |
| F35 | Arch | Skirting By Room / Ceiling By Room | Len chân tường trừ cửa → trần theo vòng biên | Merge | 4 | 4 → 5 | 3 | 4 | D5 · F27, PoC cửa | L | 36 |
| F36 | Changes | Geometry Changes | So chữ ký thể tích và mặt → xác định vùng biến dạng | Extend | 4 | 4 → 5 | 3 | 4 | D4 · F11, mẫu biến dạng | L | 37 |
| F37 | Construction | Formwork Panel Layout | Thử chia mặt chữ nhật → góc và phụ kiện | Defer | 5 | 5 → 5 | 2 | 5 | D5 · F14, catalog panel | XL | — |
| F38 | QS | Plastering Quantity / Painting Quantity / Masonry Quantity | Vữa và sơn theo mặt → khối xây theo lớp vật liệu | Merge | 5 | 4 → 5 | 3 | 4 | D4 · F21, quy tắc trừ lỗ | L | 28 |
| F39 | Arch | Create Waterproofing / Waterproofing Quantity | Diện tích sàn và chân tường → tạo lớp và xử lý góc | Merge | 4 | 4 → 5 | 3 | 4 | D4 · F27, F38 | L | 38 |
| F40 | QS | Net Concrete Volume | Kiểm phần giao dầm cột → thứ tự trừ đa cấu kiện | Extend | 5 | 4 → 5 | 3 | 4 | D4 · F21, F25 | L | 27 |
| F41 | Construction | Tile Cutting Optimization | Thử xếp dải một chiều → tối ưu hai chiều có hao hụt | Defer | 3 | 5 → 5 | 3 | 5 | D5 · F15, quy tắc cắt | XL | — |
| F42 | Spatial | Sun Exposure Analysis | Lấy mẫu một ngày → mùa và vật cản | Defer | 3 | 5 → 5 | 3 | 5 | D5 · ShadedOnPlane, PoC thời gian | XL | — |
| F43 | Changes | Spatial Element Matching / Linked Model Mapping | Gợi ý ghép khi đổi ID → nhiều file và độ tin cậy | Defer | 4 | 5 → 5 | 2 | 5 | D5 · F36, dữ liệu gán nhãn | XL | — |
| F44 | Changes | Revision Timeline / Change Impact Analysis | Timeline snapshot → đồ thị ảnh hưởng hồ sơ | Defer | 4 | 5 → 5 | 3 | 5 | D5 · F26, F43 | XL | — |
| F45 | Construction | Pour Zone / Construction Joint | Thử phân đợt đổ → đề nghị mạch ngừng | Defer | 4 | 5 → 5 | 3 | 5 | D5 · F16, F40, chuyên gia | XL | — |
| F46 | Construction | Formwork Reuse Planning / Construction Sequence / Progress Tracking | Đối chiếu đợt với tồn kho → mô phỏng luân chuyển | Defer | 4 | 5 → 5 | 2 | 5 | D5 · F37, F45, dữ liệu tiến độ | XL | — |
| F47 | Structure | Auto Join Geometry / Unjoined Elements | Báo cặp chưa join → tự join có rollback | Defer | 4 | 4 → 5 | 3 | 5 | D4 · F25, quy tắc ưu tiên | L | — |
| F48 | Structure | Split Wall By Levels / Split Wall Layers / Split Column By Levels | Mô phỏng chia theo tầng → bảo toàn insert, layer và ràng buộc | Defer | 4 | 4 → 5 | 2 | 5 | D5 · OffsetWall, PoC host | XL | — |
| F49 | Structure | Column Alignment / Beam End Adjustment | Báo lệch trục → sửa đầu dầm có constraint | Defer | 3 | 4 → 5 | 2 | 4 | D4 · F32, mẫu liên kết | L | — |
| F50 | Structure | Concrete Cover Check | Đo mẫu một loại thép → kiểm nhiều cấu hình | Defer | 4 | 5 → 5 | 2 | 5 | D5 · PoC rebar và tiêu chuẩn | XL | — |
| F51 | Data | Calculate Parameters | Phép tính cùng đơn vị → biểu thức có kiểm kiểu | Defer | 4 | 3 → 5 | 3 | 4 | D5 · F07, PoC spec | L | — |
| F52 | Data | Parameter Manager | Kiểm kê GUID → đổi binding có bảo toàn dữ liệu | Defer | 3 | 3 → 5 | 2 | 4 | D5 · F09, PoC binding | L | — |
| F53 | QS | BOQ Generator | Ánh xạ một mẫu BOQ → thư viện định mức | Defer | 4 | 5 → 5 | 2 | 5 | D5 · F26, bộ mã QS | XL | — |
| F54 | Coord | BCF Issue Management | Thử xuất issue → đồng bộ hai chiều | Defer | 3 | 5 → 5 | 2 | 5 | D5 · F30, PoC BCF | XL | — |
| F55 | Arch | Room From Linked Model | So vị trí phòng → tạo và cập nhật phòng host | Defer | 3 | 4 → 5 | 3 | 4 | D5 · F31, PoC phase | L | — |
| F56 | Docs | Room Elevations / Auto Tag / Auto Dimension | Thử một elevation có tag → bố trí kích thước không chồng | Defer | 4 | 4 → 5 | 3 | 5 | D4 · F28, F31, mẫu bản vẽ | XL | — |
| F57 | Docs | Batch Export | Một tập sheet PDF → DWG và preset | Defer | 4 | 3 → 5 | 3 | 4 | D5 · PoC từng format và năm | L | — |
| F58 | Spatial | Spatial Distance / View Coverage | Đo khoảng cách điểm → vùng nhìn có che khuất | Defer | 3 | 3 → 5 | 2 | 4 | D5 · F13, PoC visibility | L | — |
| F59 | Selection | Select Similar | Cùng type → phạm vi view hoặc project đã có | Reject | 1 | 1 → 1 | 5 | 1 | D1 · Native Select All Instances | XS | — |
| F60 | Selection | Section Box By Selection | Cô lập lựa chọn → trùng thao tác 3D | Reject | 1 | 1 → 1 | 4 | 1 | D1 · Native Selection Box | XS | — |
| F61 | Structure | Generate Model From CAD | Thử line thành tường → suy nhiều loại đối tượng quá tốn công | Reject | 2 | 5 → 5 | 1 | 5 | D5 · Thiếu chuẩn layer và corpus | XL | — |

## Căn cứ tái sử dụng và quyết định hoãn

- F01–F10 có [kế hoạch riêng](INITIAL_FEATURE_PLANS.md). F02, F03, F04, F06 và F15 là đề xuất bổ sung từ các điểm thiếu trong pipeline. Duplicate Values bắt lỗi mã nghiệp vụ, F25 kiểm vật thể trong không gian.
- F11/F36/F43/F44 dùng CreateChangedReportElement và SnapshotLocation. Cần schema có version, bộ mẫu phần tử đổi ID và thống kê ghép sai trước khi suy tác động. F12 tham khảo ApplyOverrides của Catch Changes, F13 dùng nhánh LocationPoint trong CalculateGridLocation của Grid Get, F58 cần xác định điểm nhìn.
- F14/F21/F38/F39/F40/F53 dựa trên CalculateFormwork, GetIntersectionFormworkArea và TryGetParameterDouble. Khóa quy tắc đo, đơn vị, làm tròn, phần trừ trước khi so tổng. F15/F41 dùng GenerateTiles và TryIntersect. F16/F31/F45 dùng BuildCollector và ProcessSingleElement. F37/F46 dùng CreateWorkItems nhưng thiếu catalog, tồn kho và thời gian thực tế.
- F17/F18 cần dữ liệu warning lưu được và báo cáo theo nhóm. F19/F28/F29/F56 tham khảo ConfigureView, GetUniqueViewName và CreateDimensions. Chưa có bộ bố trí sheet chung. F57 cần kiểm từng định dạng. F20/F27/F35/F55 dùng ResolveBoundaryHost và MergeCollinearSegments, kiểm phòng không khép kín và phase trước tạo mới.
- F22/F25/F30/F33/F47 dùng lọc thô từ BuildCollector và kiểm sâu từ HasDeepIntersection. F54 thiếu định danh issue qua vòng đời. F32/F49 dùng ClosestGrid. F48 bị giới hạn bởi khôi phục host trong TryEditWallProfile. F50 chưa có luồng đọc rebar trong các tool đăng ký. F34 dùng GetTopFaceMeshes. F42 dựa trên GetSunDirection.
- F23/F24/F51/F52 tận dụng ResolveParameter và HasCompatibleDoubleUnit. Ghi phải kiểm spec và binding riêng. F26 cần snapshot số gốc, vì ValueString có thể đổi theo locale. F59–F60 có bằng chứng native ở [đánh giá](CODEBASE_ASSESSMENT.md). Chỉ xét lại F61 khi có một chuẩn layer, tập CAD đại diện và ngưỡng chấp nhận lỗi.
