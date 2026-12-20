using System;
using System.Net.Http;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using STunder.Client.Services;
using STunder.Shared;  

namespace STunder.Client.ViewModels;

public partial class LoginViewModel : ObservableObject
{
    private readonly ApiClient _api;
    private readonly TokenStore _tokens;

    public LoginViewModel(ApiClient api, TokenStore token)
    {
        _api = api;
        _tokens = token;
    }

    [ObservableProperty]
    private string _login = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private bool _showPassword;

    [ObservableProperty]
    private bool _rememberMe = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string? _errorMessage;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoginCommand))]
    private bool _isBusy;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public event Action<LoginResponse>? LoggedIn;

    private bool CanLogin() => !IsBusy;

    [RelayCommand]
    private void TogglePassword() => ShowPassword = !ShowPassword;

    [RelayCommand(CanExecute = nameof(CanLogin))]
    private async Task LoginAsync()
    {
        ErrorMessage = null;

        var login = Login.Trim();
        if (login.Length == 0 || Password.Length == 0)
        {
            ErrorMessage = "Введите логин и пароль";
            return;
        }

        IsBusy = true;
        try
        {
            var result = await _api.LoginAsync(login, Password);
            _tokens.Set(result.AccessToken);
            Password = string.Empty;
            LoggedIn?.Invoke(result);
        }
        catch (InvalidCredentialsException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (TaskCanceledException)
        {
            ErrorMessage = "Сервер не отвечает.";
        }
        catch (HttpRequestException)
        {
            ErrorMessage = "Нет связи с сервером. Проверьте подключение.";
        }
        finally
        {
            IsBusy = false;
        }
    }
}