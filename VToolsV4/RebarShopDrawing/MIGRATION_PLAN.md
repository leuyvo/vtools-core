# Kế hoạch chuyển Rebar Shop Drawing từ VTools v2 sang VTools Core

Branch triển khai `feature/rebar-shop-drawing`.

## 1. Mục tiêu và trạng thái

Chuyển hai công cụ Rebar Shape và Rebar Image của VTools v2 sang kiến trúc C#/WPF của VTools Core. Giữ các nghiệp vụ đang sử dụng, cải thiện những lỗi đã nhận diện và sử dụng lại hạ tầng Core.

Khảo sát mã nguồn đã hoàn thành ngày 20/12/2026. Nghiệp vụ tại mục 4 đã được người dùng thống nhất. Kế hoạch triển khai chi tiết nằm tại mục 8. Tại thời điểm khảo sát chưa tạo mã nguồn module, sửa ribbon, build hoặc chạy tính năng trong Revit. Xem trạng thái triển khai ở mục 11.

## 2. Nguồn tham chiếu

Mã nguồn V2 nằm tại:

```text
C:\Users\leuyv\source\repos\leuyvo\VTools\LUV_Revit_Tools_v2\Rebar_Shop_Drawing\
```

| File V2 | Nội dung cần tham khảo |
| --- | --- |
| `Create_Rebar_Shape.cs` | Chọn Rebar và điểm đặt, đọc shape parameters, tạo Detail Curve, TextNote, Tag, Group, làm tròn và chế độ 1 Click |
| `Create_Rebar_Shape_Form.cs` | Tùy chọn Line Style, Text Type, Tag Type, khoảng cách, group, xóa shape cũ và cấu hình XML |
| `Create_Rebar_Shape_Options.cs`, `Create_Rebar_Shape_Options_Form.cs` | Tùy chọn bật/tắt 1 Click |
| `Create_Rebar_Image.cs` | Entry point, kiểm tra dự án đã lưu, thư mục ảnh và xử lý failures |
| `Create_Rebar_Image_Form.cs` | Chọn thép, tạo bảng dữ liệu, thuật toán render PNG, Apply, Reload, preview và cấu hình |
| `Classes.cs` | `FamilyTag`, `RebarImage`, `CurveAndText`, bộ xử lý failures |
| Các file `*.Designer.cs` | Nhãn, lựa chọn, giá trị mặc định và giới hạn nhập liệu của giao diện cũ |
| Các file `*_Progress_Form.cs` | Hiển thị tiến độ tạo, áp dụng và tải lại ảnh |

Các phụ thuộc bên ngoài thư mục tính năng cần tham khảo trong repository VTools v2:

- `LUV_Revit_Tools_v2/_Startup/App.cs` và `Settings.cs` cho ribbon, icon và đường dẫn cấu hình.
- `LUV_Revit_Tools_v2_Helper/Extension/Element_Extension_Methods.cs` cho `GetImagePath`, `SetImagePath`, `HasImageValue`, `HasValidImage` và `ToParameterMapList`.
- `LUV_Revit_Tools_v2_Helper/Extension/Parameter_Extension_Methods.cs` cho `AsDoubleInProjectUnit` và `ToReadableValue`.
- `LUV_Revit_Tools_v2_Helper/Extension/Document_Extension_Methods.cs` cho `GetFolderPath`.
- `LUV_Revit_Tools_v2_Language/lang/vi` và `lang/en` cho bản dịch Create Rebar Shape và Create Rebar Image.
- `LUV_Common_Lib_NETF` được V2 sử dụng cho extension số, thao tác ảnh và một số utility.

Tài liệu và module mẫu của VTools Core:

- [Hướng dẫn chuyển chức năng](../FEATURE_MIGRATION_PROMPT.md)
- [Kiến trúc VTools Core](../ARCHITECTURE.md)
- [Hạ tầng Core](../Core/README.md)
- [BeamViewSection](../BeamViewSection/README.md) cho gateway, lựa chọn đối tượng, settings store, báo cáo và composition.
- [CopyParameter](../CopyParameter/README.md) cho cách đọc, định danh và hiển thị parameter.
- [Hướng dẫn ProgressView](../Core/Views/PROGRESS_USAGE.md)
- [Hướng dẫn bản địa hóa WPF](../../docs/ai/skills/localize-wpf-views/SKILL.md)

## 3. Nghiệp vụ hiện tại

### 3.1. Rebar Shape

1. Người dùng chọn Line Style, Text Type, Tag Type và các tùy chọn ghi kích thước, khoảng cách, tạo tag, group và xóa shape cũ.
2. Chọn một Rebar trong view và chọn điểm đặt hình dạng.
3. Lấy centerline curves, thông số RebarShape, chiều dài đoạn chính, chiều dài hook và quy tắc làm tròn.
4. Tạo hình dạng bằng Detail Curve, ghi kích thước bằng TextNote và tạo IndependentTag nếu được bật.
5. Nếu bật Group, các nét vẽ và TextNote được gom thành Detail Group. V2 đặt tên group theo mẫu `Rebar Shape and Detail of <ElementId>`. Tag được tạo riêng.
6. Người dùng tiếp tục chọn Rebar và điểm đặt cho đến khi nhấn Esc.

Chế độ 1 Click sử dụng các tùy chọn đã lưu khi chúng hợp lệ trong dự án hiện tại. Nếu cấu hình thiếu hoặc không hợp lệ, chuyển về giao diện tùy chọn. V2 chặn view 3D và tạo sketch plane tạm thời khi view chưa có mặt phẳng làm việc.

V2 lưu tùy chọn trong `Create_Rebar_Shape/Settings/_settings.xml`, trạng thái 1 Click trong `Create_Rebar_Shape/Settings/_settingsGlobal.xml` dưới thư mục add-in người dùng.

### 3.2. Rebar Image

| Thao tác | Hành vi V2 |
| --- | --- |
| Chọn thép | Rebar đang chọn, Rebar thuộc Host đang chọn hoặc Rebar thuộc các category Host được chọn |
| Category Host | Structural Foundation, Structural Framing, Structural Columns, Walls, Floors |
| Liệt kê | ElementId, tên Host, category Host, trạng thái ảnh, các parameter Rebar do người dùng chọn |
| Bỏ qua ảnh có sẵn | Loại khỏi danh sách những Rebar đã có giá trị parameter Image khi bật tùy chọn tương ứng |
| Tạo hình | Sinh file PNG cho từng Rebar, có nét thép và nội dung kích thước |
| Tùy chỉnh | Chiều rộng tối đa, chiều cao tối đa, cỡ chữ, độ dày nét |
| Preview | Hiển thị ảnh của dòng đang chọn, double-click để mở hoặc sửa ảnh bằng Paint |
| Lọc | Tìm theo ID, tên Host, category |
| Apply | Import ảnh vào Revit dưới dạng ImageType, gán vào parameter `BuiltInParameter.ALL_MODEL_IMAGE` |
| Overwrite | Cho phép tạo lại và thay thế ảnh của Rebar đã có ảnh |
| Reload | Chọn thư mục, tìm file theo ElementId và tải lại ảnh đã được gán trong Revit |

Ảnh được lưu tại `<thư mục dự án>/Project Content/Rebar Images/<ElementId>.png`. V2 yêu cầu dự án đã lưu để xác định thư mục.

V2 tạo ảnh nền trắng, nét đỏ, chữ Arial đậm màu đen. Thuật toán đọc curve và kích thước từ Revit, chiếu lên mặt phẳng 2D, chuẩn hóa kích thước, xoay khi cần và bố trí nhãn. Đối với thanh có các đoạn chênh lệch lớn, V2 tạm thay đổi một số shape parameters để hình thống kê dễ đọc rồi rollback. Nội dung kích thước được lấy trước khi thay đổi hình học.

File cấu hình nằm tại `Create_Rebar_Image/Settings/_settings.xml`. Trạng thái V2 phân biệt đã có ảnh, thiếu file ảnh, chưa tạo, tạo thành công và lỗi.

## 4. Quyết định nghiệp vụ

### 4.1. Hình học và kích thước đã thống nhất

Áp dụng các quy tắc dùng chung cho Rebar Shape và Rebar Image.

| Nội dung | Quyết định |
| --- | --- |
| Đơn vị | Người dùng chọn đơn vị hiển thị, mặc định mm. Ghi nhớ lựa chọn cho lần sử dụng sau. |
| Rebar Set | Một hình cho mỗi set, lấy hình học của thanh đầu tiên thực tế tồn tại. Đọc giá trị của các thanh thực tế tồn tại trong set. |
| Rebar Set biến thiên | Đoạn hoặc hook có cùng kích thước hiển thị một giá trị. Nếu kích thước thay đổi, hiển thị khoảng Min–Max của chính đoạn hoặc hook đó, ví dụ `1000–1800`. |
| Shape nghiêng so với view | Xoay hình thép đồng phẳng về mặt phẳng view, giữ kích thước và tỷ lệ thực tế. |
| Multiplanar | Giữ phạm vi xử lý V2, lấy phần hình học đồng phẳng chính theo `MultiplanarOption.IncludeOnlyPlanarCurves`. Chưa phát triển thuật toán biểu diễn toàn bộ hình học nhiều mặt phẳng. |
| Nhiều constraint trên một segment | Ưu tiên tham số chiều dài dọc theo segment. Nếu có nhiều constraint chiều dài cùng phương hợp lệ, lấy giá trị lớn nhất. Bỏ qua constraint góc khi chọn chiều dài. Báo rõ trường hợp không xác định được kích thước phù hợp. |

Revit hỗ trợ đọc giá trị parameter theo vị trí thanh bằng `Rebar.GetParameterValueAtIndex`. Khi xử lý set biến thiên, cần ghép cùng segment và cùng tham số giữa các thanh trước khi xác định Min–Max. Ví dụ cạnh bên của thép U giữ nguyên `300`, còn đáy biến thiên hiển thị `1000–1800`.

Tham chiếu tài liệu Autodesk:

- [Rebar API — Distribution type](https://help.autodesk.com/cloudhelp/2024/ENU/Revit-API/files/Revit_API_Developers_Guide/Discipline_Specific_Functionality/Structural_Engineering/Structural_Model_Elements/Reinforcement/Revit_API_Revit_API_Developers_Guide_Discipline_Specific_Functionality_Structural_Engineering_Structural_Model_Elements_Reinforcement_Rebar_html.html).
- [Rebar Bending Details Parameters](https://help.autodesk.com/cloudhelp/2025/ENU/RevitLT-DocumentPresent/files/GUID-D2971C09-40E7-47A9-8769-92362948DCD4.htm).
- [RebarShapeSegment](https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/4fd9ba08-b5a3-39c8-9666-fc0a105615c6.htm).

### 4.2. Rebar Shape — đã thống nhất

| Nội dung | Quyết định |
| --- | --- |
| Phạm vi dạng thép | Thép thẳng, uốn, đai, hook, Arc và FreeForm đồng phẳng khi có thể đọc hình học và kích thước đáng tin cậy. Coupler ngoài phạm vi. Multiplanar theo mục 4.1. |
| Tùy chọn | Giữ Line Style, Text Type, Tag Type, Auto Dimension, khoảng cách, Auto Tag, Group và xóa hình cũ. Các type chỉ bắt buộc khi tùy chọn tương ứng được bật. |
| Thao tác | Chọn Rebar, chọn điểm đặt, tạo hình rồi lặp lại đến Esc. Giữ hình học thực tế. |
| Group | Group chứa Detail Curve và TextNote. IndependentTag giữ riêng như V2. |
| Xóa hình cũ | Khi bật, chỉ thay thế các hình do công cụ tạo cho cùng Rebar trong view hiện tại, kể cả khi hình không được group. Thay thế tag do Core tạo cùng hình. Nhận diện group V2 theo tên `Rebar Shape and Detail of <ElementId>` và chỉ xóa instance ở view hiện tại. Giữ tag V2 khi không xác định chắc chắn quan hệ với hình cũ. |
| 1 Click | Dùng cấu hình đã lưu khi hợp lệ. Mở tùy chọn khi thiếu cấu hình hoặc type cần dùng không tồn tại. |
| Hủy và Undo | Mỗi lần đặt hình là một bước Undo. Nếu không tạo được hình đầy đủ, rollback lần đặt đó (bao gồm thao tác xóa hình cũ). Esc giữ các hình đã hoàn thành. |

### 4.3. Rebar Image — đã thống nhất

| Nội dung | Quyết định |
| --- | --- |
| Chọn và liệt kê Rebar | Giữ ba phương thức chọn Rebar, Host, Category Host và các category V2. Mỗi Rebar ElementId có một dòng và một file PNG. Giữ parameter tùy chọn, tìm kiếm, preview và mở file chỉnh sửa. |
| Kiểu ảnh | Giữ nền trắng, nét đỏ, chữ đen đậm và rút gọn tỷ lệ như V2. Kích thước hiển thị lấy từ dữ liệu gốc. Cấu hình chiều rộng, chiều cao, cỡ chữ, độ dày nét áp dụng ngay khi tạo PNG. |
| Thư mục PNG | Mặc định `<thư mục dự án>/Project Content/Rebar Images/<ElementId>.png` như V2. Cho chọn thư mục riêng khi nhiều dự án dùng chung thư mục hoặc dự án workshared/cloud. Dự án chưa lưu cần chọn thư mục riêng nếu muốn tạo ảnh. |
| Bỏ qua ảnh có sẵn | Khi bật, bỏ khỏi danh sách Rebar đã có giá trị parameter Image, theo V2. |
| Overwrite | Khi tắt, chỉ tạo và Apply cho Rebar chưa có ảnh. Nếu file PNG đích đã tồn tại nhưng chưa gán trong Revit, cho phép sử dụng file đó để Apply. Khi bật, cho phép tạo lại PNG và thay thế ảnh đã gán. Kiểm tra trạng thái hiện tại trước khi Apply. |
| Create Images | Chỉ tạo PNG, cập nhật trạng thái và preview. |
| Apply | Import PNG và gán ImageType vào `ALL_MODEL_IMAGE`. Cho phép chỉnh sửa PNG trước khi Apply. Giữ nguyên ảnh của phần tử khác đang dùng chung ImageType. |
| Reload | Chọn thư mục, đọc `<ElementId>.png` cho Rebar đã được gán ảnh. Nếu nhiều phần tử đang dùng chung ImageType, tách tham chiếu khi cần để chỉ cập nhật đối tượng được xử lý. Thiếu file báo lỗi từng Rebar và giữ ảnh đang gán. |
| Trạng thái | Cập nhật bảng sau Create Images, Apply, Reload. Phân biệt chưa có ảnh, đã gán, thiếu file nguồn, PNG đã tạo/chưa Apply và lỗi. |
| Hủy và Undo | Hủy dừng các phần tử chưa xử lý và giữ kết quả đã hoàn thành. Mỗi lô Apply hoặc Reload tương ứng một bước Undo cho các thay đổi Revit thành công. File PNG độc lập với Undo của Revit. |

### 4.4. Cấu hình và tích hợp — đã thống nhất

| Nội dung | Quyết định |
| --- | --- |
| Ribbon và entry point | Nhóm Rebar với hai công cụ Rebar Shape và Rebar Image, có lối mở tùy chọn 1 Click cho Shape. |
| Cấu hình | Lưu JSON theo Core, dùng giá trị mặc định V2 cho lần đầu. Chưa tự động import XML cũ; người dùng thiết lập lại tùy chọn. |
| Làm tròn | Cả hai công cụ dùng thiết lập Rebar Rounding. Làm tròn tắt hoặc increment bằng 0 thì giữ giá trị trước bước định dạng hiển thị. Khi đúng điểm giữa của Nearest thì làm tròn lên. Mặc định số chữ số thập phân theo đơn vị đã chọn, mm: 0, cm: 1, m: 3, inch: 2, feet: 3, bỏ các số 0 thừa sau phần thập phân. |
| Tương thích | Việt–Anh, Revit 2022–2027 theo Core. |

## 5. Kiến trúc dự kiến

Tạo module `RebarShopDrawing` với hai công cụ dùng chung thành phần đọc hình học và dữ liệu Rebar.

```text
VToolsV4/
├── Commands/
│   ├── RebarShapeCommand.cs
│   ├── RebarShapeOptionsCommand.cs
│   └── RebarImageCommand.cs
└── RebarShopDrawing/
    ├── Models/
    ├── Ports/
    ├── Infrastructure/
    │   ├── RebarGeometryReader.cs
    │   ├── RevitRebarShapeGateway.cs
    │   └── RevitRebarImageGateway.cs
    ├── Services/
    │   ├── RebarImageRenderer.cs
    │   └── RebarShopDrawingSettingsStore.cs
    ├── ViewModels/
    ├── Views/
    ├── Composition/
    └── README.md
```

Tên lớp và số lượng file sẽ được cụ thể hóa theo thiết kế nghiệp vụ đã thống nhất.

```mermaid
flowchart TD
    A[Ribbon Rebar] --> B[Rebar Shape]
    A --> C[Rebar Image]
    B --> D[Shape ViewModel]
    C --> E[Image ViewModel]
    D --> F[Shape Gateway]
    E --> G[Image Gateway]
    F --> H[Rebar Geometry Reader]
    G --> H
    H --> I[Revit API]
    F --> J[Detail Curve / TextNote / Tag]
    G --> K[PNG Renderer]
    K --> L[ImageType / Schedule]
```

| Thành phần Core | Cách sử dụng |
| --- | --- |
| `BaseCommand`, Composition | Mở cửa sổ modeless WPF. Thiết kế riêng entry point 1 Click để cho phép bắt đầu chọn và đặt shape ngay khi cấu hình hợp lệ |
| `IRevitContext.Executor.RunAsync` | Thực hiện các thao tác Revit API từ cửa sổ modeless |
| `IRevitApiAdapter`, `RevitElementId` | Hỗ trợ khác biệt API và sử dụng ID dạng long trong DTO |
| `ViewModelBase`, `RelayCommand` | Binding và điều khiển các thao tác |
| `ExecutorResult<T>`, `ReportLogViewModel` | Kết quả thao tác và báo cáo lỗi theo Rebar |
| `ProgressView`, `ProgressViewModel` | Tiến độ xử lý theo lô và hủy |
| `FolderConstants` | Đường dẫn lưu cấu hình theo phiên bản Revit, tương tự BeamViewSection |
| `LocalizationManager`, `LocalizeExtension`, `Strings*.resx` | Bản địa hóa tiếng Việt và tiếng Anh |
| `Resources/Styles.xaml` | Style WPF dùng chung |

Các đối tượng Document, Element, Parameter, Curve, XYZ và transaction nằm trong Infrastructure. Gateway trả về dữ liệu C# thuần cho ViewModel và renderer.

Lưu ý cửa sổ modeless có thể mở trong lúc người dùng chuyển hoặc đóng document. Khi thao tác với danh sách Rebar đã tải, cần xác định lại document và phần tử tương ứng. Mỗi callback Revit phải kết thúc với transaction được commit hoặc rollback.

## 6. Các điểm cần xử lý khi chuyển code

| Phát hiện trong V2 | Hướng xử lý đề xuất |
| --- | --- |
| Shape sử dụng constraint hợp lệ đầu tiên, Image chọn giá trị lớn nhất nếu có nhiều constraint | Dùng chung quy tắc chọn chiều dài dọc segment đã chốt tại mục 4.1 |
| Hai hàm RoundRebarLength xử lý giá trị đúng điểm giữa khác nhau, Shape chưa xử lý increment bằng 0 | Xác định cách làm tròn nhất quán, kiểm tra trạng thái làm tròn và đơn vị |
| AsDoubleInProjectUnit phân tích chuỗi AsValueString, hook length lại nhân 304.8 | Dùng giá trị số và UnitUtils, chuyển đổi cùng đơn vị khi tính |
| Đoạn chuẩn hóa ảnh của hook cuối sử dụng nhầm hook ID đầu, kiểm tra hook lớn bị lẫn mm và feet | Xử lý đúng từng đầu thanh thép và đơn vị |
| Auto Dimension tắt nhưng Shape vẫn truy cập SelectedTextNoteType | Kiểm tra các type và tùy chọn liên quan trước khi sử dụng |
| Bộ lọc Shape chấp nhận Coupler nhưng phần xử lý ép đối tượng sang Rebar | Xác định phạm vi đối tượng hỗ trợ và phản hồi rõ khi không thể xử lý |
| Shape giả định segment, Line và danh sách nhãn luôn tương ứng | Ghép đúng hình học với nhãn. Xử lý trường hợp Arc, curve rỗng, constraint thiếu, loại thép chưa hỗ trợ |
| Tag dùng các trục tọa độ toàn cục và bounding box | Tính vị trí dựa theo hệ tọa độ view |
| Các transaction tạo TextNote, curve, tag và group tách rời có thể để lại hình chưa hoàn chỉnh khi gặp lỗi | Đảm bảo nguyên vẹn kết quả cho một lần tạo |
| Xóa GroupType theo Rebar ID có thể xóa hình ở nhiều view | Chốt định danh hình đã tạo và chỉ thay thế phạm vi được yêu cầu |
| Rebar Image dùng transaction tạm để chuẩn hóa hình học | Trích xuất snapshot hình học an toàn. Nếu tiếp tục chỉnh parameter tạm thời, rollback hoàn toàn kể cả khi lỗi hoặc hủy |
| Xử lý failures qua sự kiện Application và nhiều khối catch rỗng | Giới hạn xử lý failures trong các transaction liên quan. Ghi nguyên nhân lỗi theo Rebar |
| GetImageDimension chỉ gọi khi Apply, sau bước render PNG | Áp dụng toàn bộ cấu hình ảnh trước khi tạo ảnh |
| Cắt bitmap chỉ theo giới hạn curve có thể làm mất nhãn | Tính bố cục và kích thước ảnh bao gồm nhãn, khoảng lề và độ dày nét |
| Image stream và các đối tượng vẽ có thể khóa file | Quản lý vòng đời renderer và ảnh preview để cho phép ghi đè hoặc chỉnh sửa |
| Overwrite xóa ImageType đang được Rebar sử dụng | Xác nhận phạm vi tham chiếu và thay thế ảnh an toàn |
| Hủy Apply có thể xóa toàn bộ thư mục ảnh, có đường đi rollback rồi commit | Giữ transaction hợp lệ khi hủy. Quản lý các file thuộc phiên hiện tại và bảo toàn ảnh cũ |
| Reload ảnh chưa cập nhật lại bảng trạng thái | Đọc lại trạng thái từ model và file sau thao tác |
| GetFolderPath cắt PathName theo Title | Xác định thư mục dự án bằng phương thức phù hợp từng kiểu đường dẫn |

## 7. Tương thích phiên bản Revit

VTools Core dùng một project `VToolsV4.csproj` cho Revit 2022–2027.

| Revit | Target framework |
| --- | --- |
| 2022–2024 | net48 |
| 2025–2026 | net8.0-windows |
| 2027 | net10.0-windows |

Đã đọc tài liệu XML của Revit API cài trên máy cho các phiên bản 2022, 2024, 2025 và 2027. Khi triển khai cần đối chiếu các signature với toàn bộ target của project.

- ElementId sử dụng `RevitElementId.ToLong()` và `RevitElementId.Create(...)` của Core.
- API lấy pháp tuyến FreeForm có `GetHookPlaneNormalForBarIdx` trên Revit 2022–2025 đã khảo sát. Tài liệu Revit 2027 có `GetTerminationPlaneNormalForBarIndex`. Cần xác định nhánh tương thích cho Revit 2026.
- Đọc chiều dài hook theo từng đầu thanh và vị trí thanh trong set. `ReinforcementUtils.GetHookLengthAtIndex` xuất hiện trong tài liệu các phiên bản 2024, 2025, 2027 đã khảo sát.
- API tạo và reload ảnh trong tài liệu các phiên bản đã khảo sát sử dụng `ImageTypeOptions`, có constructor nhận đường dẫn, cờ đường dẫn tương đối và `ImageTypeSource`.
- Chỉ định đơn vị rõ ràng thông qua `UnitUtils` và kiểm tra `RebarRoundingManager` có đang áp dụng quy tắc làm tròn.
- Đề xuất renderer WPF dùng `DrawingVisual`, `RenderTargetBitmap` và `PngBitmapEncoder` để tận dụng nền tảng UI hiện tại. Đối chiếu đầu ra với ảnh V2 khi triển khai.

## 8. Kế hoạch triển khai chi tiết

### Giai đoạn 1 — Thống nhất nghiệp vụ (hoàn thành)

Các quyết định ở mục 4 đã được người dùng thống nhất. Các giai đoạn tiếp theo thực hiện theo thứ tự dưới đây trên branch `feature/rebar-shop-drawing` sau khi được phép triển khai mã nguồn.

### Giai đoạn 2 — Đọc hình học và dữ liệu Rebar

Phần dùng chung có thể được hai gateway gọi trực tiếp trong Revit API context.

- [x] Đối chiếu API đọc curve, parameter tại vị trí thanh, hook, FreeForm và ImageType với tài liệu API cục bộ của từng phiên bản 2022–2027. Xác định khác biệt cần giải quyết bằng adapter hiện có hoặc nhánh theo `REVITxxxx`.
- [x] Tạo các DTO trong `Models` cho định danh Rebar, hình dạng và curve trong mặt phẳng thép, thông tin đoạn chính/hook, tọa độ, giá trị kích thước gốc và khoảng Min–Max. Giữ độ chính xác của số đo trước bước định dạng chữ. Dùng ID `long` qua `RevitElementId`.
- [x] Tạo `RebarGeometryReader` trong `Infrastructure`. Tìm các vị trí thanh có thực, chọn thanh đầu tiên tồn tại và lấy curve đầy đủ cùng danh sách đoạn chính. Xác định mặt phẳng thép, ghép curve với segment/hook theo hình học và định nghĩa shape.
- [x] Đọc tham số bằng định danh constraint, kiểm tra kiểu và đơn vị. Áp dụng ưu tiên chiều dài dọc đoạn tại mục 4.1; đọc kích thước Arc và hai đầu hook riêng biệt. Đọc mỗi giá trị biến thiên ứng với cùng định danh đoạn trên các thanh có thực.
- [x] Đọc quy tắc Rebar Rounding hiện hành. Tạo logic dùng chung để làm tròn, đổi đơn vị, định dạng giá trị đơn và khoảng Min–Max theo mục 4.4. Thứ tự là làm tròn chiều dài theo thiết lập Revit, chuyển sang đơn vị hiển thị, định dạng chữ.
- [x] Xử lý hình dạng thiếu curve, thiếu constraint, FreeForm không xác định được mặt phẳng và các trường hợp ngoài phạm vi bằng kết quả lỗi có Rebar ID và nguyên nhân. Giữ phạm vi Multiplanar tại mục 4.1. Trả DTO thuần C# để cả Shape và Image sử dụng.

Kết quả dự kiến là hai công cụ có chung nguồn dữ liệu hình học, kích thước và cách định dạng. Kiểm tra tập trung vào khả năng đọc thanh thẳng, L/U, đai, Arc, hook khác nhau, thanh đầu bị loại và Min–Max của set biến thiên thông qua lệnh khi được tích hợp.

### Giai đoạn 3 — Rebar Shape

- [x] Tạo settings cho Shape và phần lưu JSON dùng `FolderConstants`, theo mẫu `BeamViewSectionSettingsStore`. Dùng định danh type và kiểm tra lại type trong document, có thể đối chiếu tên khi phù hợp. Lưu tùy chọn đơn vị, Auto Dimension, Auto Tag, khoảng cách, Group, xóa hình cũ và 1 Click.
- [x] Tạo `IRebarShapeGateway`, `RevitRebarShapeGateway`, ViewModel, view WPF và composition theo `BeamViewSectionFactory`. Tải các Line Style, TextNoteType, Rebar Tag FamilySymbol từ document và xác thực theo tùy chọn được bật. Giao diện hỗ trợ Việt–Anh ngay khi tạo.
- [x] Tạo `RebarShapeCommand` và `RebarShapeOptionsCommand`. Lối mở tùy chọn dùng `BaseCommand`; đường 1 Click bắt đầu chọn thanh từ entry point Revit khi cấu hình hợp lệ. Đăng ký lối mở Shape trên ribbon để sử dụng qua luồng thông thường.
- [x] Trong gateway, xác thực document/view; giới hạn view cho phép tạo detail. Chọn Rebar và điểm đặt, tạo sketch plane tạm khi cần rồi rollback. Dùng hệ tọa độ mặt phẳng thép và `View.RightDirection`/`View.UpDirection` để xoay và đặt hình học giữ nguyên kích thước. Tính vị trí chữ và tag theo view, kể cả khác scale.
- [x] Tạo Detail Curve, TextNote, IndependentTag và Detail Group theo lựa chọn. Ghi định danh nguồn (Rebar, view và hình đã tạo) trên thành phần bằng Extensible Storage hoặc cơ chế metadata Revit phù hợp để nhận diện cả nhóm và hình rời sau khi mở lại model. Tên group Core cần tránh trùng tên khi đặt nhiều hình.
- [x] Xác định hình Core trong view và group V2 tương ứng trước khi thay thế. Xóa instance trong view hiện tại, giữ tag V2 khi không xác định được quan hệ. Gộp thao tác xóa và tạo mới trong cùng transaction cho một lần đặt. Nếu tạo thất bại thì rollback toàn bộ lần đặt.
- [x] Lặp chọn và đặt đến Esc; mỗi lần đặt thành công tạo một mục Undo. Giải phóng trạng thái thao tác và trả focus về giao diện khi kết thúc. Hiển thị nguyên nhân cụ thể khi lỗi một thanh.

Kết quả dự kiến là công cụ Shape có thể chạy từ ribbon và đặt chi tiết vào view, kể cả hình nghiêng và Rebar Set biến thiên. Khi được phép chạy thủ công, thử đặt hình với các tổ hợp Auto Dimension/Auto Tag/Group, tạo lại, Esc, Undo và 1 Click.

### Giai đoạn 4 — Rebar Image và tạo PNG

- [x] Tạo settings Image, `IRebarImageGateway`, gateway, ViewModel, view WPF và composition. Tận dụng cách chọn Host và đọc parameter từ các module Core phù hợp. Thu thập Rebar từ selection hoặc các category Host V2, loại trùng theo ElementId, lấy trạng thái ảnh và parameter tùy chọn.
- [x] Tạo DTO dòng danh sách chứa định danh document, Rebar ID, Host, parameter, trạng thái ảnh đã gán, đường dẫn nguồn hiện tại và file PNG sẵn sàng Apply. Cập nhật trạng thái theo từng thao tác; bộ lọc chỉ thay đổi các dòng đang hiển thị.
- [ ] Tạo `RebarImageRenderer` dùng snapshot hình học của giai đoạn 2. Chuyển sang bố cục 2D, giữ phong cách V2; áp dụng thuật toán rút gọn đoạn quá dài dựa trên đầu ra V2, giữ nguyên giá trị nhãn đã đọc. Ưu tiên biến đổi dữ liệu vẽ thuần C#. Nếu cần sửa parameter tạm để tái tạo hình như V2, lấy snapshot trước khi rollback và đảm bảo rollback trên mọi đường lỗi/hủy.
- [ ] Tính kích thước ảnh gồm cả nhãn, lề, độ dày nét. Render PNG bằng WPF `DrawingVisual`, `RenderTargetBitmap`, `PngBitmapEncoder`; dùng cấu hình kích thước và kiểu chữ trước khi render. Kiểm tra khả năng đọc nhãn ở bước so sánh với ảnh V2.
- [x] Xác định thư mục mặc định hoặc thư mục người dùng chọn. Dùng `<ElementId>.png`; ghi file tạm rồi thay thế file đích khi tạo thành công và được phép overwrite. Giữ file hiện có khi overwrite tắt, cho phép dùng file đó để Apply. Preview nạp ảnh không giữ khóa file; double-click mở ứng dụng chỉnh sửa.
- [x] Tạo command và đăng ký lối mở Rebar Image trên ribbon. Tích hợp lọc bảng, tiến độ Create Images, lỗi theo dòng và hủy. Chặn thao tác trùng lặp khi một lô đang chạy.

Kết quả dự kiến là lựa chọn, tạo, xem và chỉnh sửa PNG qua công cụ. Kết quả tập trung cần quan sát là ảnh có cùng kích thước ghi với Shape, bố cục đọc được đối với thép có hook, đoạn dài/ngắn, Min–Max; file có thể mở và ghi đè.

### Giai đoạn 5 — ImageType, Apply và Reload

- [x] Tại mỗi lần Apply/Reload, đọc lại document, Rebar, parameter `ALL_MODEL_IMAGE`, quyền ghi và trạng thái ImageType từ model. Đọc file đúng Rebar ID theo thao tác đã chọn. Báo từng dòng nếu thiếu phần tử, parameter hoặc file.
- [x] Dùng `ImageTypeOptions` với nguồn Import, tạo ImageType và gán parameter. Khi overwrite tắt, chỉ gán cho Rebar chưa có ảnh. Khi bật, cập nhật ảnh của đúng Rebar. Không xóa ImageType cũ khi còn tham chiếu. Nếu cần phân tách để bảo toàn ảnh dùng chung, tạo ImageType riêng và gán trong cùng transaction.
- [x] Reload chỉ áp dụng cho Rebar đã có ảnh và có file phù hợp trong thư mục người dùng chọn. Có thể reload ImageType hiện tại khi xác định việc đó an toàn cho tất cả tham chiếu; nếu không, import ảnh riêng và gán lại cho Rebar đang xử lý. Giữ nguyên ảnh cũ nếu thao tác thất bại.
- [x] Xử lý một lô trong một callback Revit với `TransactionGroup`, mỗi Rebar một transaction và kiểm tra trạng thái commit. Dùng progress theo mẫu Core, kiểm tra hủy giữa các phần tử. Assimilate các transaction thành công thành một mục Undo khi kết thúc hoặc hủy lô. Kết thúc mọi transaction trước khi callback trả về.
- [x] Đọc lại trạng thái từ model và file sau thao tác, phát báo cáo theo từng Rebar. Tách trạng thái file đã tạo khỏi trạng thái ảnh trong model để tránh hiển thị đã Apply khi transaction thất bại.

Kết quả dự kiến là PNG xuất hiện trong schedule và có thể cập nhật từ file chỉnh sửa. Lỗi hoặc hủy một phần lô giữ các Rebar đã hoàn thành và bảo toàn ảnh cũ của Rebar chưa được cập nhật.

### Giai đoạn 6 — Hoàn thiện tích hợp

- [x] Hoàn thiện panel Rebar, icon, tooltip, resource và entry point 1 Click trong `Application.cs`, `VToolsV4.csproj`, `Resources` và `Strings*.resx`. Đối chiếu toàn bộ giao diện theo style Core và bản địa hóa Việt–Anh.
- [x] Hoàn thiện lưu cấu hình JSON, xử lý chuyển document/đóng document, progress, logging và trạng thái bận. Viết README hướng dẫn sử dụng hai công cụ sau khi chức năng hoạt động.
- [x] Sau khi có quyền thực hiện kiểm tra, build cấu hình đại diện `Debug2022`, `Debug2025`, `Debug2027` sớm để phát hiện khác biệt giữa ba framework; khi hoàn thiện build thêm các target 2023, 2024, 2026 để bao phủ toàn bộ phiên bản. Lệnh dự kiến `dotnet build VToolsV4/VToolsV4.csproj -c Debug2025` với configuration tương ứng.
- [ ] Chạy thủ công trên phiên bản Revit sẵn có và được phép sử dụng, theo các tình huống tại mục 9. Ghi rõ phiên bản đã build, trường hợp thực tế đã chạy và các trường hợp chưa kiểm tra. Automated test và xác minh chính thức thuộc giai đoạn riêng khi người dùng yêu cầu.

### Trách nhiệm và luồng dữ liệu

| Thành phần | Trách nhiệm chính |
| --- | --- |
| Models | Snapshot hình học và kích thước, settings, trạng thái dòng ảnh, yêu cầu/kết quả xử lý |
| Ports | Thao tác Shape/Image mà ViewModel gọi, truy cập settings |
| Infrastructure | Revit API, selection, định danh document, chuyển hình học, transaction, metadata hình, gán ImageType |
| Services | Định dạng kích thước, render PNG, quản lý file và cấu hình JSON |
| ViewModels/Views | Tùy chọn, danh sách và preview, command, tiến độ/hủy, thông báo |
| Composition/Commands | Kết nối các thành phần, vòng đời cửa sổ và ribbon |

Gateway kiểm tra document đang thao tác trước mỗi callback. Kết quả qua ViewModel chỉ chứa ID, dữ liệu số, chuỗi, tọa độ hoặc trạng thái thuần C#. Đối tượng Revit và transaction thuộc phạm vi callback. Các thao tác theo lô giữ định danh document đã tải để tránh sử dụng cùng ElementId trên document khác.

## 9. Các tình huống kiểm tra dự kiến

Danh sách này phục vụ các lần kiểm tra tập trung khi triển khai và kiểm tra thủ công trên Revit. Việc viết automated tests và bước xác minh chính thức sẽ thực hiện khi người dùng yêu cầu.

| Nhóm | Tình huống |
| --- | --- |
| Hình dạng | Thép thẳng, thép L/U, đai, một hook, hai hook khác nhau, dạng cung, FreeForm trong phạm vi hỗ trợ |
| Kích thước | Giá trị thực tế, quy tắc làm tròn, làm tròn tắt hoặc increment bằng 0, các đơn vị khác nhau |
| Rebar Set | Chọn thanh đại diện, thanh đầu bị loại, Min–Max theo từng đoạn biến thiên, kích thước không đổi hiển thị giá trị đơn |
| Shape | Đặt trên plan/section, xoay thép nghiêng về mặt phẳng view, thay đổi scale, tùy chọn không ghi kích thước hoặc tag, Esc, group, thay thế hình trong cùng view, bảo toàn hình ở view khác và chế độ 1 Click |
| Image | Chọn theo ba phương thức, tùy chỉnh kích thước, đọc được nhãn, preview, lọc, file đã tồn tại và thiếu file |
| Apply/Reload | Gán ảnh vào Rebar, ảnh xuất hiện trong schedule, overwrite, ảnh dùng chung, lỗi một phần tử và hủy |
| Document | Document chưa lưu, chuyển document khi mở cửa sổ, phần tử bị xóa hoặc không còn chỉnh sửa được |
| Tương thích | Build với các nhóm .NET và phiên bản Revit được yêu cầu. Chạy thực tế trên các phiên bản có môi trường phù hợp |

## 10. Bàn giao cho conversation triển khai

Branch đã được tạo từ main tại thời điểm khảo sát. Toàn bộ nghiệp vụ tại mục 4 đã được thống nhất. Kế hoạch thực hiện tại mục 8 đã được cụ thể hóa. Sau khi được xác nhận triển khai mã nguồn, bắt đầu từ giai đoạn 2 — đọc hình học và dữ liệu Rebar, sau đó triển khai Rebar Shape, Rebar Image, Apply/Reload và hoàn thiện tích hợp.

Khi cần đối chiếu hành vi, đọc lại các file V2 ở mục 2. Biên bản khảo sát này ghi nhận hành vi từ mã nguồn tĩnh và tài liệu API cục bộ. Các kết quả chạy thực tế, build và kiểm tra sẽ được ghi nhận trong quá trình triển khai.

## 11. Kết quả triển khai

Mã nguồn module RebarShopDrawing, ba command, ribbon, icon, tài nguyên Việt–Anh và README đã được bổ sung trên branch `feature/rebar-shop-drawing`.

- Giai đoạn 2 — DTO, reader tim thép, ghép segment và constraint, kích thước theo vị trí thanh, hook theo đường tim thực tế, đọc rounding manager và chuyển increment theo đơn vị rounding của Revit. API `ReinforcementUtils` có trong XML nhưng không truy cập được từ add-in khi biên dịch với Revit 2025, vì vậy chiều dài extension hook được đọc từ đường tim ở từng đầu thanh. Các trường hợp FreeForm và Arc cần được đối chiếu trên model thực tế.
- Giai đoạn 3 — Shape settings, 1 Click, WPF options, chọn Rebar/điểm đặt, detail curves, text notes, tag, Group, metadata Extensible Storage và thay thế theo view hiện tại.
- Giai đoạn 4 — Image settings, chọn Rebar/Host/Category, bảng lọc, chọn parameter, renderer PNG với rút gọn trên hai trục, bố trí nhãn và preview không khóa file.
- Giai đoạn 5 — Apply/Reload bằng ImageType mới cho từng Rebar, transaction riêng theo phần tử và TransactionGroup cho cả lô. Cập nhật hai trạng thái model/file và lỗi theo dòng.
- Giai đoạn 6 — Tích hợp panel Rebar, bản địa hóa, cấu hình JSON, log và tiến độ.

Các mục đánh dấu hoàn thành thể hiện phần mã nguồn đã được triển khai và build. Hai mục renderer tại giai đoạn 4 vẫn để mở phần đối chiếu với ảnh V2. Mục chạy thủ công ở giai đoạn 6 vẫn chờ xác nhận và model phù hợp.

### Build

| Configuration | Kết quả |
| --- | --- |
| Debug2022 | Thành công |
| Debug2023 | Thành công |
| Debug2024 | Thành công |
| Debug2025 | Thành công |
| Debug2026 | Thành công |
| Debug2027 | Thành công |

Build có warning của project và tham chiếu Revit. Kiểm tra renderer độc lập bằng snapshot hình chữ U mô phỏng: PNG cắt gọn 153 × 62 px trong giới hạn 200 × 200 px, nền trắng, nét đỏ, hai cạnh 300 và đáy 1000–1800 đọc được. Chưa viết automated test. Đối chiếu kích thước, bố cục ảnh V2, thao tác chọn/đặt, các kiểu FreeForm, hook, Rebar Set biến thiên và Undo/Reload trên model Revit vẫn cần chạy thủ công theo mục 9.
