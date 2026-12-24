using System.Collections.Generic;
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
    private const string FallbackServerUrl = "http://192.168.88.180:5080"; //адрес на случай, если appsettings.json не найден

    private readonly HttpClient _http;
    private readonly TokenStore? _tokens;

    public string ServerUrl { get; }

    public ApiClient(TokenStore? tokens = null)
    {
        _tokens = tokens;
        ServerUrl = ReadServerUrl();

        _http = new HttpClient
        {
            BaseAddress = new Uri(ServerUrl), // базовый адрес сервера 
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
            throw new InvalidCredentialsException("Неверный логин или пароль");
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

    // GET /health — проверка, жив ли сервер. Токен не нужен.
    public async Task<bool> IsServerAvailableAsync(CancellationToken ct = default)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));

            using var response = await _http.GetAsync("health", ct);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false; // сервер выключен, нет сети, таймаут
        }
    }
        // POST /api/auth/logout — пометить пользователя офлайн (best-effort).
    public async Task LogoutAsync(CancellationToken ct = default)
    {
        using var request = CreateAuthorizedRequest(HttpMethod.Post, "api/auth/logout");
        using var response = await _http.SendAsync(request, ct);
        // Если сервер вернул 401/404 или недоступен — не критично:
        // выход всё равно должен произойти, токены очистит вызывающий код.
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

    private HttpRequestMessage CreateAuthorizedRequest(HttpMethod method, string url) //Загатовка запроса 
    {
    var request = new HttpRequestMessage(method, url);

    if (!string.IsNullOrWhiteSpace(_tokens?.Token)) //проверка токена есть ли он и не пойтой 
    {
        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", _tokens.Token); // Загаловок 
    }

    return request; // возврашает готовый запрос 
    }


    // GET /api/feed — карточки ленты для текущего пользователя.
    public async Task<IReadOnlyList<FeedCardDto>> GetFeedAsync(CancellationToken ct = default)
    {
        using var request = CreateAuthorizedRequest(HttpMethod.Get, "api/feed");  // собираем гет запрос 
        using var response = await _http.SendAsync(request, ct); // отпровляем 

        if (response.StatusCode == HttpStatusCode.Unauthorized) // 401 токен просрочен ли невалиден 
        {
            throw new UnauthorizedAccessException("Сессия истекла, войдите заново");
        }

        response.EnsureSuccessStatusCode();// если статус не 2xx кинет иисключение 

        var cards = await response.Content.ReadFromJsonAsync<List<FeedCardDto>>(ct); // читаем тело ответа как json и превращаем в <List<FeedCardDto>>

        return cards ?? new List<FeedCardDto>(); // если сервер вернул null отдаем пустйо список 
    }


// POST /api/feed/{id}/decision — "like" или "skip".
public async Task SendFeedDecisionAsync(int questionnaireId, string decision, CancellationToken ct = default)
{
    using var request = CreateAuthorizedRequest(
        HttpMethod.Post, $"api/feed/{questionnaireId}/decision");

    request.Content = JsonContent.Create(new FeedDecisionRequest(decision));

    using var response = await _http.SendAsync(request, ct);

    if (response.StatusCode == HttpStatusCode.Unauthorized)
    {
        throw new UnauthorizedAccessException("Сессия истекла, войдите заново");
    }

    if (response.StatusCode == HttpStatusCode.BadRequest)
    {
        var body = await response.Content.ReadAsStringAsync(ct);
        throw new HttpRequestException($"Сервер отклонил действие: {body}");
    }

    response.EnsureSuccessStatusCode();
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