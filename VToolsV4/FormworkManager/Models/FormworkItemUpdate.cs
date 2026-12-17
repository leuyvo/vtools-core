// Project: vtools-core
// Component: Formwork Manager
// Purpose: Carries computed volume, formwork areas, and intersection details for an element.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;

using VToolsV4.FormworkManager.Domain;

namespace VToolsV4.FormworkManager.Models
{
    public sealed class FormworkItemUpdate
    {
        public required string UniqueId { get; init; }
        public double Volume { get; set; }
        /// <summary>
        /// Gets or sets the original area of formwork before any modifications.<br />
        /// -1: indicates that the original area is not set.
        /// </summary>
        public double OriginalFormworkArea { get; set; }
        public double SideFormworkArea { get; set; }
        public double BottomFormworkArea { get; set; }
        public double TotalIntersectionFormworkArea { get; private set; }
        public List<FormworkItemIntersection> IntersectionFloors { get; init; } = [];
        public List<FormworkItemIntersection> IntersectionBeams { get; init; } = [];
        public List<FormworkItemIntersection> IntersectionColumns { get; init; } = [];
        public List<FormworkItemIntersection> IntersectionWalls { get; init; } = [];
        public List<FormworkItemIntersection> IntersectionFoundations { get; init; } = [];

        public List<string> ErrorMessages { get; init; } = [];
        public string BuildErrorMessage()
        {
            return string.Join(";", ErrorMessages);
        }

        public double FormworkArea => OriginalFormworkArea - TotalIntersectionFormworkArea;
        public double IntersectionFloorArea { get; private set; } = 0;
        public double IntersectionBeamArea { get; private set; } = 0;
        public double IntersectionColumnArea { get; private set; } = 0;
        public double IntersectionWallArea { get; private set; } = 0;
        public double IntersectionFoundationArea { get; private set; } = 0;

        public string IntersectionFloorAreaText { get; set; } = "";
        public string IntersectionBeamAreaText { get; set; } = "";
        public string IntersectionColumnAreaText { get; set; } = "";
        public string IntersectionWallAreaText { get; set; } = "";
        public string IntersectionFoundationAreaText { get; set; } = "";

        public void AddIntersection(FormworkItemIntersection intersection, long categoryId)
        {
            switch (FormworkCategory.FromRevitCategoryId(categoryId).Kind)
            {
                case FormworkCategoryKind.Floor:
                    IntersectionFloors.Add(intersection);
                    IntersectionFloorArea += intersection.IntersectionArea;
                    break;
                case FormworkCategoryKind.Beam:
                    IntersectionBeams.Add(intersection);
                    IntersectionBeamArea += intersection.IntersectionArea;
                    break;
                case FormworkCategoryKind.Column:
                    IntersectionColumns.Add(intersection);
                    IntersectionColumnArea += intersection.IntersectionArea;
                    break;
                case FormworkCategoryKind.Wall:
                    IntersectionWalls.Add(intersection);
                    IntersectionWallArea += intersection.IntersectionArea;
                    break;
                case FormworkCategoryKind.Foundation:
                    IntersectionFoundations.Add(intersection);
                    IntersectionFoundationArea += intersection.IntersectionArea;
                    break;
            }
            TotalIntersectionFormworkArea += intersection.IntersectionArea;
        }

    }

    public sealed class FormworkItemIntersection
    {
        public long ElementId { get; init; }
        public double IntersectionArea { get; init; }
    }
}
