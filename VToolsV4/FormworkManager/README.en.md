# Formwork Manager

[Tiếng Việt](README.md)

Analyze formwork area and element volume in the current model, accounting for areas in contact with adjacent elements.

On the **VTools Core** tab, open **Formwork → Calculate Formwork**. In the Vietnamese interface, choose **Cốp pha → Tính toán Cốp pha**.

## Usage

Click **Get Selection** to retrieve elements from Revit. Choose a category and a material if needed, then click **Analyze Selection**. Review the three area columns before clicking **Save To Parameters**. Open **Report** to view the log or choose an element name parameter. Run the analysis again after adding elements or changing the analysis settings.

## Results

The report shows the initial formwork area, the contact area, and the area remaining after subtracting the contact area. When you save, the command writes the results to the elements’ `LUV.FM.*` shared parameters.

[View the implementation](Infrastructure/FormworkRevitGateway.cs).
