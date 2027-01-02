namespace VToolsV4.Excavation.Models;

public sealed record ExcavationZoneSummary(
    ExcavationElementItem Zone,
    double? CutVolume,
    double? FillVolume,
    string Status);
