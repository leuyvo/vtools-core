// Project: vtools-core
// Component: Formwork Manager
// Purpose: Calculates formwork areas and volumes, including contact with neighboring elements.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;
using VToolsV4.Core.Adapters;
using VToolsV4.FormworkManager.Application.Ports;
using VToolsV4.FormworkManager.Models;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.FormworkManager.Services
{
    public interface IFormworkService
    {
        FormworkAnalysisResult AnalyzeElements(Document doc, ICollection<ElementId> selectionIds);
    }

    /// <summary>
    /// Legacy non-compiled service kept only as migration reference.
    /// New FormworkManager workflow should move through Application/UseCases and Application/Ports.
    /// </summary>
    public class FormworkService(IRevitApiAdapter revit, IFormworkGateway gateway) : IFormworkService
    {
        private static readonly BuiltInCategory[] SupportedCategories =
        [
            BuiltInCategory.OST_Walls,
            BuiltInCategory.OST_Floors,
            BuiltInCategory.OST_StructuralFraming,
            BuiltInCategory.OST_StructuralFoundation,
            BuiltInCategory.OST_StructuralColumns,
        ];


        public FormworkAnalysisResult AnalyzeElements(Document doc, ICollection<ElementId> selectionIds)
        {
            var result = new FormworkAnalysisResult();

            if (doc == null || selectionIds == null || selectionIds.Count == 0)
            {
                result.StatusMessage = Translate("Formwork_SelectSupported");
                return result;
            }

            double totalArea = 0;
            double totalVolume = 0;
            int count = 0;

            foreach (var id in selectionIds)
            {
                var element = doc.GetElement(id);
                if (!IsSupported(element))
                {
                    continue;
                }

                var item = FormworkItem.FromElement(element);
                if (item != null)
                {
                    result.Items.Add(item);
                    totalArea += item.AreaSquareMeters;
                    totalVolume += item.VolumeCubicMeters;
                    count++;
                }
            }

            result.TotalArea = Math.Round(totalArea, 2);
            result.TotalVolume = Math.Round(totalVolume, 2);
            result.ElementCount = count;
            result.StatusMessage = count > 0
                ? Translate("Formwork_AnalysisSummary", count, result.TotalArea, result.TotalVolume)
                : Translate("Formwork_NoSupportedElements");

            return result;
        }

        private static bool IsSupported(Element element)
        {
            if (element?.Category == null)
            {
                return false;
            }

            var builtInCategory = (BuiltInCategory)element.Category.Id.ToLong();
            return SupportedCategories.Contains(builtInCategory);
        }
    }
}
