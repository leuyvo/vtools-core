// Project: vtools-core
// Component: Revit API context
// Purpose: Dispatches a deferred action on Revit's Idling event.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Events;
using System;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.Core
{
    /// <summary>
    /// Handler for Revit Idle events to execute actions outside of Revit API context
    /// </summary>
    public class RevitHandler
    {
        private Action<UIApplication>? _action;
        private UIApplication? _uiApp;

        /// <summary>
        /// Gets or sets the action to be executed
        /// </summary>
        public Action<UIApplication>? Action
        {
            get => _action;
            set
            {
                _action = value;
                if (_action != null && _uiApp != null)
                {
                    _uiApp.Idling += OnIdling;
                }
            }
        }

        /// <summary>
        /// Raises the action
        /// </summary>
        public void Raise(UIApplication uiApp)
        {
            _uiApp = uiApp;
            if (_action != null)
            {
                _uiApp.Idling += OnIdling;
            }
        }

        private void OnIdling(object? sender, IdlingEventArgs e)
        {
            var uiApp = sender as UIApplication;
            if (uiApp == null)
            {
                return;
            }

            // Unsubscribe first (use the same instance that was subscribed)
            _uiApp?.Idling -= OnIdling;

            try
            {
                _action?.Invoke(uiApp);
            }
            catch (Exception ex)
            {
                TaskDialog.Show(Translate("Error"), Translate("Core_CommandExecutionFailed", ex.Message));
            }
            finally
            {
                _action = null;
                _uiApp = null;
            }
        }
    }
}
