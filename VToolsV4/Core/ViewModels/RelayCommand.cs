// Project: vtools-core
// Component: WPF command infrastructure
// Purpose: Wraps execute and can-execute delegates in a WPF ICommand.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.Windows.Input;

namespace VToolsV4.Core.ViewModels
{
    /// <summary>
    /// Relay Command implementation for MVVM pattern
    /// </summary>
    public class RelayCommand(Action<object?> execute, Predicate<object?>? canExecute = null) : ICommand
    {
        private readonly Action<object?> _execute = execute ?? throw new ArgumentNullException(nameof(execute));

        public bool CanExecute(object? parameter)
        {
            return canExecute == null || canExecute(parameter);
        }

        public void Execute(object? parameter)
        {
            _execute(parameter);
        }

        public event EventHandler? CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }
    }
}
