using System.Windows.Input;
using WPFUI.Commands;
using WPFUI.Services;

namespace WPFUI.ViewModels
{
    public class SettingsViewModel : ViewModelBase
    {
        public ICommand NavigateToBackCommand { get; }

        public SettingsViewModel()
        {
            NavigateToBackCommand = new RelayCommand(NavigateToBack);
        }

        private void NavigateToBack(object obj)
        {
            GlobalVariables.Navigator.GoBack();
        }
    }
}
