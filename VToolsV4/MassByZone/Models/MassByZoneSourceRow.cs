namespace VToolsV4.MassByZone.Models;

public sealed record PickedLinkedElement(LinkedElementKey Key, string SourceDocument, string ElementName)
{
    public string Link => $"{SourceDocument} [{Key.LinkInstanceId}]";
}
