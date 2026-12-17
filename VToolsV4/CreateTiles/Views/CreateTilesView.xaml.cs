// Project: vtools-core
// Component: Create Tiles
// Purpose: Binds the tile layout window and runs its initialization when it opens.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Windows;
using VToolsV4.CreateTiles.ViewModels;

namespace VToolsV4.CreateTiles.Views
{
    public partial class CreateTilesView : Window
    {
        public CreateTilesView(CreateTilesViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            Loaded += (_, _) =>
            {
                if (viewModel.InitializeCommand.CanExecute(null))
                {
                    viewModel.InitializeCommand.Execute(null);
                }
            };
        }
    }
}
