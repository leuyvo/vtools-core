# Kế hoạch 10 feature đầu tiên

[Backlog và effort](FEATURE_BACKLOG.md) · [Cơ sở API A1–A5](CODEBASE_ASSESSMENT.md) · [Roadmap](DEVELOPMENT_ROADMAP.md)

Đây là kế hoạch triển khai và kịch bản nghiệm thu đề xuất. Mỗi mục là một bản tăng trưởng độc lập về UI trong module ghi rõ bên dưới. Tên mới dưới Models, Services và Ports là đề xuất. Với method private, tái sử dụng bên trong gateway sở hữu nó hoặc tách phần thuần khi có hai caller.

**Điều kiện chung.** Duy trì VI/EN, resx và Styles. Chụp document nguồn và tập element khi bắt đầu, dừng nếu document thay đổi. Gateway dùng Executor, VM khóa thao tác chồng. Khi ghi, kiểm tra lại ID, giá trị cũ và quyền, báo lỗi theo dòng, cho hủy trước commit, rollback cả lô nếu bất kỳ dòng đã duyệt thất bại. Chỉ báo đã ghi khi trạng thái là Committed. Thử trên bản sao RVT, kiểm Undo, quyền worksharing, đổi document, đóng view và cancel. Mỗi mục cần build và smoke trên 2022, 2023, 2024, 2025, 2026, 2027 trước phát hành. Các rủi ro riêng bên dưới bổ sung cho ma trận chung.

## F01 · Missing Parameters · S

**Vấn đề và thao tác.** Khi kiểm mã trước giao hồ sơ, giá trị rỗng biến mất khỏi bộ lọc. Trong Property Selection, chọn selection hoặc dùng view hiện hành, chọn trường đã phát hiện, bật nhóm Missing hoặc Empty, xem số lượng rồi Show Selected.

**MVP.** Instance host trong nguồn hiện hành. Missing khi không có definition tương ứng trên phần tử, Empty khi có parameter nhưng HasValue false hoặc text trắng. Lỗi đọc và định danh mơ hồ hiển thị riêng. Ngoài phạm vi có type, link, trường vắng trên toàn nguồn và tự điền.

**Cấu trúc và bước làm.** Trong [PropertySelectionRevitGateway](../../VToolsV4/PropertySelection/Infrastructure/PropertySelectionRevitGateway.cs) và [PropertySelectionValue](../../VToolsV4/PropertySelection/Models/PropertySelectionValue.cs), (1) dùng LoadSnapshotAsync và descriptor với GUID, built-in hoặc ID trong document, (2) phân loại trước GetReadableValue trong BuildParameterValues, (3) thêm loại giá trị riêng và đưa ID qua ApplySelectionAsync. Giữ cách lọc thường khi tùy chọn tắt. API A1/A2 dùng FilteredElementCollector, Parameter.HasValue, AsString và Selection.SetElementIds.

**Nghiệm thu và thử.** Chọn năm phần tử gồm thiếu, trắng, chưa gán, “0”, có mã. Phải có 1 Missing, 2 Empty, giữ hai giá trị còn lại. Thử riêng số 0, false, hai definition trùng tên và chuỗi thật “Missing”. Đổi ngôn ngữ vẫn chọn đúng ID. Kiểm RevitElementId qua mốc 2024 và label built-in theo locale.

## F02 · Export UniqueId · XS

**Vấn đề và thao tác.** QS cần nối dòng Excel với phần tử sau lần mở lại. Trong Export to Excel → Elements, bật Include UniqueId độc lập với Include ElementId, chọn cột và xuất.

**MVP.** Thêm một cột text tùy chọn, mặc định tắt. Chỉ dữ liệu element host. Ngoài phạm vi có schedule tổng hợp, import, khóa liên file và thay cấu trúc workbook cũ khi tắt.

**Cấu trúc và bước làm.** (1) Thêm cờ vào [ExportToExcelSettings](../../VToolsV4/ExportToExcel/Models/ExportToExcelSettings.cs) và CanExportElements của [ExportToExcelViewModel](../../VToolsV4/ExportToExcel/ViewModels/ExportToExcelViewModel.cs), (2) truyền qua port đến BuildElementsExportAsync của [ExportToExcelRevitGateway](../../VToolsV4/ExportToExcel/Infrastructure/ExportToExcelRevitGateway.cs), đồng bộ kiểm tra trường hợp chỉ có khóa, (3) ghi [ExportRow](../../VToolsV4/ExportToExcel/Models/ExportRow.cs).UniqueId vào Headers và Cells cùng vị trí, dùng SetCellValue của [ExcelExportService](../../VToolsV4/ExportToExcel/Services/ExcelExportService.cs). API A3 dùng Element.UniqueId và Document.GetElement đã có.

**Nghiệm thu và thử.** Thử cả bốn tổ hợp hai cờ có cột dữ liệu, thêm ca chỉ UniqueId, một phần tử đã xóa và parameter tên UniqueId. Phân biệt header hệ thống, báo số bị bỏ, đọc lại chuỗi khớp chính xác trong cùng document. Kiểm workbook cấu hình cũ net48, ID lớn từ 2024 và ClosedXML trên .NET 8/10.

## F03 · Change Filters · XS

**Vấn đề và thao tác.** Danh sách thay đổi dài che mất nhóm cần kiểm. Sau Compare, chọn New, Deleted, Changed hoặc một ChangeCode, xem số dòng lọc trên tổng, xuất phần đang thấy hoặc xóa lọc.

**MVP.** Một bộ lọc tại một thời điểm trên report đã có. Ngoài phạm vi có đổi thuật toán diff, ghi snapshot mới và tô lại view.

**Cấu trúc và bước làm.** (1) Giữ nguồn ReportElements của [CatchChangesViewModel](../../VToolsV4/CatchChanges/ViewModels/CatchChangesViewModel.cs), tạo projection theo IsNew, IsDeleted, HasChangeCode trong [SnapshotModels](../../VToolsV4/CatchChanges/Models/SnapshotModels.cs), (2) cập nhật SelectedReportElement và nút Show/Zoom khi đổi lọc, (3) đưa đúng projection vào [CatchChangesReportExporter](../../VToolsV4/CatchChanges/Services/CatchChangesReportExporter.cs). Không cần API mới. Giữ ShowElementsAsync và ZoomToBoxAsync trong [RevitCatchChangesGateway](../../VToolsV4/CatchChanges/Infrastructure/RevitCatchChangesGateway.cs).

**Nghiệm thu và thử.** Một dòng có cả Size và Parameter xuất hiện đúng một lần trong mỗi bộ lọc tương ứng. Thử Deleted thiếu box, tập rỗng, Clear và Compare lần hai. Excel khớp số dòng hiển thị. Kiểm WPF refresh trên net48 và .NET 8/10, giữ tương thích snapshot cũ qua sáu bản.

## F04 · Duplicate Values · S

**Vấn đề và thao tác.** Mã trùng gây ghép sai khi tổng hợp. Chọn một category và một trường text trong Property Selection, bật Duplicates, chọn nhóm mã và Show Selected.

**MVP.** So text instance sau Trim, OrdinalIgnoreCase trong một category, đếm ID phân biệt, bỏ trống. Ngoài phạm vi có phần tử trùng hình học, khóa ghép, tự đổi mã và kiểm xuyên link.

**Cấu trúc và bước làm.** (1) Từ BuildCategoryValues và ResolveParameter ở [PropertySelectionRevitGateway](../../VToolsV4/PropertySelection/Infrastructure/PropertySelectionRevitGateway.cs) lấy ID và text gốc trước khi nhóm theo culture, (2) thêm Services/DuplicateValueGrouping và giữ danh sách ID từng nhóm, (3) hiển thị qua [PropertySelectionViewModel](../../VToolsV4/PropertySelection/ViewModels/PropertySelectionViewModel.cs), dùng ApplySelectionAsync. API A1/A2 dùng Category.Id, Parameter.AsString và SetElementIds.

**Nghiệm thu và thử.** “ A ”, “a”, “B”, blank cùng category chỉ trả hai ID đầu. Thử “A” khác category, cùng ID lặp, giá trị “01” và “1”. Thử VI/EN và ID 64 bit, tránh dùng tên category dịch làm khóa.

## F05 · Export To JSON/CSV · S

**Vấn đề và thao tác.** Phân tích ngoài Excel cần dữ liệu selection theo đúng thứ tự cột. Chọn Elements, chọn trường, định dạng CSV, đường dẫn và xuất một bảng.

**MVP.** UTF-8 BOM, dấu phẩy, CRLF, escape dấu nháy kép và xuống dòng, bảo toàn text hiển thị. Ghi tệp tạm cùng thư mục, xác nhận ghi đè và dọn tệp tạm khi lỗi. Ngoài phạm vi có JSON, style, import và nhiều schedule.

**Cấu trúc và bước làm.** (1) Tận dụng BuildElementsExportAsync và [ExportSchedule](../../VToolsV4/ExportToExcel/Models/ExportSchedule.cs), (2) thêm Services/CsvExportService đọc Headers và [ExportCell](../../VToolsV4/ExportToExcel/Models/ExportCell.cs).Value, (3) rẽ nhánh ở ExportElementsAsync của [ExportToExcelViewModel](../../VToolsV4/ExportToExcel/ViewModels/ExportToExcelViewModel.cs) trước writer XLSX. Không có API Revit mới, dùng DTO tạo từ A2/A3. Với text bắt đầu bằng ký tự công thức, cung cấp chế độ mở bảng tính an toàn có ghi rõ biến đổi và phân biệt với xuất dữ liệu gốc.

**Nghiệm thu và thử.** Đọc lại bằng CSV parser với tiếng Việt, dấu phẩy, nháy, newline, mã 001, dấu bằng và ô cuối rỗng. Số cột từng dòng bằng header, chế độ gốc round-trip, file cũ nguyên vẹn khi khóa file hoặc hủy. Kiểm encoding và API thay file net48 qua [RuntimeCompat](../../VToolsV4/Core/Compatibility/RuntimeCompat.cs), locale dấu phẩy thập phân trên .NET 8/10.

## F06 · Copy Preview · M

**Vấn đề và thao tác.** Người dùng cần biết giá trị nào sẽ bị ghi đè. Chọn cặp Copy Parameter, Preview, đọc old/new và lý do bỏ qua, xác nhận các dòng hợp lệ.

**MVP.** Chế độ preview riêng cho text → text instance. Chặn nhiều nguồn cùng đích, chuỗi cặp phụ thuộc nhau và đích mơ hồ. Luồng Copy cũ vẫn phục vụ kiểu khác. Ngoài phạm vi có mô phỏng SetValueString, type và link.

**Cấu trúc và bước làm.** (1) Thêm Models/ParameterEditRow và PreviewAsync vào [ICopyParameterGateway](../../VToolsV4/CopyParameter/Ports/ICopyParameterGateway.cs), (2) tách đọc và quyết định từ ResolveParameter, TryCopyParameterValue của [RevitCopyParameterGateway](../../VToolsV4/CopyParameter/Infrastructure/RevitCopyParameterGateway.cs), cấm fallback tên khi ghi, (3) [CopyParameterViewModel](../../VToolsV4/CopyParameter/ViewModels/CopyParameterViewModel.cs) vô hiệu hóa preview khi đổi selection/cặp, (4) Apply kiểm lại từng dòng và ghi một transaction. API A2–A4 dùng IsReadOnly, AsString, Set(string), Transaction.

**Nghiệm thu và thử.** Preview không sinh Undo. Với một thay đổi, một giá trị giống, một read-only, một đích thiếu, chỉ một dòng được ghi. Đổi nguồn sau preview phải yêu cầu xem lại. Thử cancel giữa lô, Set false và rollback. Kiểm ID legacy, cùng tên khác GUID, khác ngôn ngữ và failure handling từng năm.

## F07 · Batch Edit Parameters · M

**Vấn đề và thao tác.** Cần gán cùng một mã gói thầu cho nhiều category. Trong Copy Parameter chọn chế độ Constant, một đích text, nhập giá trị, Preview, bỏ chọn ngoại lệ và Apply.

**MVP.** Một giá trị không trắng, instance host đã chọn. Ngoài phạm vi có xóa dữ liệu, kiểu số, type, công thức và tự mượn quyền.

**Cấu trúc và bước làm.** (1) Thêm mode vào [CopyParameterViewModel](../../VToolsV4/CopyParameter/ViewModels/CopyParameterViewModel.cs), tận dụng [CopyParameterDescriptor](../../VToolsV4/CopyParameter/Models/CopyParameterDescriptor.cs), (2) tạo các dòng F06 từ giá trị cố định thay nguồn, kiểm đích từng instance kể cả cùng category, (3) dùng bước ghi F06 trong [RevitCopyParameterGateway](../../VToolsV4/CopyParameter/Infrastructure/RevitCopyParameterGateway.cs) với ProgressViewModel. API A2/A4 dùng StorageType.String, IsReadOnly, Set và RollBack.

**Nghiệm thu và thử.** Với 10 dòng hợp lệ bỏ chọn 2, đúng 8 thay đổi và một Undo khôi phục cả 8. Thử đích chỉ có ở instance thứ hai, group bị khóa, chuỗi Unicode, giá trị đã đổi và mất quyền trước commit. Kiểm quyền thực tế từng host, không suy từ IsReadOnly đơn lẻ. Nếu lựa chọn chỉ có đích trên instance sau, danh mục phải hợp nhất descriptor của toàn tập.

## F08 · Find & Replace Parameters · S

**Vấn đề và thao tác.** Cần đổi tiền tố dự án mà giữ phần còn lại của mã. Chọn Replace trong F07, nhập chuỗi tìm và thay, kiểm preview theo dòng rồi Apply.

**MVP.** Text literal phân biệt hoa thường, mọi lần xuất hiện không chồng, mỗi dòng xử lý một lần. Chặn tìm rỗng và kết quả toàn trắng. Ngoài phạm vi có regex, thay nhiều trường và đổi tên type.

**Cấu trúc và bước làm.** (1) Thêm Services/TextReplacement thuần trong CopyParameter, (2) đưa AsString gốc từ [RevitCopyParameterGateway](../../VToolsV4/CopyParameter/Infrastructure/RevitCopyParameterGateway.cs) vào hàm, (3) dùng [CopyParameterViewModel](../../VToolsV4/CopyParameter/ViewModels/CopyParameterViewModel.cs) hiển thị số dòng đổi và số lần khớp riêng, tái dùng F07 và API A2/A4.

**Nghiệm thu và thử.** “AA-A” thay A bằng AB phải ra “ABAB-AB” với ba lần khớp. Thử không khớp, chuỗi thay giống chuỗi tìm, dấu tiếng Việt, hủy và chỉnh tay trước Apply. Dùng overload string.Replace có trên net48, đối chiếu cùng input .NET 8/10.

## F09 · Parameter Mapping / Transfer Parameters · M

**Vấn đề và thao tác.** Nhóm BIM lặp lại bộ cặp trước mỗi đợt giao. Lưu mapping có tên, tải lại vào selection khác, xử lý cặp thiếu rồi chạy Preview F06.

**MVP.** Lưu cục bộ JSON có version, thứ tự, GUID shared hoặc built-in, kiểu và nhãn tham khảo. Project parameter chỉ có ID cục bộ yêu cầu ghép lại. Ngoài phạm vi có chuyển element xuyên document, tự tạo binding và ghi tự động.

**Cấu trúc và bước làm.** (1) Chuyển [CopyParameterPair](../../VToolsV4/CopyParameter/Models/CopyParameterPair.cs) và descriptor sang Models/MappingProfile, (2) thêm Ports và Services theo mẫu [GridGetSettingsStore](../../VToolsV4/GridGet/Services/GridGetSettingsStore.cs), (3) resolve lại cả hai vế trong [RevitCopyParameterGateway](../../VToolsV4/CopyParameter/Infrastructure/RevitCopyParameterGateway.cs), đánh dấu ambiguous, loại cặp trùng và chuyển sang F06. API A2 dùng get_Parameter(Guid/BuiltInParameter).

**Nghiệm thu và thử.** Đổi tên hiển thị cùng GUID vẫn ghép đúng, cùng tên khác GUID phải chặn. Thử JSON hỏng, schema mới, cặp vòng, hai đích trùng và đổi document. Đọc chéo file net48 với .NET 8/10, kiểm built-in khả dụng từng năm và ID long.

## F10 · Selection Presets / Advanced Selection · M

**Vấn đề và thao tác.** Kỹ sư kiểm lặp cùng điều kiện mỗi tầng. Lưu preset từ Property Selection, chuyển view, Refresh, nạp preset, xem số khớp và xác nhận chọn.

**MVP.** Category và trường text có khóa ổn định, giá trị đã chọn, toán tử AND/OR toàn cục theo hành vi hiện tại. Lưu điều kiện, tính lại ID theo nguồn mới. Ngoài phạm vi có nhóm lồng, giá trị số đã format, link, chia sẻ mạng và lưu ID phần tử.

**Cấu trúc và bước làm.** (1) Thêm Models/SelectionPreset và Services/SelectionPresetStore theo mẫu [GridGetSettingsStore](../../VToolsV4/GridGet/Services/GridGetSettingsStore.cs), (2) dùng LoadSnapshotAsync và LoadValuesAsync của [PropertySelectionRevitGateway](../../VToolsV4/PropertySelection/Infrastructure/PropertySelectionRevitGateway.cs), (3) chặn OnValuePropertyChanged trong lúc hydrate, gọi BuildFilteredElementIds của [PropertySelectionViewModel](../../VToolsV4/PropertySelection/ViewModels/PropertySelectionViewModel.cs) một lần rồi ApplySelectionAsync sau xác nhận. API A1/A2 dùng collector và SetElementIds.

**Nghiệm thu và thử.** Nạp cùng preset trên hai view khác tập ID, so với chọn tay. Thiếu bất kỳ điều kiện nào phải báo và dừng, kể cả OR. Thử AND rỗng, hai giá trị cùng trường, preset hỏng, đổi view và bấm liên tiếp. Kiểm khóa category qua RevitElementId và culture so sánh giữa net48 và .NET mới.
