using System.Net;
using Microsoft.EntityFrameworkCore;
using STunder.Shared;

namespace STunder.Tests.Integration;

[Collection(IntegrationCollection.Name)]
public class ApiFeedTests
{
    private readonly IntegrationFixture _fixture;

    public ApiFeedTests(IntegrationFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Feed_ShouldReturnOnlyMatchingOpenQuestionnaires()
    {
        await _fixture.ResetApiDatabaseAsync();

        var vetrov = await _fixture.LoginAsync("vetrov");
        using (var response = await _fixture.GetAsync("api/feed", vetrov.AccessToken))
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var cards = await IntegrationFixture.ReadJsonAsync<List<FeedCardDto>>(response);
            var card = Assert.Single(cards);

            Assert.Equal(3, card.QuestionnaireId);
            Assert.Equal("Лебедева Анна", card.AuthorName);
            Assert.Equal("9/3-КГиД-24/1", card.AuthorGroup);
            Assert.Equal("Аналитика учебных данных", card.Title);
            Assert.Equal("Дашборд по успеваемости и посещаемости.", card.Description);
            Assert.Equal(new DateOnly(2027, 5, 20), card.Deadline);
            Assert.Null(card.EventName);
            Assert.Null(card.AuthorAvatarUrl);
            Assert.Equal(
                new[] { "MySQL", "Python", "SQL", "Аналитик" },
                card.Tags.OrderBy(x => x, StringComparer.Ordinal));
        }

        var lebedeva = await _fixture.LoginAsync("lebedeva");
        using (var response = await _fixture.GetAsync("api/feed", lebedeva.AccessToken))
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var cards = await IntegrationFixture.ReadJsonAsync<List<FeedCardDto>>(response);
            var card = Assert.Single(cards);

            Assert.Equal(1, card.QuestionnaireId);
            Assert.Equal("Ветров Алексей", card.AuthorName);
            Assert.Equal("9/3-РПО-24/1", card.AuthorGroup);
            Assert.Equal("Платформа для студенческих проектов", card.Title);
            Assert.Equal("Сервис, где студенты находят команду и проекты.", card.Description);
            Assert.Equal(new DateOnly(2027, 3, 1), card.Deadline);
            Assert.Equal(
                new[] { "ASP.NET Core", "C#", "MySQL", "Программист" },
                card.Tags.OrderBy(x => x, StringComparer.Ordinal));
        }
    }

    [Fact]
    public async Task Feed_ShouldRespectBranchFilter()
    {
        await _fixture.ResetApiDatabaseAsync();
        var testov = await _fixture.LoginAsync("testov");

        using var response = await _fixture.GetAsync("api/feed", testov.AccessToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cards = await IntegrationFixture.ReadJsonAsync<List<FeedCardDto>>(response);
        Assert.Empty(cards);

        using var decision = await _fixture.PostAsync(
            "api/feed/1/decision", new FeedDecisionRequest("like"), testov.AccessToken);
        Assert.Equal(HttpStatusCode.NotFound, decision.StatusCode);

        await using var db = _fixture.CreateApiContext();
        var user = await db.Users.AsNoTracking().SingleAsync(u => u.UserJournalId == 2001);
        Assert.Equal(0, await db.Responses.CountAsync(r => r.CandidateId == user.Id));
    }

    [Fact]
    public async Task Feed_LikeDecision_ShouldCreatePendingResponseAndHideCard()
    {
        await _fixture.ResetApiDatabaseAsync();
        var vetrov = await _fixture.LoginAsync("vetrov");

        using var like = await _fixture.PostAsync(
            "api/feed/3/decision", new FeedDecisionRequest("like"), vetrov.AccessToken);
        Assert.Equal(HttpStatusCode.NoContent, like.StatusCode);

        await using (var db = _fixture.CreateApiContext())
        {
            var user = await db.Users.AsNoTracking().SingleAsync(u => u.UserJournalId == 1001);
            var response = await db.Responses.AsNoTracking()
                .SingleAsync(r => r.QuestionnaireId == 3 && r.CandidateId == user.Id);
            Assert.Equal("pending", response.Status);
            Assert.Null(response.DecidedAt);
            Assert.Null(response.GroupId);
        }

        using (var feed = await _fixture.GetAsync("api/feed", vetrov.AccessToken))
        {
            Assert.Equal(HttpStatusCode.OK, feed.StatusCode);
            Assert.Empty(await IntegrationFixture.ReadJsonAsync<List<FeedCardDto>>(feed));
        }

        using var duplicate = await _fixture.PostAsync(
            "api/feed/3/decision", new FeedDecisionRequest("like"), vetrov.AccessToken);
        Assert.Equal(HttpStatusCode.NoContent, duplicate.StatusCode);

        await using (var db = _fixture.CreateApiContext())
        {
            var user = await db.Users.AsNoTracking().SingleAsync(u => u.UserJournalId == 1001);
            Assert.Equal(1, await db.Responses.CountAsync(r => r.QuestionnaireId == 3 && r.CandidateId == user.Id));
        }
    }

    [Fact]
    public async Task Feed_SkipDecision_ShouldStoreSkippedStatus()
    {
        await _fixture.ResetApiDatabaseAsync();
        var lebedeva = await _fixture.LoginAsync("lebedeva");

        using var skip = await _fixture.PostAsync(
            "api/feed/1/decision", new FeedDecisionRequest("skip"), lebedeva.AccessToken);
        Assert.Equal(HttpStatusCode.NoContent, skip.StatusCode);

        await using (var db = _fixture.CreateApiContext())
        {
            var user = await db.Users.AsNoTracking().SingleAsync(u => u.UserJournalId == 1004);
            var response = await db.Responses.AsNoTracking()
                .SingleAsync(r => r.QuestionnaireId == 1 && r.CandidateId == user.Id);
            Assert.Equal("skipped", response.Status);
        }

        using var feed = await _fixture.GetAsync("api/feed", lebedeva.AccessToken);
        Assert.Empty(await IntegrationFixture.ReadJsonAsync<List<FeedCardDto>>(feed));
    }

    [Fact]
    public async Task Feed_Decision_ShouldValidateRequestAndAccess()
    {
        await _fixture.ResetApiDatabaseAsync();
        var vetrov = await _fixture.LoginAsync("vetrov");

        using (var invalid = await _fixture.PostAsync(
            "api/feed/3/decision", new FeedDecisionRequest("maybe"), vetrov.AccessToken))
        {
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
            Assert.Contains("like", await invalid.Content.ReadAsStringAsync());
            Assert.Contains("skip", await invalid.Content.ReadAsStringAsync());
        }

        using (var own = await _fixture.PostAsync(
            "api/feed/1/decision", new FeedDecisionRequest("like"), vetrov.AccessToken))
        {
            Assert.Equal(HttpStatusCode.BadRequest, own.StatusCode);
            Assert.Contains("своей анкете", await own.Content.ReadAsStringAsync());
        }

        using (var missing = await _fixture.PostAsync(
            "api/feed/99999/decision", new FeedDecisionRequest("like"), vetrov.AccessToken))
        {
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        }

        using (var unauthorized = await _fixture.PostAsync(
            "api/feed/3/decision", new FeedDecisionRequest("like")))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
        }
    }
}