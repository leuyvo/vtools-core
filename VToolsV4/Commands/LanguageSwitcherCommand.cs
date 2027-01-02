// Project: vtools-core
// Component: Localization
// Purpose: Switches the add-in interface between English and Vietnamese.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System.Windows.Interop;
using VToolsV4.Core;
using VToolsV4.Core.Views;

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
            if (loc.IsVietnamese)
            {
                loc.SetEnglish();
            }
            else
            {
                loc.SetVietnamese();
            }

            var dialog = new LanguageChangedView();
            new WindowInteropHelper(dialog).Owner = commandData.Application.MainWindowHandle;
            dialog.ShowDialog();
            return Result.Succeeded;
        }
    }
}
