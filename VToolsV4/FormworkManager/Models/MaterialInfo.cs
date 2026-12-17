// Project: vtools-core
// Component: Formwork Manager
// Purpose: Provides the ID and name of a material available for formwork analysis.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.FormworkManager.Models
{
    /// <summary>
    /// Clean abstraction for material information
    /// </summary>
    public class MaterialInfo(long materialId, string name)
    {
        public long MaterialId { get; set; } = materialId;
        public string Name { get; set; } = name;

        public override string ToString() => Name;
    }
}
