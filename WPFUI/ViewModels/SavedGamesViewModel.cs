using System.Windows.Input;
using WPFUI.Commands;
using WPFUI.Services;

namespace WPFUI.ViewModels
{
    public class SavedGamesViewModel : ViewModelBase
    {
        public ICommand NavigateToBackCommand { get; }

        public SavedGamesViewModel()
        {
            NavigateToBackCommand = new RelayCommand(NavigateToBack);
        }

        private void NavigateToBack(object obj)
        {
            GlobalVariables.Navigator.GoBack();
        }
    }
}
