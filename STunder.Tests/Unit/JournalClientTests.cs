using System.Net;
using System.Text;
using System.Text.Json;
using STunder.Server;

namespace STunder.Tests.Unit;

public class JournalClientTests
{
    private static readonly JournalOptions Options = new()
    {
        BaseUrl = "https://journal.test/api/v2/",
        ApplicationKey = "test-application-key",
        Origin = "https://journal.top-academy.ru"
    };

    [Fact]
    public async Task LoginAsync_SendsCredentialsAndParsesSession()
    {
        var handler = new StubHandler(async (request, ct) =>
        {
            var body = await request.Content!.ReadAsStringAsync(ct);
            using var json = JsonDocument.Parse(body);
            Assert.Equal("test-application-key", json.RootElement.GetProperty("application_key").GetString());
            Assert.Equal("vetrov", json.RootElement.GetProperty("username").GetString());
            Assert.Equal("secret", json.RootElement.GetProperty("password").GetString());

            return JsonResponse(HttpStatusCode.OK, """
            {
              "access_token": "journal-access-token",
              "refresh_token": "journal-refresh-token",
              "city_data": { "prefix": "chit_coll", "name": "Чита" }
            }
            """);
        });
        using var http = new HttpClient(handler) { BaseAddress = new Uri(Options.BaseUrl) };
        var client = new JournalClient(http, Options);

        var session = await client.LoginAsync("vetrov", "secret");

        Assert.Equal("journal-access-token", session.AccessToken);
        Assert.Equal("journal-refresh-token", session.RefreshToken);
        Assert.Equal("chit_coll", session.CityData?.Prefix);
        Assert.Equal("Чита", session.CityData?.Name);
        Assert.Equal(HttpMethod.Post, handler.LastRequest?.Method);
        Assert.Equal("https://journal.test/api/v2/auth/login", handler.LastRequest?.RequestUri?.ToString());
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData((HttpStatusCode)422)]
    public async Task LoginAsync_InvalidCredentials_ThrowsJournalCredentialsException(HttpStatusCode statusCode)
    {
        var handler = new StubHandler((_, _) => Task.FromResult(JsonResponse(statusCode, """{"error":"bad credentials"}""")));
        using var http = new HttpClient(handler) { BaseAddress = new Uri(Options.BaseUrl) };
        var client = new JournalClient(http, Options);

        await Assert.ThrowsAsync<JournalCredentialsException>(() => client.LoginAsync("vetrov", "wrong"));
    }

    [Fact]
    public async Task LoginAsync_ServerError_ThrowsHttpRequestException()
    {
        var handler = new StubHandler((_, _) => Task.FromResult(JsonResponse(HttpStatusCode.InternalServerError, "error")));
        using var http = new HttpClient(handler) { BaseAddress = new Uri(Options.BaseUrl) };
        var client = new JournalClient(http, Options);

        await Assert.ThrowsAsync<HttpRequestException>(() => client.LoginAsync("vetrov", "secret"));
    }

    [Fact]
    public async Task GetUserInfoAsync_SendsBearerTokenAndParsesProfile()
    {
        var handler = new StubHandler((request, _) =>
        {
            Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            Assert.Equal("journal-access-token", request.Headers.Authorization?.Parameter);
            Assert.Equal("https://journal.test/api/v2/settings/user-info", request.RequestUri?.ToString());

            return Task.FromResult(JsonResponse(HttpStatusCode.OK, """
            {
              "student_id": 1001,
              "full_name": "Ветров Алексей Иванович",
              "group_name": "9/3-РПО-24/1",
              "stream_name": "2024",
              "photo": "https://example.test/photo.png",
              "birthday": "2004-05-12",
              "age": 22,
              "gender": 1
            }
            """));
        });
        using var http = new HttpClient(handler) { BaseAddress = new Uri(Options.BaseUrl) };
        var client = new JournalClient(http, Options);

        var info = await client.GetUserInfoAsync("journal-access-token");

        Assert.Equal(1001, info.StudentId);
        Assert.Equal("Ветров Алексей Иванович", info.FullName);
        Assert.Equal("9/3-РПО-24/1", info.GroupName);
        Assert.Equal("2024", info.StreamName);
        Assert.Equal("https://example.test/photo.png", info.Photo);
        Assert.Equal(new DateOnly(2004, 5, 12), info.Birthday);
        Assert.Equal(22, info.Age);
        Assert.Equal(1, info.Gender);
    }

    private static HttpResponseMessage JsonResponse(HttpStatusCode statusCode, string json)
        => new(statusCode) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _responder;

        public StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
            => _responder = responder;

        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            return _responder(request, cancellationToken);
        }
    }
}