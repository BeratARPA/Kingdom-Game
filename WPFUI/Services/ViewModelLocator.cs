using WPFUI.ViewModels;

namespace WPFUI.Services
{
    public class ViewModelLocator
    {
        private readonly ViewModelFactory _viewModelFactory;

        public ViewModelLocator(IServiceProvider serviceProvider)
        {
            _viewModelFactory = new ViewModelFactory(serviceProvider);
        }

        public MainMenuViewModel MainMenuViewModel => _viewModelFactory.Create<MainMenuViewModel>();
        public NewGameViewModel NewGameViewModel => _viewModelFactory.Create<NewGameViewModel>();
        public SettingsViewModel SettingsViewModel => _viewModelFactory.Create<SettingsViewModel>();
        public SavedGamesViewModel SavedGamesViewModel => _viewModelFactory.Create<SavedGamesViewModel>();
        public GameViewModel GameViewModel => _viewModelFactory.Create<GameViewModel>();
    }
}
