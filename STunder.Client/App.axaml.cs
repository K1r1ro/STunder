using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using STunder.Client.Services;
using STunder.Client.ViewModels;
using STunder.Client.Views;
using STunder.Shared;

namespace STunder.Client;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var tokens = new TokenStore();
            var api = new ApiClient(tokens);
            var loginVm = new LoginViewModel(api, tokens);

            var window = new MainWindow();
            window.Root.Content = new LoginView { DataContext = loginVm };

            loginVm.LoggedIn += result => ShowShell(window, api, tokens, result.User);
            desktop.MainWindow = window;
        }
        base.OnFrameworkInitializationCompleted();
    }

    private static void ShowShell(MainWindow window, ApiClient api, TokenStore tokens, UserProfileDto user)
    {
        var shellVm = new ShellViewModel(api, tokens, user);

        shellVm.LogoutRequested += async () =>
        {
            try
            {
                await api.LogoutAsync();
            }
            catch
            {
                // Сервер недоступен — всё равно выходим, токены очистим ниже.
            }

            tokens.Clear();
            var loginVm = new LoginViewModel(api, tokens);
            loginVm.LoggedIn += result => ShowShell(window, api, tokens, result.User);
            window.Root.Content = new LoginView { DataContext = loginVm };
        };

        window.Root.Content = new ShellView { DataContext = shellVm };
    }
}