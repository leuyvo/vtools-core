// Project: vtools-core
// Component: Revit API context
// Purpose: Defines the document and application context exposed to add-in tools.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using VToolsV4.Core.Adapters;

namespace VToolsV4.Core
{
    /// <summary>
    /// Interface for Revit context abstraction.
    /// This abstraction separates WPF UI (ViewModels) from direct Revit API dependencies.
    /// ViewModels use this interface instead of directly referencing Autodesk.Revit.UI.UIApplication.
    /// </summary>
    public interface IRevitContext
    {
        ///// <summary>
        ///// Executes an action as an external event in Revit.
        ///// Use this to invoke Revit API calls that must run in the Revit main thread.
        ///// </summary>
        ///// <param name="action">The action to execute. Receives a context object that can be used to access Revit API.</param>
        //void RaiseExternalEvent(Action<object> action);

        /// <summary>
        /// Gets the document title from the active document.
        /// Returns empty string if no document is active.
        /// </summary>
        string GetActiveDocumentTitle();

        /// <summary>
        /// Gets the Revit application version.
        /// </summary>
        string GetRevitVersion();

        /// <summary>
        /// Checks if a document is currently active.
        /// </summary>
        bool HasActiveDocument();

        /// <summary>
        /// Shows a message dialog using Revit's TaskDialog.
        /// This keeps ViewModels completely separated from Revit API types.
        /// </summary>
        /// <param name="title">The dialog title</param>
        /// <param name="message">The message to display</param>
        void ShowDialog(string title, string message);

        // NEW: version-agnostic API access
        IRevitApiAdapter Api { get; }

        // NEW: application boundary for clean MVVM
        IRevitExecutor Executor { get; }

        //// NEW: tool-agnostic selection API (no Autodesk types leak to VM)
        //IReadOnlyList<long> GetSelectedElementIds();

        double ConvertSquareFeetToSquareMeters(double feetArea);
        double ConvertCubicFeetToCubicMeters(double feetArea);
        void HighlightElement(long elementId);
    }
}
