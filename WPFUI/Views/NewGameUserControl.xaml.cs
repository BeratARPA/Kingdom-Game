using System;
using System.Diagnostics;
using System.Windows.Controls;
using System.Windows.Input;
using WPFUI.ViewModels;

namespace WPFUI.Views
{
    /// <summary>
    /// Interaction logic for NewGameUserControl.xaml
    /// </summary>
    public partial class NewGameUserControl : UserControl
    {
        private NewGameViewModel _viewModel = null;

        public NewGameUserControl()
        {
            InitializeComponent();

            if (DataContext is NewGameViewModel viewModel)
            {
                _viewModel = viewModel;
            }
        }

        private void Image_MouseMove(object sender, MouseEventArgs e)
        {
            var pos = e.GetPosition(MapImage);

            if (_viewModel.GameMap == null) return;

            int tileX = (int)(pos.X / _viewModel.TileSize);
            int tileY = (int)(pos.Y / _viewModel.TileSize);
            var tile = _viewModel.GameMap.GetTile(tileX, tileY);

            Debug.WriteLine($"Mouse Position: {pos.X}, {pos.Y} - Tile: {tile}");
        }
    }
}
