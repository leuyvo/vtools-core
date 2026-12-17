// Project: vtools-core
// Component: WPF view model infrastructure
// Purpose: Provides property change notification for data-bound view models.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace VToolsV4.Core.ViewModels
{
    /// <summary>
    /// Base ViewModel class implementing INotifyPropertyChanged
    /// </summary>
    public class ViewModelBase : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }
    }
}
