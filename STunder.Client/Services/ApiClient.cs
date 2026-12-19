using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using STunder.Shared;

namespace STunder.Client.Services;

public partial class ApiClient
{
    private const string FallbackServerUrl = "http://localhost:5080"; //адрес на случай, если appsettings.json не найден

    private readonly HttpClient _http;
    private readonly TokenStore? _tokens;

    public string ServerUrl { get; }

    public ApiClient(TokenStore? tokens = null)
    {
        _tokens = tokens;
        ServerUrl = ReadServerUrl();

        _http = new HttpClient
        {
            BaseAddress = new Uri(ServerUrl), // юазовый адрес сервера 
            Timeout = TimeSpan.FromSeconds(60) //максимум, сколько ждём ответ.
        };
    }

    public async Task<LoginResponse> LoginAsync( // Вход
    // То что ввел пользователь
        string login, 
        string password,
        CancellationToken ct = default) 
    {
        using var response = await _http.PostAsJsonAsync( ///  отправить POST  на сервер 
            "api/auth/login",
            new LoginRequest(login, password),
            ct);

        if (response.StatusCode == HttpStatusCode.Unauthorized) // 401 Неверный логин или пароль журнала
        {
            throw new InvalidCredentialsException("Неверный логин или пароль журнала");
        }

        if (!response.IsSuccessStatusCode) 
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException(
                $"Сервер вернул {(int)response.StatusCode}: {body}");
        }

        var result = await response.Content.ReadFromJsonAsync<LoginResponse>(ct);

        return result ?? throw new HttpRequestException("Сервер вернул пустой ответ");
    }

    public async Task<UserProfileDto> GetMeAsync(CancellationToken ct = default) // Профиль польователя по токену
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/me");

        if (!string.IsNullOrWhiteSpace(_tokens?.Token))
        {
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", _tokens.Token);
        }

        using var response = await _http.SendAsync(request, ct);

        if (response.StatusCode == HttpStatusCode.Unauthorized) ///401  Токен недействителен или истёк
        {
            throw new UnauthorizedAccessException("Токен недействителен или истёк");
        }

        response.EnsureSuccessStatusCode();

        var profile = await response.Content.ReadFromJsonAsync<UserProfileDto>(ct); // читаем UserProfileDto  из ответа сервера 

        return profile ?? throw new HttpRequestException("Сервер вернул пустой ответ");
    }

    private static string ReadServerUrl() // чтение адреса 
    {
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
            if (!File.Exists(path))
            {
                return FallbackServerUrl;
            }

            using var stream = File.OpenRead(path);
            using var document = JsonDocument.Parse(stream);

            return document.RootElement.TryGetProperty("ServerUrl", out var value)
                ? value.GetString() ?? FallbackServerUrl
                : FallbackServerUrl;
        }
        catch (Exception)
        {
            return FallbackServerUrl;
        }
    }
}

public sealed class InvalidCredentialsException : Exception
{
    public InvalidCredentialsException(string message) : base(message)
    {
    }
}