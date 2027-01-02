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
        private const double MinimumDiagramWindowHeight = 460;

        public CreateTilesView(CreateTilesViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            SizeChanged += (_, e) =>
            {
                var diagramHeight = e.NewSize.Height >= MinimumDiagramWindowHeight
                    ? new GridLength(1, GridUnitType.Star)
                    : new GridLength(0);
                RoomDiagramRow.Height = diagramHeight;
                SourceDiagramRow.Height = diagramHeight;
            };
            Loaded += (_, _) =>
            {
                if (viewModel.InitializeCommand.CanExecute(null))
                {
                    viewModel.InitializeCommand.Execute(null);
                }
            };
        }

        private void ShowRoomsTab(object sender, RoutedEventArgs e)
        {
            RoomsTab.IsSelected = true;
        }

        private void ShowSourcesTab(object sender, RoutedEventArgs e)
        {
            SourcesTab.IsSelected = true;
        }
    }
}
