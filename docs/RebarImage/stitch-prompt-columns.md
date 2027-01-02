# Rebar Image · Google Stitch brief for parameter columns

Create three Vietnamese desktop mockup states of the same Rebar Image window for the VTools Core Revit add-in. Use the current amber design, the supplied `VTools_32x32.ico`, Segoe UI, and a compact engineering table. Use a 1360 × 720 desktop window. Use `#FFFFFF` for panels, `#FAFAFA` and `#F5F5F5` for secondary surfaces, `#EEEEEE` for dividers, `#212121` for text, `#FFC107` for main buttons and secondary borders, and `#FFECB3` for the selected row. Use dark text on buttons, visible keyboard focus, and status labels readable without color. Use fictional project data.

Keep the existing top row for choosing rebar or hosts and opening **Hướng dẫn**. The collapsible **Cài đặt ảnh** section contains the PNG folder, image size, font size, line weight, units, overwrite and skip-assigned options. The controls for choosing table columns belong in the **Danh sách thép** toolbar.

## State 1 · List and preview

- Place **Cột tham số (2)** and **Ẩn xem trước PNG** beside the **Danh sách thép** heading. Keep search and **Chỉ xử lý dòng lỗi đang hiện** below this toolbar.
- Use four fixed columns in this order **ID thép**, **Cấu kiện**, **PNG**, **Ảnh trong Revit**. Append **Số CK** and **iDECO_Number** as separate columns. Give each parameter its own named header and one value per row. Missing values have a dash. Preserve the ID while horizontally scrolling a wide table.
- Show a PNG preview with a red rebar arc, black dimensions, fit and zoom controls, and a dimension legend. Keep the selected row amber. Keep **Mở nhật ký**, **Tạo PNG**, **Tải lại ảnh**, and **Gán ảnh** in the footer.

## State 2 · Choose parameter columns

- Open a centered dialog titled **Cột tham số** from the list toolbar. The left pane has an accessible search field and checkboxes with names such as **Số CK**, **iDECO_Number**, **iDECO_TotalLength**, **DPU_ShapeCode**, **Bar Diameter**, and **Bar Length**.
- The right pane shows a numbered list titled **Thứ tự cột ở cuối bảng**. Initially remember the two applied columns. Show **DPU_ShapeCode** as a third pending column. Searching filters the catalogue and retains checked values. Checking a parameter appends it to the end of the pending order. Unchecking removes its column from the draft.
- Use **Hủy** and **Áp dụng** at the bottom. Apply updates the table in a single operation. Hủy and Escape discard changes.

## State 3 · Full-width list

- Hide the PNG preview and its legend. Expand the table across the whole workspace, keeping the selected element, active filters, and selected columns. Keep the toggle visible with the label **Hiện xem trước PNG**.
- Show the same four fixed columns with **Số CK**, **iDECO_Number**, **iDECO_TotalLength**, and **DPU_ShapeCode** after them. When the preview returns, fit the table to the available width with horizontal scrolling for extra columns.

Reuse the same window structure across the three states so the toolbar and data changes are easy to compare.
