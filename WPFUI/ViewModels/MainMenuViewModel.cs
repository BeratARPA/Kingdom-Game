using System.Windows.Input;
using WPFUI.Commands;
using WPFUI.Services;

namespace WPFUI.ViewModels
{
    public class MainMenuViewModel : ViewModelBase
    {
        public ICommand NavigateToNewGameCommand { get; }
        public ICommand NavigateToSavedGamesCommand { get; }
        public ICommand NavigateToSettingsCommand { get; }
        public ICommand NavigateToExitCommand { get; }

        public MainMenuViewModel()
        {
            NavigateToNewGameCommand = new RelayCommand(NavigateToNewGame);
            NavigateToSavedGamesCommand = new RelayCommand(NavigateToSavedGames);
            NavigateToSettingsCommand = new RelayCommand(NavigateToSettings);
            NavigateToExitCommand = new RelayCommand(NavigateToExit);
        }

        private void NavigateToNewGame(object obj)
        {
            GlobalVariables.Navigator.Navigate("NewGame");
        }

        private void NavigateToSavedGames(object obj)
        {
            GlobalVariables.Navigator.Navigate("SavedGames");
        }

        private void NavigateToSettings(object obj)
        {
            GlobalVariables.Navigator.Navigate("Settings");
        }

        private void NavigateToExit(object obj)
        {
            App.Current.Shutdown();
        }
    }
}
