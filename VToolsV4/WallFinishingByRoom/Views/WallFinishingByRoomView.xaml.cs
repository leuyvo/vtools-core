// Project: vtools-core
// Component: Wall Finishing By Room
// Purpose: Binds the finish wall window and forwards its opening and closing events.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.Windows;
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
    }
}
