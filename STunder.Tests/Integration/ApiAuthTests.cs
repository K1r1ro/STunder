using System.Net;
using Microsoft.EntityFrameworkCore;
using STunder.Shared;

namespace STunder.Tests.Integration;

[Collection(IntegrationCollection.Name)]
public class ApiAuthTests
{
    private readonly IntegrationFixture _fixture;

    public ApiAuthTests(IntegrationFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Health_ShouldReturnOk()
    {
        using var response = await _fixture.GetAsync("health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("\"ok\"", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Login_EmptyCredentials_ShouldReturn400()
    {
        using var emptyLogin = await _fixture.PostAsync("api/auth/login", new LoginRequest("", "pass"));
        Assert.Equal(HttpStatusCode.BadRequest, emptyLogin.StatusCode);
        Assert.Contains("Введите логин и пароль", await emptyLogin.Content.ReadAsStringAsync());

        using var emptyPassword = await _fixture.PostAsync("api/auth/login", new LoginRequest("vetrov", "   "));
        Assert.Equal(HttpStatusCode.BadRequest, emptyPassword.StatusCode);
    }

    [Fact]
    public async Task Login_WrongCredentials_ShouldReturn401()
    {
        using var wrongPassword = await _fixture.PostAsync("api/auth/login", new LoginRequest("vetrov", "wrong"));
        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Contains("Неверный логин или пароль журнала", await wrongPassword.Content.ReadAsStringAsync());

        using var unknownLogin = await _fixture.PostAsync("api/auth/login", new LoginRequest("nobody", "pass"));
        Assert.Equal(HttpStatusCode.Unauthorized, unknownLogin.StatusCode);
    }

    [Fact]
    public async Task Login_Valid_ShouldReturnTokenAndProfile_UpdateUserAndWorkWithMe()
    {
        await _fixture.ResetApiDatabaseAsync();

        var login = await _fixture.LoginAsync("lebedeva");

        Assert.False(string.IsNullOrWhiteSpace(login.AccessToken));
        var profile = login.User;
        Assert.Equal(1004, profile.JournalId);
        Assert.Equal("Лебедева", profile.LastName);
        Assert.Equal("Анна", profile.FirstName);
        Assert.Equal("Викторовна", profile.MiddleName);
        Assert.Equal(0, profile.Gender);
        Assert.Equal(21, profile.Age);
        Assert.Equal(new DateOnly(2004, 2, 17), profile.BirthDate);
        Assert.Equal("9/3-КГиД-24/1", profile.Group);
        Assert.Equal("2024", profile.Cohort);
        Assert.Equal("chit_coll", profile.Branch);
        Assert.Null(profile.AvatarUrl);
        Assert.Equal("Дизайнер", profile.Description);
        Assert.Equal(
            new[] { "MySQL", "SQL", "Аналитик", "Тестировщик" },
            profile.Tags.OrderBy(x => x, StringComparer.Ordinal));

        await using (var db = _fixture.CreateApiContext())
        {
            var user = await db.Users.AsNoTracking().SingleAsync(u => u.UserJournalId == 1004);
            Assert.True(user.IsOnline);
            Assert.Equal(new DateTime(2004, 2, 17), user.BirthDate);
            Assert.Equal("Дизайнер", user.Description);
        }

        using var meResponse = await _fixture.GetAsync("api/me", login.AccessToken);
        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);
        var me = await IntegrationFixture.ReadJsonAsync<UserProfileDto>(meResponse);

        Assert.Equal(profile.JournalId, me.JournalId);
        Assert.Equal(profile.LastName, me.LastName);
        Assert.Equal(profile.FirstName, me.FirstName);
        Assert.Equal(profile.MiddleName, me.MiddleName);
        Assert.Equal(profile.Gender, me.Gender);
        Assert.Equal(profile.Age, me.Age);
        Assert.Equal(profile.BirthDate, me.BirthDate);
        Assert.Equal(profile.Group, me.Group);
        Assert.Equal(profile.Cohort, me.Cohort);
        Assert.Equal(profile.Branch, me.Branch);
        Assert.Equal(profile.AvatarUrl, me.AvatarUrl);
        Assert.Equal(profile.Description, me.Description);
        Assert.Equal(
            profile.Tags.OrderBy(x => x, StringComparer.Ordinal),
            me.Tags.OrderBy(x => x, StringComparer.Ordinal));
    }

    [Fact]
    public async Task Login_NewJournalUser_ShouldCreateUserInDb()
    {
        await _fixture.ResetApiDatabaseAsync();

        var login = await _fixture.LoginAsync("testov");
        var profile = login.User;

        Assert.Equal(2001, profile.JournalId);
        Assert.Equal("Тестов", profile.LastName);
        Assert.Equal("Тест", profile.FirstName);
        Assert.Equal("Тестович", profile.MiddleName);
        Assert.Equal("9/3-ТЕСТ-26/1", profile.Group);
        Assert.Equal("2026", profile.Cohort);
        Assert.Equal("other_branch", profile.Branch);
        Assert.Equal("https://example.test/avatars/testov.png", profile.AvatarUrl);
        Assert.Equal(new DateOnly(2006, 1, 15), profile.BirthDate);
        Assert.Equal(20, profile.Age);
        Assert.Equal(1, profile.Gender);
        Assert.Null(profile.Description);
        Assert.Empty(profile.Tags);

        await using (var db = _fixture.CreateApiContext())
        {
            var user = await db.Users.AsNoTracking().SingleAsync(u => u.UserJournalId == 2001);
            Assert.True(user.IsOnline);
            Assert.Equal("Тестов", user.LastName);
            Assert.Equal("other_branch", user.Branch);
            Assert.Equal("https://example.test/avatars/testov.png", user.AvatarUrl);
        }

        using var meResponse = await _fixture.GetAsync("api/me", login.AccessToken);
        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);
        var me = await IntegrationFixture.ReadJsonAsync<UserProfileDto>(meResponse);
        Assert.Equal(2001, me.JournalId);
        Assert.Equal("other_branch", me.Branch);
    }

    [Fact]
    public async Task Me_WithoutToken_ShouldReturn401()
    {
        using var response = await _fixture.GetAsync("api/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Logout_ShouldSetUserOffline()
    {
        await _fixture.ResetApiDatabaseAsync();
        var login = await _fixture.LoginAsync("lebedeva");

        await using (var db = _fixture.CreateApiContext())
        {
            Assert.True((await db.Users.AsNoTracking().SingleAsync(u => u.UserJournalId == 1004)).IsOnline);
        }

        using var logout = await _fixture.PostAsync("api/auth/logout", token: login.AccessToken);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        await using (var db = _fixture.CreateApiContext())
        {
            Assert.False((await db.Users.AsNoTracking().SingleAsync(u => u.UserJournalId == 1004)).IsOnline);
        }

        using var secondLogout = await _fixture.PostAsync("api/auth/logout", token: login.AccessToken);
        Assert.Equal(HttpStatusCode.NoContent, secondLogout.StatusCode);

        using var unauthorized = await _fixture.PostAsync("api/auth/logout");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
    }
}