using Microsoft.Extensions.DependencyInjection;
using System.Windows.Controls;
using WPFUI.Views;

namespace WPFUI.Services
{
    public class NavigatorService
    {
        private readonly IServiceProvider _serviceProvider;
        private Frame _frame;

        public NavigatorService(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
            _frame = GlobalVariables.Shell?.MainFrame ?? null;
        }

        public void SetFrame(Frame frame)
        {
            _frame = frame ?? GlobalVariables.Shell.MainFrame;
        }

        public void Navigate(string viewName, object? parameter = null)
        {
            if (_frame == null)
            {
                throw new InvalidOperationException("Frame is not null!");
            }

            if (string.IsNullOrWhiteSpace(viewName))
            {
                _frame.Content = null;
                return;
            }

            Type pageType = viewName switch
            {
                "MainMenu" => typeof(MainMenuUserControl),
                "NewGame" => typeof(NewGameUserControl),
                "SavedGames" => typeof(SavedGamesUserControl),
                "Settings" => typeof(SettingsUserControl),
                "Game" => typeof(GameUserControl),
                _ => throw new InvalidOperationException($"No view found for {viewName}")
            };

            Navigate(pageType, parameter, viewName);
        }

        private void Navigate(Type pageType, object? parameter = null, string viewName = null)
        {
            var page = (UserControl)_serviceProvider.GetRequiredService(pageType) ?? throw new InvalidOperationException($"Could not create instance of {pageType.Name}");

            if (parameter != null)
            {
                if (page.IsLoaded)
                {
                    var viewModel = page.DataContext as dynamic;
                    viewModel?.SetParameter(parameter);
                }
                else
                {
                    page.Loaded += (s, e) =>
                    {
                        var viewModel = page.DataContext as dynamic;
                        viewModel?.SetParameter(parameter);
                    };
                }
            }

            _frame.Navigate(page, viewName);
        }

        public void GoBack()
        {
            if (_frame == null)
                throw new InvalidOperationException("Frame is not set!");

            if (_frame.CanGoBack)
                _frame.GoBack();
        }

        public void GoForward()
        {
            if (_frame == null)
                throw new InvalidOperationException("Frame is not set!");

            if (_frame.CanGoForward)
                _frame.GoForward();
        }
    }
}
