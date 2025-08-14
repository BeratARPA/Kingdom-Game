using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using WPFUI.Services;
using WPFUI.ViewModels;
using WPFUI.Views;

namespace WPFUI
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {

        private void ConfigureServices(IServiceCollection services)
        {
            services.AddSingleton<NavigatorService>();

            services.AddSingleton<GameViewModel>();
            services.AddSingleton<GameUserControl>();

            services.AddSingleton<NewGameViewModel>();
            services.AddSingleton<NewGameUserControl>();

            services.AddSingleton<SavedGamesViewModel>();
            services.AddSingleton<SavedGamesUserControl>();

            services.AddSingleton<SettingsViewModel>();
            services.AddSingleton<SettingsUserControl>();

            services.AddSingleton<MainMenuViewModel>();
            services.AddSingleton<MainMenuUserControl>();

            services.AddSingleton<Shell>();
            services.AddSingleton<ShellViewModel>();
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var serviceCollection = new ServiceCollection();
            ConfigureServices(serviceCollection);
            var serviceProvider = serviceCollection.BuildServiceProvider();

            Resources.Add("ViewModelLocator", new ViewModelLocator(serviceProvider));

            var navigatorService = serviceProvider.GetRequiredService<NavigatorService>();
            GlobalVariables.Navigator = navigatorService;

            var shell = serviceProvider.GetRequiredService<Shell>();
            GlobalVariables.Shell = shell;
            shell.DataContext = serviceProvider.GetRequiredService<ShellViewModel>();
            shell.Show();
        }
    }
}
