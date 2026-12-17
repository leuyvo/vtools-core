// Project: vtools-core
// Component: Excavation
// Purpose: Represents a selectable display color for excavation and backfill results.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Windows.Media;

namespace VToolsV4.Excavation.ViewModels
{
    public sealed class ColorOption
    {
        public ColorOption(string name, string hex)
        {
            Name = name;
            Hex = hex;
            Brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            Brush.Freeze();
        }

        public string Name { get; }
        public string Hex { get; }
        public Brush Brush { get; }
    }
}
