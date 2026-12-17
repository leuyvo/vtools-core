// Project: vtools-core
// Component: Revit shared parameters
// Purpose: Defines the shared parameter file path and parameter identifiers for formwork and shading.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.IO;

namespace VToolsV4.Core.Constants
{
    public static class ParameterConstants
    {
        public static string ParameterSharedFilePath(string version) => Path.Combine(
            FolderConstants.UserAddinVersionContentFolderPath(version),
            "SharedParameters.txt"
        );
        #region Formwork_Manager
        public const string Parameter__Formwork_Manager_SP_Group_Name = "LUV_Formwork_Manager";

        public const string Parameter__Formwork_Manager_Formwork_Area = "LUV.FM.Formwork_Area";
        public const string Parameter__Formwork_Manager_Formwork_Area__Desc = "Formwork area";
        public const string Parameter__Formwork_Manager_Formwork_Area__Guid = "94359497-b4b4-4d12-bf8f-7cc570006900";

        public const string Parameter__Formwork_Manager_Original_Formwork_Area = "LUV.FM.Original_Formwork_Area";
        public const string Parameter__Formwork_Manager_Original_Formwork_Area__Desc = "Original formwork area without intersection area";
        public const string Parameter__Formwork_Manager_Original_Formwork_Area__Guid = "30c7f5a7-40c9-4cfb-86b1-e39ca234f4b8";

        public const string Parameter__Formwork_Manager_Intersection_Area = "LUV.FM.Intersection_Area";
        public const string Parameter__Formwork_Manager_Intersection_Area__Desc = "Intersection area with other structural elements";
        public const string Parameter__Formwork_Manager_Intersection_Area__Guid = "7231285a-4017-4edc-9ee1-391e9e8f02b8";

        public const string Parameter__Formwork_Manager_Side_Formwork_Area = "LUV.FM.Side_Formwork_Area";
        public const string Parameter__Formwork_Manager_Side_Formwork_Area__Desc = "Side formwork area";
        public const string Parameter__Formwork_Manager_Side_Formwork_Area__Guid = "3c28fd4e-20b6-4651-b98f-76cd8ea0a187";

        public const string Parameter__Formwork_Manager_Bottom_Formwork_Area = "LUV.FM.Bottom_Formwork_Area";
        public const string Parameter__Formwork_Manager_Bottom_Formwork_Area__Desc = "Bottom formwork area";
        public const string Parameter__Formwork_Manager_Bottom_Formwork_Area__Guid = "99fdd965-ce29-423a-b5fc-0d05b03c6a08";

        public const string Parameter__Formwork_Manager_Intersection_Beam_Area = "LUV.FM.Intersection_Beam_Area";
        public const string Parameter__Formwork_Manager_Intersection_Beam_Area__Desc = "Intersection area with beams";
        public const string Parameter__Formwork_Manager_Intersection_Beam_Area__Guid = "02788bba-65d3-4195-9da3-7ec12bbcebc7";

        public const string Parameter__Formwork_Manager_Intersection_Floor_Area = "LUV.FM.Intersection_Floor_Area";
        public const string Parameter__Formwork_Manager_Intersection_Floor_Area__Desc = "Intersection area with floors";
        public const string Parameter__Formwork_Manager_Intersection_Floor_Area__Guid = "fa8e8b44-9cbc-46c0-895e-b0e057de5abe";

        public const string Parameter__Formwork_Manager_Intersection_Column_Area = "LUV.FM.Intersection_Column_Area";
        public const string Parameter__Formwork_Manager_Intersection_Column_Area__Desc = "Intersection area with columns";
        public const string Parameter__Formwork_Manager_Intersection_Column_Area__Guid = "917abd0e-00aa-4a28-817d-012b3ecc9644";

        public const string Parameter__Formwork_Manager_Intersection_Wall_Area = "LUV.FM.Intersection_Wall_Area";
        public const string Parameter__Formwork_Manager_Intersection_Wall_Area__Desc = "Intersection area with walls";
        public const string Parameter__Formwork_Manager_Intersection_Wall_Area__Guid = "7906bc69-fb62-4dcf-b07b-c9ce669da552";

        public const string Parameter__Formwork_Manager_Intersection_Foundation_Area = "LUV.FM.Intersection_Foundation_Area";
        public const string Parameter__Formwork_Manager_Intersection_Foundation_Area__Desc = "Intersection area with foundations";
        public const string Parameter__Formwork_Manager_Intersection_Foundation_Area__Guid = "41607b72-d424-4671-98f5-ef4d21b9defd";

        public const string Parameter__Formwork_Manager_Intersection_Beam_Area_Text = "LUV.FM.Intersection_Beam_Area_Text";
        public const string Parameter__Formwork_Manager_Intersection_Beam_Area_Text__Desc = "Intersection area details";
        public const string Parameter__Formwork_Manager_Intersection_Beam_Area_Text__Guid = "c133dcd7-968d-4f39-961a-18cacac66f3f";

        public const string Parameter__Formwork_Manager_Intersection_Floor_Area_Text = "LUV.FM.Intersection_Floor_Area_Text";
        public const string Parameter__Formwork_Manager_Intersection_Floor_Area_Text__Desc = "Intersection area details";
        public const string Parameter__Formwork_Manager_Intersection_Floor_Area_Text__Guid = "03e8f2d3-1918-43f5-ab84-a8c9d86b61a5";

        public const string Parameter__Formwork_Manager_Intersection_Column_Area_Text = "LUV.FM.Intersection_Column_Area_Text";
        public const string Parameter__Formwork_Manager_Intersection_Column_Area_Text__Desc = "Intersection area details";
        public const string Parameter__Formwork_Manager_Intersection_Column_Area_Text__Guid = "29a38f71-2468-48ef-b0de-594c43edb88f";

        public const string Parameter__Formwork_Manager_Intersection_Wall_Area_Text = "LUV.FM.Intersection_Wall_Area_Text";
        public const string Parameter__Formwork_Manager_Intersection_Wall_Area_Text__Desc = "Intersection area details";
        public const string Parameter__Formwork_Manager_Intersection_Wall_Area_Text__Guid = "b898c93f-44cb-4fc1-bf5f-4831b3c76d97";

        public const string Parameter__Formwork_Manager_Intersection_Foundation_Area_Text = "LUV.FM.Intersection_Foundation_Area_Text";
        public const string Parameter__Formwork_Manager_Intersection_Foundation_Area_Text__Desc = "Intersection area details";
        public const string Parameter__Formwork_Manager_Intersection_Foundation_Area_Text__Guid = "b064cb39-f190-452b-9dad-afbd10da2a3b";

        public const string Parameter__Formwork_Manager_Formwork_Error_Text = "LUV.FM.Formwork_Error_Text";
        public const string Parameter__Formwork_Manager_Formwork_Error_Text__Desc = "Formwork error details";
        public const string Parameter__Formwork_Manager_Formwork_Error_Text__Guid = "1b31f95d-9dbf-44ca-89ad-31b4176cc0bd";
        #endregion

        #region Shaded_On_Plane
        public const string Parameter__Shaded_On_Plane_SP_Group_Name = "LUV_Shading_On_GroundPlane";
        public const string Parameter__Shaded_On_Plane_Shading_Area = "LUV.Shading_Area";
        public const string Parameter__Shaded_On_Plane_Shading_Area__Desc = "Shading area on the selected ground plane.";
        public const string Parameter__Shaded_On_Plane_Shading_Area__Guid = "4a6c4769-40f6-4c55-8cdd-2d4cc2872c62";
        #endregion
    }
}
