namespace VToolsV4.BeamViewSection.Models;

public sealed record BeamSectionNamePreview(
    long ElementId,
    string BeamName,
    string VerticalName,
    string HorizontalNames,
    string Status);
