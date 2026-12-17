// Project: vtools-core
// Component: Localization
// Purpose: Switches the add-in interface between English and Vietnamese.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using VToolsV4.Core;

namespace VToolsV4.Commands
{
    /// <summary>
    /// External Command for switching application language
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public class LanguageSwitcherCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            var loc = LocalizationManager.Instance;
            
            // Toggle between English and Vietnamese
            if (loc.IsEnglish)
            {
                loc.SetVietnamese();
                TaskDialog.Show(loc.GetString("Language"), 
                    $"{loc.GetString("Language")}: {loc.GetString("Vietnamese")}");
            }
            else
            {
                loc.SetEnglish();
                TaskDialog.Show(loc.GetString("Language"), 
                    $"{loc.GetString("Language")}: {loc.GetString("English")}");
            }

            return Result.Succeeded;
        }
    }
}
