using WPFUI.Services;

namespace WPFUI.ViewModels
{
    public class ShellViewModel : ViewModelBase
    {
        public ShellViewModel()
        {
            GlobalVariables.Navigator.SetFrame(GlobalVariables.Shell.MainFrame);
            GlobalVariables.Navigator.Navigate("MainMenu");
        }
    }
}
