# Rebar Image · Google Stitch brief

Design a high-fidelity 1320 × 730 desktop light-mode window for **Rebar Image**, a VTools Core add-in for Revit. The user is a structural detailer creating PNG bar shapes for reinforcement schedules. Set all UI text in Vietnamese and use synthetic project names, identifiers and statuses.

## Layout

- Match the VTools Core WPF theme in `VToolsV4/Resources/Styles.xaml`. Use Segoe UI, tabular numerals and dark keyboard focus rings. Use `#FFFFFF` for panels, `#FAFAFA` for the title bar and secondary surfaces, `#F5F5F5` for the work area, `#EEEEEE` for dividers and `#212121` for primary text. Use amber `#FFC107` with dark text for the dominant action and amber borders with dark text for secondary actions. Use `#FFECB3` for selected rows and warning backgrounds, with `#FFA000` as a stronger amber accent. Keep statuses readable as text and reserve red for the line in the rebar PNG.
- Use the supplied `VToolsV4/VTools_32x32.ico` on the title bar next to **Rebar Image**, displayed at 24 × 24 px.
- Directly below the title bar, put **Chọn thép**, **Chọn cấu kiện**, **Tải theo nhóm cấu kiện** and a right-aligned **Hướng dẫn** button. The third action opens a category checklist. The help button opens the Rebar Image guide.
- Add a collapsible **Cài đặt ảnh** strip with a short summary, such as **300 × 300 px · mm · Chữ 14 px · Nét 1 px**. Expanded settings include PNG folder, Browse, width, height, font size, line weight, unit, parameter editing, add parameter, refresh, skip assigned and overwrite.
- Split the work area into a wide list on the left (about 64%) and a PNG inspector on the right (about 36%). In the left panel, use a search field, **Chỉ xử lý dòng lỗi đang hiện**, and a dense table with ID, host, rebar mark, separate PNG and Revit assignment statuses, and a visible selected row. Show an error reason in the detail view. Additional host category and parameter data may appear as row details or optional columns.
- In the inspector, show the selected element ID, unit, and **− / Vừa khung / +** controls above a white preview. Draw a red rebar arc with legible black dimension labels. Under the preview, put **Cách đọc kích thước**, short definitions, and **Xem quy ước và ví dụ**. Keep the preview large enough to read its annotation at a glance.
- At the bottom, keep **Mở nhật ký** on the left and **Tạo PNG**, **Tải lại ảnh**, **Gán ảnh** grouped on the right. Prioritize Create when PNG needs to be generated, and Apply when a usable PNG is ready. Avoid step numbers that suggest every item requires Reload.

## Screens to generate

1. **Cung tròn.** Show illustrative ranges `R=18725–19346`, `C=3776–10408`, `f=92–738`, `L=3782–10547` in mm and `θ=11,2°–32,27°`. Keep the numeric values exactly as written.
2. **Năm đoạn thẳng.** In the same layout show a nearly continuous straight bar made of five consecutive segments with one `100–580` label per segment. In the inspector, explain that each label gives the min and max length of that segment across the set. Keep the main layout unchanged.
3. **Thiếu PNG.** Select an error row. Replace the image with a plain message describing the missing file, and visually prioritize **Tạo PNG**.

Show the actual window at desktop scale. Keep the table scannable, use recognizable form controls, and omit marketing copy, decoration and unrelated dashboard components. All Revit commands are mockup interactions.
