# Export to Excel

[Tiếng Việt](README.md)

Export schedules or Revit element parameter values to an Excel `.xlsx` file.

In Revit, go to **VTools Core → Export → Export to Excel**.

## Usage

To export a schedule, select it on the **From Schedules** tab (**Từ bảng thống kê**). To export element data, open **From Elements** (**Từ phần tử**), select the elements and parameters to export, and arrange the columns. Choose where to save the Excel file.

## Results

The Excel file contains the schedule rows or the parameter values from the selected elements.

[View the implementation](Infrastructure/ExportToExcelRevitGateway.cs).
