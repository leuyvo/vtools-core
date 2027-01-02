// Project: vtools-core
// Component: Wall Finishing By Room
// Purpose: Binds the finish wall window and forwards its opening and closing events.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.Windows;
using System.Windows.Threading;
using VToolsV4.WallFinishingByRoom.ViewModels;

namespace VToolsV4.WallFinishingByRoom.Views
{
    public partial class WallFinishingByRoomView : Window
    {
        public WallFinishingByRoomView(WallFinishingByRoomViewModel viewModel)
        {
            Guard.ThrowIfNull(viewModel);

            InitializeComponent();
            DataContext = viewModel;
            Loaded += (_, _) =>
            {
                if (viewModel.InitializeCommand.CanExecute(null))
                {
                    viewModel.InitializeCommand.Execute(null);
                }
            };
            Closing += (_, _) => viewModel.CloseCommand.Execute(null);
        }

        private void OpenParameterPairs_Click(object sender, RoutedEventArgs e)
        {
            ParameterPairsTab.IsSelected = true;
            Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => RoomParamInput.Focus()));
        }
    }
}
