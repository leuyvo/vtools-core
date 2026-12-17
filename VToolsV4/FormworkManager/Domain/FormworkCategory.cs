// Project: vtools-core
// Component: Formwork Manager
// Purpose: Maps Revit category identifiers to formwork analysis categories.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;

namespace VToolsV4.FormworkManager.Domain
{
    public enum FormworkCategoryKind
    {
        Unknown = 0,
        Floor,
        Beam,
        Column,
        Wall,
        Foundation
    }

    public sealed record FormworkCategory(
        FormworkCategoryKind Kind,
        long RevitCategoryId,
        string DisplayName
    )
    {
        public static readonly FormworkCategory Floor = new(
            FormworkCategoryKind.Floor,
            -2000032L,
            "Floor"
        );

        public static readonly FormworkCategory Beam = new(
            FormworkCategoryKind.Beam,
            -2001320L,
            "Beam"
        );

        public static readonly FormworkCategory Column = new(
            FormworkCategoryKind.Column,
            -2001330L,
            "Column"
        );

        public static readonly FormworkCategory Wall = new(
            FormworkCategoryKind.Wall,
            -2000011L,
            "Wall"
        );

        public static readonly FormworkCategory Foundation = new(
            FormworkCategoryKind.Foundation,
            -2001300L,
            "Foundation"
        );

        public static readonly FormworkCategory Unknown = new(
            FormworkCategoryKind.Unknown,
            0,
            "Unknown"
        );

        public static IReadOnlyList<FormworkCategory> Supported { get; } =
        [
            Floor,
            Beam,
            Column,
            Wall,
            Foundation
        ];

        public static FormworkCategory FromRevitCategoryId(long revitCategoryId)
        {
            return revitCategoryId switch
            {
                -2000032L => Floor,
                -2001320L => Beam,
                -2001330L => Column,
                -2000011L => Wall,
                -2001300L => Foundation,
                _ => Unknown
            };
        }
    }
}
