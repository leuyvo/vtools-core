// Project: vtools-core
// Component: Revit API context
// Purpose: Runs queued operations through a Revit external event.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using Autodesk.Revit.UI;

namespace VToolsV4.Core
{
    public sealed class RevitExternalEventRunner : IExternalEventHandler
    {
        private Action<UIApplication>? _action;

        public ExternalEvent ExternalEvent { get; }

        public event EventHandler<Exception>? Failed;

        public RevitExternalEventRunner()
        {
            ExternalEvent = ExternalEvent.Create(this);
        }

        public void Run(Action<UIApplication> action)
        {
            _action = action ?? throw new ArgumentNullException(nameof(action));
            ExternalEvent.Raise();
        }

        public void Execute(UIApplication app)
        {
            try
            {
                //System.Windows.MessageBox.Show($"RevitExternalEventRunner Thread: {System.Threading.Thread.CurrentThread.ManagedThreadId}");
                _action?.Invoke(app);
            }
            catch (Exception ex)
            {
                Failed?.Invoke(this, ex);
            }
            finally
            {
                _action = null;
            }
        }

        public string GetName() => nameof(RevitExternalEventRunner);
    }
}