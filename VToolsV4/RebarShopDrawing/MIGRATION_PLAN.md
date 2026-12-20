# Kế hoạch chuyển Rebar Shop Drawing từ VTools v2 sang VTools Core

Branch triển khai `feature/rebar-shop-drawing`.

## 1. Mục tiêu và trạng thái

Chuyển hai công cụ Rebar Shape và Rebar Image của VTools v2 sang kiến trúc C#/WPF của VTools Core. Giữ các nghiệp vụ đang sử dụng, cải thiện những lỗi đã nhận diện và sử dụng lại hạ tầng Core.

Khảo sát mã nguồn đã hoàn thành ngày 20/12/2026. Các đề xuất nghiệp vụ bên dưới cần được thống nhất trước khi triển khai. Chưa tạo mã nguồn module, sửa ribbon, build hoặc chạy tính năng trong Revit.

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

## 4. Các quyết định nghiệp vụ cần chốt

Những phương án dưới đây là đề xuất ban đầu cho cuộc trao đổi triển khai.

| Nội dung | Đề xuất |
| --- | --- |
| Ribbon và entry point | Nhóm Rebar với hai công cụ Rebar Shape và Rebar Image, có lối mở tùy chọn 1 Click cho Shape |
| Hình dạng trong view | Giữ hình học và kích thước thực tế, kiểm tra khả năng biểu diễn trên mặt phẳng view |
| Hình PNG | Giữ phong cách và hình thức rút gọn tỷ lệ của V2, ghi kích thước thực tế |
| Phạm vi Rebar | Thống nhất thép thẳng, uốn, đai, hook, Arc, FreeForm, multiplanar và các trường hợp ngoài khả năng biểu diễn |
| Rebar Set | Dùng một thanh đại diện trước, xác định cách chọn thanh tồn tại và xử lý thanh có chiều dài biến thiên |
| Xóa hình dạng cũ | Đề xuất chỉ thay thế hình do công cụ tạo tương ứng với Rebar trong view hiện tại. Chốt cách xử lý group V2 và tag liên quan |
| Kích thước hiển thị | Chốt đơn vị hiển thị, cách làm tròn, cách chọn constraint khi một segment có nhiều constraint |
| Thư mục PNG | Duy trì khả năng tương thích với đường dẫn và tên file V2. Chốt trường hợp nhiều dự án cùng thư mục, workshared hoặc cloud model |
| Cấu hình | Lưu JSON theo Core. Cân nhắc import XML cũ một lần và cách xử lý type đã lưu nhưng không có trong dự án hiện tại |
| ImageType | Chốt nguồn ảnh import/link và cách bảo toàn ảnh của các Rebar dùng chung ImageType |
| Apply và Reload | Giữ thành hai thao tác độc lập, cập nhật lại trạng thái sau mỗi thao tác |
| Hủy và Undo | Xác định cách giữ các Rebar đã hoàn thành khi hủy một lô và cách nhóm Undo cho mỗi lần chạy |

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
| Shape sử dụng constraint hợp lệ đầu tiên, Image chọn giá trị lớn nhất nếu có nhiều constraint | Thống nhất nghiệp vụ chọn kích thước trước khi dùng chung geometry reader |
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

## 8. Các giai đoạn thực hiện

### Giai đoạn 1 — Thống nhất nghiệp vụ

Trao đổi các quyết định ở mục 4. Xác định phạm vi dạng thép, kết quả mong muốn, giao diện và cách tương thích dữ liệu, trước khi chốt thiết kế thực hiện.

Kết quả dự kiến là mô tả hành vi của hai công cụ đủ rõ để tiến hành triển khai.

### Giai đoạn 2 — Đọc hình học và dữ liệu Rebar

- Xác định DTO cho dữ liệu hình dạng, curve, đoạn chính, phần uốn, hook, chiều dài, đơn vị và quy tắc làm tròn.
- Đọc RebarShapeDefinition và centerline curves của thanh đại diện.
- Ghép kích thước thực tế với từng segment/hook.
- Phân loại các hình dạng có thể xử lý và báo lỗi có ý nghĩa khi gặp dạng ngoài phạm vi.
- Xác định phần dùng chung và phần tính riêng theo đầu ra Shape hoặc Image.

Kết quả dự kiến là phần đọc dữ liệu Rebar có thể được hai gateway sử dụng.

### Giai đoạn 3 — Rebar Shape

- Tạo command, composition, gateway, ViewModel và cửa sổ WPF cho tùy chọn shape.
- Đọc Line Style, TextNoteType và FamilySymbol của Rebar Tag từ document. Kiểm tra lại các lựa chọn khi sử dụng cấu hình lưu trước đó.
- Chọn Rebar, chọn điểm đặt, tính hình học theo mặt phẳng view và tạo Detail Curve.
- Tạo kích thước, tag, group và thực hiện thay thế hình theo nghiệp vụ đã chốt.
- Xử lý việc lặp lại thao tác đặt hình, Esc, Undo, rollback và lỗi tạo từng thanh.
- Cung cấp chế độ 1 Click.

Kết quả dự kiến là công cụ tạo chi tiết thép được sử dụng trực tiếp trong view Revit.

### Giai đoạn 4 — Rebar Image

- Xây dựng giao diện lựa chọn theo Rebar, Host và Category. Liệt kê tên Host, ID, parameter tùy chọn và trạng thái.
- Xây dựng phần chuyển dữ liệu hình học sang mặt phẳng 2D.
- Xây dựng bố cục hình thống kê, thuật toán rút gọn tỷ lệ đã chốt, vị trí và hướng chữ.
- Render PNG với tùy chọn kích thước, cỡ chữ và độ dày nét.
- Tích hợp preview, lọc bảng, mở ảnh bằng ứng dụng chỉnh sửa và lưu file theo quy ước đã chốt.

Kết quả dự kiến là công cụ tạo và xem ảnh thống kê.

### Giai đoạn 5 — ImageType, Apply và Reload

- Kiểm tra parameter `ALL_MODEL_IMAGE`, quyền ghi và ImageType hiện tại.
- Import ảnh đã tạo và gán đúng vào Rebar.
- Triển khai overwrite, giữ nguyên tham chiếu ảnh của các phần tử ngoài phạm vi chỉnh sửa.
- Tải lại ảnh từ thư mục được chọn, xử lý thiếu file và cập nhật trạng thái.
- Tích hợp tiến độ và báo cáo theo từng Rebar, xử lý hủy nhất quán.

Kết quả dự kiến là ảnh xuất hiện trong bảng thống kê Revit và có thể được cập nhật bằng công cụ.

### Giai đoạn 6 — Hoàn thiện tích hợp

- Đăng ký ribbon trong `Application.cs`, thêm icon và đăng ký resource trong project theo mẫu hiện tại.
- Hoàn thiện giao diện Anh–Việt, cấu hình JSON, progress và logging.
- Viết tài liệu sử dụng module sau khi tính năng hoạt động.
- Build các cấu hình Revit đã thống nhất và thực hiện kiểm tra thủ công phù hợp với phạm vi được người dùng cho phép.

## 9. Các tình huống kiểm tra dự kiến

Danh sách này phục vụ các lần kiểm tra tập trung khi triển khai và kiểm tra thủ công trên Revit. Việc viết automated tests và bước xác minh chính thức sẽ thực hiện khi người dùng yêu cầu.

| Nhóm | Tình huống |
| --- | --- |
| Hình dạng | Thép thẳng, thép L/U, đai, một hook, hai hook khác nhau, dạng cung, FreeForm trong phạm vi hỗ trợ |
| Kích thước | Giá trị thực tế, quy tắc làm tròn, làm tròn tắt hoặc increment bằng 0, các đơn vị khác nhau |
| Rebar Set | Chọn thanh đại diện, thanh đầu bị loại hoặc các thanh có hình dạng biến thiên |
| Shape | Đặt trên plan/section, thay đổi scale, tùy chọn không ghi kích thước hoặc tag, Esc, group, thay thế hình và chế độ 1 Click |
| Image | Chọn theo ba phương thức, tùy chỉnh kích thước, đọc được nhãn, preview, lọc, file đã tồn tại và thiếu file |
| Apply/Reload | Gán ảnh vào Rebar, ảnh xuất hiện trong schedule, overwrite, ảnh dùng chung, lỗi một phần tử và hủy |
| Document | Document chưa lưu, chuyển document khi mở cửa sổ, phần tử bị xóa hoặc không còn chỉnh sửa được |
| Tương thích | Build với các nhóm .NET và phiên bản Revit được yêu cầu. Chạy thực tế trên các phiên bản có môi trường phù hợp |

## 10. Bàn giao cho conversation triển khai

Branch đã được tạo từ main tại thời điểm khảo sát. Bước kế tiếp là trao đổi nghiệp vụ ở mục 4, sau đó cụ thể hóa cách triển khai theo thứ tự Rebar Geometry, Rebar Shape, Rebar Image, Apply/Reload và hoàn thiện.

Khi cần đối chiếu hành vi, đọc lại các file V2 ở mục 2. Biên bản khảo sát này ghi nhận hành vi từ mã nguồn tĩnh và tài liệu API cục bộ. Các kết quả chạy thực tế, build và kiểm tra sẽ được ghi nhận trong quá trình triển khai.
