// Project: vtools-core
// Component: Revit API context
// Purpose: Exposes the active document, API adapter, unit conversions, and element navigation.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using VToolsV4.Core.Adapters;

namespace VToolsV4.Core
{
    /// <summary>
    /// Concrete implementation of IRevitContext that wraps UIApplication.
    /// This class is the only place where Revit API types are directly used in the context layer.
    /// </summary>
    /// <remarks>
    /// Creates a new RevitContext wrapping the given UIApplication.
    /// </remarks>
    /// <param name="uiApp">The Revit UIApplication to wrap</param>
    public class RevitContext(UIApplication uiApp) : IRevitContext
    {
        public IRevitApiAdapter Api { get; } = RevitApiAdapterFactory.CreateAdapter(uiApp.Application);
        public IRevitExecutor Executor { get; } = new RevitExecutor(new RevitExternalEventRunner());
        ///// <summary>
        ///// Raises an external event with the provided action.
        ///// </summary>
        ///// <param name="action">The action to execute in the external event.</param>
        //public void RaiseExternalEvent(Action<object> action)
        //{
        //    Guard.ThrowIfNull(action);

        //    _externalEventRunner.Run(app => action(app));
        //}

        /// <summary>
        /// Gets the title of the active document.
        /// </summary>
        public string GetActiveDocumentTitle()
        {
            try
            {
                var doc = uiApp.ActiveUIDocument?.Document;
                return doc?.Title ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        /// <summary>
        /// Gets the Revit application version.
        /// </summary>
        public string GetRevitVersion()
        {
            try
            {
                return uiApp.Application?.VersionNumber ?? "Unknown";
            }
            catch
            {
                return "Unknown";
            }
        }

        /// <summary>
        /// Checks if there is an active document.
        /// </summary>
        public bool HasActiveDocument()
        {
            try
            {
                return uiApp.ActiveUIDocument?.Document != null;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Shows a message dialog using Revit's TaskDialog.
        /// This keeps ViewModels completely separated from Revit API types.
        /// </summary>
        /// <param name="title">The dialog title</param>
        /// <param name="message">The message to display</param>
        public void ShowDialog(string title, string message)
        {
            try
            {
                TaskDialog.Show(title, message);
            }
            catch
            {
                // Fallback to WPF MessageBox if TaskDialog fails
                System.Windows.MessageBox.Show(message, title);
            }
        }

        public double ConvertSquareFeetToSquareMeters(double feetArea)
        {
            return UnitUtils.ConvertFromInternalUnits(
                feetArea,
                UnitTypeId.SquareMeters
            );
        }

        public double ConvertCubicFeetToCubicMeters(double feetArea)
        {
            return UnitUtils.ConvertFromInternalUnits(
                feetArea,
                UnitTypeId.CubicMeters
            );
        }

        public void HighlightElement(long elementId)
        {
            var uidoc = uiApp.ActiveUIDocument;
            if (uidoc == null)
                return;
            ElementId[] ids = [RevitElementId.Create(elementId)];
            uidoc.Selection.SetElementIds(ids);
            uidoc.ShowElements(ids);
        }
    }
}
