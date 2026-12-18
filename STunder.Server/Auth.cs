using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using STunder.Shared;

namespace STunder.Server;

public sealed class JournalOptions
{
    public string BaseUrl { get; set; } = "";
    public string ApplicationKey { get; set; } = "";
    public string Origin { get; set; } = "https://journal.top-academy.ru"; 
}
public sealed class JwtOptions
{
    public string Key { get; set; } = "";
    public string Issuer { get; set; } = "STunder";
    public string Audience { get; set; } = "STunder.Client";
    public int LifetimeHours { get; set; } = 6;
}

public sealed class JournalCredentialsException : Exception
{
    public JournalCredentialsException() : base("Неверный логин или пароль журнала") { }
}





public sealed record JournalCity(
    [property: JsonPropertyName("prefix")] string? Prefix,
    [property: JsonPropertyName("name")] string? Name);

public sealed record JournalLogin(
    [property: JsonPropertyName("access_token")] string AccessToken,
    [property: JsonPropertyName("refresh_token")] string? RefreshToken,
    [property: JsonPropertyName("city_data")] JournalCity? CityData);

public sealed record JournalUserInfo(
    [property: JsonPropertyName("student_id")] long StudentId,
    [property: JsonPropertyName("full_name")] string FullName,
    [property: JsonPropertyName("group_name")] string? GroupName,
    [property: JsonPropertyName("stream_name")] string? StreamName,
    [property: JsonPropertyName("photo")] string? Photo,
    [property: JsonPropertyName("birthday")] DateOnly? Birthday,
    [property: JsonPropertyName("age")] int? Age,
    [property: JsonPropertyName("gender")] int? Gender);

public static class PersonName
{
    public static (string LastName, string FirstName, string? MiddleName) SplitFullName(string? fullName)
    {
        var parts = (fullName ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return parts.Length switch
        {
            0 => ("", "", null),
            1 => (parts[0], "", null),
            2 => (parts[0], parts[1], null),
            _ => (parts[0], parts[1], string.Join(' ', parts.Skip(2)))
        };
    }
}



public sealed class JournalClient
{
    private readonly HttpClient _http; /// объект, которым программа делает HTTP-запросы.
    private readonly JournalOptions _options; ///  настройки из appsettings.json (адрес журнала, его ключ, Origin).

    public JournalClient(HttpClient http, JournalOptions options)
    {
        _http = http;
        _options = options;
    }

    public async Task<JournalLogin> LoginAsync(string login, string password, CancellationToken ct = default) // Вход в Журнал
    {
        var payload = new
        {
            application_key = _options.ApplicationKey,
            username = login,
            password
        };

        using var response = await _http.PostAsJsonAsync("auth/login", payload, ct);

        if (response.StatusCode == HttpStatusCode.BadRequest || (int)response.StatusCode == 422) /// проверка на неверный логин пароль
            throw new JournalCredentialsException();

        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<JournalLogin>(ct);  // Читаем тело ответа в JournalLogin
        return result ?? throw new InvalidOperationException("Журнал вернул пустой ответ на вход");
    }

    public async Task<JournalUserInfo> GetUserInfoAsync(string journalToken, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "settings/user-info");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", journalToken); // токен 

        using var response = await _http.SendAsync(request, ct); // отправка
        response.EnsureSuccessStatusCode();

        var info = await response.Content.ReadFromJsonAsync<JournalUserInfo>(ct); // тело ответа
        return info ?? throw new InvalidOperationException("Журнал вернул пустой профиль");
    }
}