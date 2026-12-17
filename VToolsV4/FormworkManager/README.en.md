# Formwork Manager

[Tiếng Việt](README.md)

Analyze formwork area and element volume in the current model, accounting for areas in contact with adjacent elements.

On the **VTools Core** tab, open **Formwork → Calculate Formwork**. In the Vietnamese interface, choose **Cốp pha → Tính toán Cốp pha**.

## Usage

Use the current element selection, choose the category and applicable filters, and click **Analyze Selection**. Review the results for each element before clicking **Save To Parameters**. In the Vietnamese interface, these buttons are labeled **Phân tích lựa chọn** and **Lưu Vào Parameter**, respectively.

## Results

The report shows the initial formwork area, the contact area, and the area remaining after subtracting the contact area. When you save, the command writes the results to the elements’ `LUV.FM.*` shared parameters.

[View the implementation](Infrastructure/FormworkRevitGateway.cs).
