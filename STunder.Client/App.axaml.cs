using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Markup.Xaml.Templates;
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
        RequestedThemeVariant = ThemeStore.ToVariant(ThemeStore.Load());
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

            if (tokens.Load()) // есть сохранённый токен — пробуем войти без пароля
                _ = TryRestoreSessionAsync(window, api, tokens);
        }
        base.OnFrameworkInitializationCompleted();
    }

    // Пытается восстановить сессию по сохранённому токену.
    private static async Task TryRestoreSessionAsync(MainWindow window, ApiClient api, TokenStore tokens)
    {
        var savedToken = tokens.Token;

        try
        {
            var profile = await api.GetMeAsync(); // сервер проверит подпись и срок 6 часов

            if (tokens.Token != savedToken)
                return; // пользователь уже успел войти заново

            ShowShell(window, api, tokens, profile);
        }
        catch (UnauthorizedAccessException)
        {
            if (tokens.Token == savedToken)
                tokens.Clear(); // токен истёк или невалиден — остаёмся на экране входа
        }
        catch (Exception)
        {
            // Сервер недоступен — остаёмся на входе, файл не удаляем: попробуем в следующий запуск.
        }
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