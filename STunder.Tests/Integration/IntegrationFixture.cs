using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using STunder.Data.Data;
using STunder.Shared;

namespace STunder.Tests.Integration;

[CollectionDefinition(Name)]
public sealed class IntegrationCollection : ICollectionFixture<IntegrationFixture>
{
    public const string Name = "Integration";
}

/// <summary>
/// Общая обвязка интеграционных тестов: две временные БД в MySQL (stunder_test_core и stunder_test_api),
/// фейковый журнал и реальный процесс STunder.Server, который смотрит только в stunder_test_api.
/// Основная БД stunder не используется.
/// </summary>
public sealed class IntegrationFixture : IAsyncLifetime
{
    public const string CoreDatabase = "stunder_test_core";
    public const string ApiDatabase = "stunder_test_api";
    public const string FakeUserPassword = "pass";

    private static readonly string[] AllTables =
    {
        "Notifications", "Messages", "Group_members", "Groups", "Responses",
        "Questionnaire_tags", "Questionnaires", "User_tags", "Tags", "Users"
    };

    private static readonly Regex TestDbNamePattern = new(@"^stunder_test_[a-z0-9_]+$", RegexOptions.Compiled);

    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly StringBuilder _serverLog = new();
    private FakeJournalServer? _fakeJournal;
    private Process? _serverProcess;
    private HttpClient? _client;

    public Uri ServerBaseUrl { get; private set; } = null!;

    private static string DbHost => Env("STUNDER_TEST_DB_HOST", "127.0.0.1");
    private static string DbPort => Env("STUNDER_TEST_DB_PORT", "3308");
    private static string RootUser => Env("STUNDER_TEST_DB_ROOT_USER", "root");
    private static string RootPassword => Env("STUNDER_TEST_DB_ROOT_PASSWORD", "root");

    public async Task InitializeAsync()
    {
        try
        {
            await RecreateDatabaseAsync(CoreDatabase);
            await RecreateDatabaseAsync(ApiDatabase);

            await using (var core = CreateCoreContext())
            {
                await core.Database.MigrateAsync();
                DbSeeder.Seed(core);
            }

            await using (var api = CreateApiContext())
            {
                await api.Database.MigrateAsync();
            }
            await ResetApiDatabaseAsync();

            _fakeJournal = new FakeJournalServer();
            await _fakeJournal.StartAsync();

            await StartServerAsync(_fakeJournal.BaseUrl);
        }
        catch
        {
            await DisposeAsync();
            throw;
        }
    }

    public async Task DisposeAsync()
    {
        _client?.Dispose();
        _client = null;

        if (_serverProcess is not null)
        {
            try
            {
                if (!_serverProcess.HasExited)
                {
                    _serverProcess.Kill(entireProcessTree: true);
                    await _serverProcess.WaitForExitAsync();
                }
            }
            catch
            {
                // процесс уже завершился
            }
            finally
            {
                _serverProcess.Dispose();
                _serverProcess = null;
            }
        }

        if (_fakeJournal is not null)
        {
            await _fakeJournal.DisposeAsync();
            _fakeJournal = null;
        }

        try
        {
            await DropDatabaseAsync(CoreDatabase);
            await DropDatabaseAsync(ApiDatabase);
        }
        catch
        {
            // если MySQL недоступен при завершении — не маскируем результат тестов
        }
    }

    /// <summary>Контекст для тестов схемы/данных/сценариев (отдельная БД, изменения откатываются транзакцией).</summary>
    public AppDbContext CreateCoreContext()
        => new(BuildOptions(CoreDatabase));

    /// <summary>Контекст для проверки того, что реально записал API в stunder_test_api.</summary>
    public AppDbContext CreateApiContext()
        => new(BuildOptions(ApiDatabase));

    /// <summary>Очищает только stunder_test_api и заново засевает демо-данные (перед каждым API-тестом).</summary>
    public async Task ResetApiDatabaseAsync()
    {
        await using var db = CreateApiContext();
        await db.Database.OpenConnectionAsync();
        try
        {
            var connection = db.Database.GetDbConnection();
            await ExecuteNonQueryAsync(connection, "SET FOREIGN_KEY_CHECKS=0");
            try
            {
                foreach (var table in AllTables)
                    await ExecuteNonQueryAsync(connection, $"TRUNCATE TABLE `{table}`");
            }
            finally
            {
                await ExecuteNonQueryAsync(connection, "SET FOREIGN_KEY_CHECKS=1");
            }
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }

        DbSeeder.Seed(db);
    }

    public async Task<HttpResponseMessage> GetAsync(string path, string? token = null)
        => await SendAsync(HttpMethod.Get, path, body: null, token);

    public async Task<HttpResponseMessage> PostAsync(string path, object? body = null, string? token = null)
        => await SendAsync(HttpMethod.Post, path, body, token);

    public async Task<HttpResponseMessage> PutAsync(string path, object body, string? token = null)
        => await SendAsync(HttpMethod.Put, path, body, token);

    public async Task<LoginResponse> LoginAsync(string login, string password = FakeUserPassword)
    {
        using var response = await PostAsync("api/auth/login", new LoginRequest(login, password));
        var text = await response.Content.ReadAsStringAsync();

        if (response.StatusCode != HttpStatusCode.OK)
            throw new InvalidOperationException($"Логин '{login}' не удался: {(int)response.StatusCode} {text}");

        return JsonSerializer.Deserialize<LoginResponse>(text, JsonOptions)
            ?? throw new InvalidOperationException("Пустой ответ /api/auth/login");
    }

    public static async Task<T> ReadJsonAsync<T>(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        var value = JsonSerializer.Deserialize<T>(text, JsonOptions);
        return value is null
            ? throw new InvalidOperationException($"Пустой или некорректный JSON: {text}")
            : value;
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body, string? token)
    {
        using var request = new HttpRequestMessage(method, path);
        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        if (body is not null)
        {
            var json = JsonSerializer.Serialize(body, body.GetType(), JsonOptions);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        return await _client!.SendAsync(request);
    }

    private static DbContextOptions<AppDbContext> BuildOptions(string database)
        => new DbContextOptionsBuilder<AppDbContext>()
            .UseMySQL(ConnectionString(database))
            .Options;

    private static string ConnectionString(string database)
        => $"Server={DbHost};Port={DbPort};Database={database};User={RootUser};Password={RootPassword};";

    private static string Env(string name, string fallback)
        => Environment.GetEnvironmentVariable(name) is { Length: > 0 } value ? value : fallback;

    private static void EnsureTestDatabaseName(string database)
    {
        if (!TestDbNamePattern.IsMatch(database))
            throw new InvalidOperationException($"Запрещено изменять БД с именем '{database}': разрешены только stunder_test_*");
    }

    private static async Task RecreateDatabaseAsync(string database)
    {
        EnsureTestDatabaseName(database);
        await using var admin = new AppDbContext(BuildOptions("mysql"));
        await admin.Database.OpenConnectionAsync();
        try
        {
            var connection = admin.Database.GetDbConnection();
            await ExecuteNonQueryAsync(connection, $"DROP DATABASE IF EXISTS `{database}`");
            await ExecuteNonQueryAsync(connection, $"CREATE DATABASE `{database}` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci");
        }
        finally
        {
            await admin.Database.CloseConnectionAsync();
        }
    }

    private static async Task DropDatabaseAsync(string database)
    {
        EnsureTestDatabaseName(database);
        await using var admin = new AppDbContext(BuildOptions("mysql"));
        await admin.Database.OpenConnectionAsync();
        try
        {
            await ExecuteNonQueryAsync(admin.Database.GetDbConnection(), $"DROP DATABASE IF EXISTS `{database}`");
        }
        finally
        {
            await admin.Database.CloseConnectionAsync();
        }
    }

    private static async Task ExecuteNonQueryAsync(System.Data.Common.DbConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private async Task StartServerAsync(string fakeJournalBaseUrl)
    {
        var repoRoot = FindRepoRoot();
        var tfmDir = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        var configuration = tfmDir.Parent?.Name ?? "Debug";
        var targetFramework = tfmDir.Name;

        var serverDir = Path.Combine(repoRoot, "STunder.Server", "bin", configuration, targetFramework);
        var serverDll = Path.Combine(serverDir, "STunder.Server.dll");
        if (!File.Exists(serverDll))
            throw new FileNotFoundException($"Не найден собранный STunder.Server.dll: {serverDll}");

        var port = GetFreeTcpPort();
        ServerBaseUrl = new Uri($"http://127.0.0.1:{port}/");

        var psi = new ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = $"\"{serverDll}\" --urls \"{ServerBaseUrl}\"",
            WorkingDirectory = serverDir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        psi.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        psi.Environment["ConnectionStrings__Default"] = ConnectionString(ApiDatabase);
        psi.Environment["Journal__BaseUrl"] = fakeJournalBaseUrl;
        psi.Environment["Logging__LogLevel__Default"] = "Warning";

        var process = new Process { StartInfo = psi, EnableRaisingEvents = true };
        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data is not null)
                lock (_serverLog) _serverLog.AppendLine("[out] " + e.Data);
        };
        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is not null)
                lock (_serverLog) _serverLog.AppendLine("[err] " + e.Data);
        };

        if (!process.Start())
            throw new InvalidOperationException("Не удалось запустить процесс STunder.Server");

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        _serverProcess = process;

        _client = new HttpClient(new SocketsHttpHandler
        {
            UseProxy = false,
            AllowAutoRedirect = false
        })
        {
            BaseAddress = ServerBaseUrl,
            Timeout = TimeSpan.FromSeconds(15)
        };

        await WaitForHealthAsync(process);
    }

    private async Task WaitForHealthAsync(Process process)
    {
        var deadline = DateTime.UtcNow.AddSeconds(45);
        while (DateTime.UtcNow < deadline)
        {
            if (process.HasExited)
                throw new InvalidOperationException($"STunder.Server завершился с кодом {process.ExitCode} до готовности.\n{GetServerLog()}");

            try
            {
                using var response = await _client!.GetAsync("health");
                if (response.IsSuccessStatusCode)
                    return;
            }
            catch (HttpRequestException)
            {
                // сервер ещё стартует
            }

            await Task.Delay(200);
        }

        throw new TimeoutException($"STunder.Server не ответил на /health за 45 секунд.\n{GetServerLog()}");
    }

    private string GetServerLog()
    {
        lock (_serverLog)
            return _serverLog.Length == 0 ? "(лог сервера пуст)" : _serverLog.ToString();
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "STunder.slnx")))
            dir = dir.Parent;

        return dir?.FullName ?? throw new InvalidOperationException("Не найден корень репозитория (STunder.slnx)");
    }

    private static int GetFreeTcpPort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }
}

public sealed record FakeJournalUser(
    long StudentId,
    string LastName,
    string FirstName,
    string? MiddleName,
    string Group,
    string Cohort,
    string Branch,
    string? Photo,
    DateOnly? Birthday,
    int? Age,
    int? Gender)
{
    public string FullName => string.Join(' ', new[] { LastName, FirstName, MiddleName }
        .Where(part => !string.IsNullOrWhiteSpace(part)));
}

/// <summary>Мини-сервер, изображающий внешний журнал (auth/login и settings/user-info) на Kestrel.</summary>
public sealed class FakeJournalServer : IAsyncDisposable
{
    private readonly Dictionary<string, (string Password, FakeJournalUser User)> _accounts = new()
    {
        ["vetrov"] = (IntegrationFixture.FakeUserPassword, new FakeJournalUser(
            1001, "Ветров", "Алексей", "Иванович", "9/3-РПО-24/1", "2024", "chit_coll",
            null, new DateOnly(2004, 5, 12), 22, 1)),
        ["orlov"] = (IntegrationFixture.FakeUserPassword, new FakeJournalUser(
            1003, "Орлов", "Дмитрий", "Андреевич", "9/3-РПО-24/1", "2024", "chit_coll",
            null, new DateOnly(2003, 11, 2), 23, 1)),
        ["lebedeva"] = (IntegrationFixture.FakeUserPassword, new FakeJournalUser(
            1004, "Лебедева", "Анна", "Викторовна", "9/3-КГиД-24/1", "2024", "chit_coll",
            null, new DateOnly(2004, 2, 17), 21, 0)),
        ["novikov"] = (IntegrationFixture.FakeUserPassword, new FakeJournalUser(
            1008, "Новиков", "Сергей", "Олегович", "9/3-РПО-23/1", "2023", "chit_coll",
            null, new DateOnly(2003, 3, 21), 23, 1)),
        ["testov"] = (IntegrationFixture.FakeUserPassword, new FakeJournalUser(
            2001, "Тестов", "Тест", "Тестович", "9/3-ТЕСТ-26/1", "2026", "other_branch",
            "https://example.test/avatars/testov.png", new DateOnly(2006, 1, 15), 20, 1))
    };

    private WebApplication? _app;

    public string BaseUrl { get; private set; } = "";

    public async Task StartAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            Args = Array.Empty<string>(),
            EnvironmentName = "Production"
        });
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");

        var app = builder.Build();

        app.MapPost("/auth/login", async (HttpContext context) =>
        {
            try
            {
                using var document = await JsonDocument.ParseAsync(context.Request.Body);
                var root = document.RootElement;
                var username = root.TryGetProperty("username", out var u) ? u.GetString() : null;
                var password = root.TryGetProperty("password", out var p) ? p.GetString() : null;

                if (username is null || password is null ||
                    !_accounts.TryGetValue(username, out var account) ||
                    !string.Equals(account.Password, password, StringComparison.Ordinal))
                {
                    return Results.Json(new { error = "bad credentials" }, statusCode: StatusCodes.Status400BadRequest);
                }

                var user = account.User;
                return Results.Json(new
                {
                    access_token = $"fake-token-{user.StudentId}",
                    refresh_token = "fake-refresh-token",
                    city_data = new { prefix = user.Branch, name = "Тестовый город" }
                });
            }
            catch (JsonException)
            {
                return Results.Json(new { error = "bad request" }, statusCode: StatusCodes.Status400BadRequest);
            }
        });

        app.MapGet("/settings/user-info", (HttpContext context) =>
        {
            var header = context.Request.Headers.Authorization.ToString();
            const string prefix = "Bearer fake-token-";
            if (!header.StartsWith(prefix, StringComparison.Ordinal) ||
                !long.TryParse(header[prefix.Length..], out var studentId))
            {
                return Results.Unauthorized();
            }

            var user = _accounts.Values.Select(a => a.User).FirstOrDefault(u => u.StudentId == studentId);
            if (user is null)
                return Results.Unauthorized();

            return Results.Json(new
            {
                student_id = user.StudentId,
                full_name = user.FullName,
                group_name = user.Group,
                stream_name = user.Cohort,
                photo = user.Photo,
                birthday = user.Birthday?.ToString("yyyy-MM-dd"),
                age = user.Age,
                gender = user.Gender
            });
        });

        await app.StartAsync();
        var address = app.Services.GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!.Addresses.First();

        BaseUrl = address.TrimEnd('/') + "/";
        _app = app;
    }

    public async ValueTask DisposeAsync()
    {
        if (_app is not null)
        {
            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                await _app.StopAsync(cts.Token);
            }
            finally
            {
                await _app.DisposeAsync();
                _app = null;
            }
        }
    }
}