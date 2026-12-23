using System.Net;
using Microsoft.EntityFrameworkCore;
using STunder.Shared;

namespace STunder.Tests.Integration;

[Collection(IntegrationCollection.Name)]
public class ApiChatsTests
{
    private readonly IntegrationFixture _fixture;

    public ApiChatsTests(IntegrationFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Chats_List_ShouldReturnAccessibleChatsOrderedByLastActivity()
    {
        await _fixture.ResetApiDatabaseAsync();
        var vetrov = await _fixture.LoginAsync("vetrov");

        using (var response = await _fixture.GetAsync("api/chats", vetrov.AccessToken))
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var chats = await IntegrationFixture.ReadJsonAsync<List<ChatDto>>(response);
            Assert.Equal(2, chats.Count);

            var personal = chats[0];
            Assert.Equal(4, personal.Id);
            Assert.Equal("personal", personal.Type);
            Assert.Equal("Орлов Дмитрий", personal.Title);
            Assert.Equal(1, personal.QuestionnaireId);
            Assert.Equal("Да, интересно, расскажи подробнее.", personal.LastMessageText);
            Assert.NotNull(personal.LastMessageAt);
            Assert.Equal(DateTimeKind.Utc, personal.LastMessageAt!.Value.Kind);
            Assert.InRange(personal.LastMessageAt.Value, DateTime.UtcNow.AddDays(-9), DateTime.UtcNow.AddDays(-7));
            Assert.Equal("Дмитрий Орлов", personal.LastMessageSenderName);
            Assert.True(personal.IsOnline);
            Assert.Null(personal.AvatarUrl);

            var group = chats[1];
            Assert.Equal(1, group.Id);
            Assert.Equal("group", group.Type);
            Assert.Equal("Платформа для студенческих проектов", group.Title);
            Assert.Equal(1, group.QuestionnaireId);
            Assert.Equal("Посмотрю дизайн и предложу макет.", group.LastMessageText);
            Assert.NotNull(group.LastMessageAt);
            Assert.InRange(group.LastMessageAt!.Value, DateTime.UtcNow.AddDays(-21), DateTime.UtcNow.AddDays(-19));
            Assert.Equal("Мария Соколова", group.LastMessageSenderName);
            Assert.False(group.IsOnline);
            Assert.Null(group.AvatarUrl);
        }

        var novikov = await _fixture.LoginAsync("novikov");
        using (var response = await _fixture.GetAsync("api/chats", novikov.AccessToken))
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var chats = await IntegrationFixture.ReadJsonAsync<List<ChatDto>>(response);
            Assert.Equal(new[] { 6, 3 }, chats.Select(c => c.Id).ToArray());
            Assert.Equal(new[] { "personal", "group" }, chats.Select(c => c.Type).ToArray());
            Assert.Equal("Новиков Сергей", chats[0].Title);
            Assert.False(chats[0].IsOnline);
            Assert.Equal("Аналитика учебных данных", chats[1].Title);
        }

        var testov = await _fixture.LoginAsync("testov");
        using (var response = await _fixture.GetAsync("api/chats", testov.AccessToken))
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Empty(await IntegrationFixture.ReadJsonAsync<List<ChatDto>>(response));
        }

        using (var unauthorized = await _fixture.GetAsync("api/chats"))
            Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
    }

    [Fact]
    public async Task Messages_History_ShouldBeChronologicalAndSupportPagination()
    {
        await _fixture.ResetApiDatabaseAsync();
        var vetrov = await _fixture.LoginAsync("vetrov");

        using (var response = await _fixture.GetAsync("api/chats/1/messages", vetrov.AccessToken))
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var messages = await IntegrationFixture.ReadJsonAsync<List<MessageDto>>(response);

            Assert.Equal(new[] { 1, 2, 3 }, messages.Select(m => m.Id).ToArray());
            Assert.All(messages, m =>
            {
                Assert.Equal(1, m.ChatId);
                Assert.Null(m.AvatarUrl);
                Assert.Equal(DateTimeKind.Utc, m.SentAt.Kind);
            });
            Assert.Equal(new long[] { 1001, 1003, 1002 }, messages.Select(m => m.SenderJournalId).ToArray());
            Assert.Equal(
                new[] { "Алексей Ветров", "Дмитрий Орлов", "Мария Соколова" },
                messages.Select(m => m.SenderName).ToArray());
            Assert.Equal(
                new[]
                {
                    "Привет! Ищем в команду разработчика и дизайнера.",
                    "Я могу взяться за backend.",
                    "Посмотрю дизайн и предложу макет."
                },
                messages.Select(m => m.Text).ToArray());
        }

        using (var response = await _fixture.GetAsync("api/chats/1/messages?limit=2", vetrov.AccessToken))
        {
            var messages = await IntegrationFixture.ReadJsonAsync<List<MessageDto>>(response);
            Assert.Equal(new[] { 2, 3 }, messages.Select(m => m.Id).ToArray());
        }

        using (var response = await _fixture.GetAsync("api/chats/1/messages?before=2&limit=10", vetrov.AccessToken))
        {
            var messages = await IntegrationFixture.ReadJsonAsync<List<MessageDto>>(response);
            var message = Assert.Single(messages);
            Assert.Equal(1, message.Id);
        }

        using (var response = await _fixture.GetAsync("api/chats/1/messages?limit=0", vetrov.AccessToken))
        {
            var messages = await IntegrationFixture.ReadJsonAsync<List<MessageDto>>(response);
            var message = Assert.Single(messages);
            Assert.Equal(3, message.Id);
        }

        using (var response = await _fixture.GetAsync("api/chats/4/messages", vetrov.AccessToken))
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var messages = await IntegrationFixture.ReadJsonAsync<List<MessageDto>>(response);
            Assert.Equal(2, messages.Count);
            Assert.Equal(new long[] { 1001, 1003 }, messages.Select(m => m.SenderJournalId).ToArray());
            Assert.Equal(
                new[] { "Привет, ты ещё ищешь проект?", "Да, интересно, расскажи подробнее." },
                messages.Select(m => m.Text).ToArray());
        }

        var novikov = await _fixture.LoginAsync("novikov");
        using (var notParticipant = await _fixture.GetAsync("api/chats/4/messages", novikov.AccessToken))
            Assert.Equal(HttpStatusCode.NotFound, notParticipant.StatusCode);
        using (var notMember = await _fixture.GetAsync("api/chats/2/messages", novikov.AccessToken))
            Assert.Equal(HttpStatusCode.NotFound, notMember.StatusCode);
        using (var missing = await _fixture.GetAsync("api/chats/999999/messages", novikov.AccessToken))
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        using (var unauthorized = await _fixture.GetAsync("api/chats/1/messages"))
            Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
    }

    [Fact]
    public async Task SendMessage_Valid_ShouldPersistAndUpdateLastMessage()
    {
        await _fixture.ResetApiDatabaseAsync();
        var vetrov = await _fixture.LoginAsync("vetrov");

        MessageDto sent;
        using (var response = await _fixture.PostAsync(
            "api/chats/1/messages", new SendMessageRequest("  Привет из теста!  "), vetrov.AccessToken))
        {
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            sent = await IntegrationFixture.ReadJsonAsync<MessageDto>(response);
            Assert.EndsWith($"/api/chats/1/messages/{sent.Id}", response.Headers.Location!.ToString());
        }

        Assert.True(sent.Id > 15);
        Assert.Equal(1, sent.ChatId);
        Assert.Equal(1001, sent.SenderJournalId);
        Assert.Equal("Алексей Ветров", sent.SenderName);
        Assert.Equal("Привет из теста!", sent.Text);
        Assert.Null(sent.AvatarUrl);
        Assert.Equal(DateTimeKind.Utc, sent.SentAt.Kind);
        Assert.InRange(sent.SentAt, DateTime.UtcNow.AddMinutes(-5), DateTime.UtcNow.AddMinutes(5));

        await using (var db = _fixture.CreateApiContext())
        {
            var owner = await db.Users.AsNoTracking().SingleAsync(u => u.UserJournalId == 1001);
            var message = await db.Messages.AsNoTracking().SingleAsync(m => m.Id == sent.Id);
            Assert.Equal(1, message.GroupId);
            Assert.Equal(owner.Id, message.SenderId);
            Assert.Equal("Привет из теста!", message.Text);

            var group = await db.Groups.AsNoTracking().SingleAsync(g => g.Id == 1);
            Assert.Equal(sent.Id, group.LastMessageId);
            Assert.Equal(16, await db.Messages.CountAsync());
        }

        using (var response = await _fixture.GetAsync("api/chats/1/messages", vetrov.AccessToken))
        {
            var messages = await IntegrationFixture.ReadJsonAsync<List<MessageDto>>(response);
            Assert.Equal(4, messages.Count);
            Assert.Equal(sent.Id, messages[^1].Id);
            Assert.Equal("Привет из теста!", messages[^1].Text);
        }

        using (var response = await _fixture.GetAsync("api/chats", vetrov.AccessToken))
        {
            var chats = await IntegrationFixture.ReadJsonAsync<List<ChatDto>>(response);
            Assert.Equal(1, chats[0].Id);
            Assert.Equal("Привет из теста!", chats[0].LastMessageText);
            Assert.Equal("Алексей Ветров", chats[0].LastMessageSenderName);
            Assert.NotNull(chats[0].LastMessageAt);
            Assert.InRange(chats[0].LastMessageAt!.Value, DateTime.UtcNow.AddMinutes(-5), DateTime.UtcNow.AddMinutes(5));
        }
    }

    [Fact]
    public async Task SendMessage_Invalid_ShouldValidateTextAndAccess()
    {
        await _fixture.ResetApiDatabaseAsync();
        var vetrov = await _fixture.LoginAsync("vetrov");

        await AssertSendBadRequestAsync(1, new SendMessageRequest(""), vetrov.AccessToken, "не может быть пустым");
        await AssertSendBadRequestAsync(1, new SendMessageRequest("   "), vetrov.AccessToken, "не может быть пустым");
        await AssertSendBadRequestAsync(1, new SendMessageRequest(null), vetrov.AccessToken, "не может быть пустым");
        await AssertSendBadRequestAsync(1, new SendMessageRequest(new string('a', 2001)), vetrov.AccessToken, "слишком длинное");

        using (var notMember = await _fixture.PostAsync(
            "api/chats/2/messages", new SendMessageRequest("Чужой чат"), vetrov.AccessToken))
            Assert.Equal(HttpStatusCode.NotFound, notMember.StatusCode);

        using (var missing = await _fixture.PostAsync(
            "api/chats/999999/messages", new SendMessageRequest("Нет чата"), vetrov.AccessToken))
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);

        using (var unauthorized = await _fixture.PostAsync(
            "api/chats/1/messages", new SendMessageRequest("Без токена")))
            Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);

        await using var db = _fixture.CreateApiContext();
        Assert.Equal(15, await db.Messages.CountAsync());
    }

    [Fact]
    public async Task Members_ShouldReturnChatParticipantsWithProfilesAndTags()
    {
        await _fixture.ResetApiDatabaseAsync();
        var vetrov = await _fixture.LoginAsync("vetrov");

        using (var response = await _fixture.GetAsync("api/chats/1/members", vetrov.AccessToken))
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var members = await IntegrationFixture.ReadJsonAsync<List<ChatMemberDto>>(response);
            Assert.Equal(3, members.Count);
            Assert.Equal(new long[] { 1001, 1002, 1003 }, members.Select(m => m.JournalId).OrderBy(x => x).ToArray());

            var v = members.Single(m => m.JournalId == 1001);
            Assert.Equal("Алексей Ветров", v.Name);
            Assert.Null(v.AvatarUrl);
            Assert.True(v.IsOnline);
            Assert.Equal("9/3-РПО-24/1", v.Group);
            Assert.Equal(1, v.Gender);
            Assert.Equal(22, v.Age);
            Assert.Equal("Backend-разработчик", v.Description);
            Assert.Equal(
                new[] { "ASP.NET Core", "C#", "EF Core", "MySQL" },
                v.Tags.OrderBy(x => x, StringComparer.Ordinal));

            var s = members.Single(m => m.JournalId == 1002);
            Assert.Equal("Мария Соколова", s.Name);
            Assert.Equal("9/3-КГиД-24/1", s.Group);
            Assert.Equal(0, s.Gender);
            Assert.Equal(22, s.Age);
            Assert.True(s.IsOnline);
            Assert.Equal("UI/UX и фронтенд", s.Description);
            Assert.Equal(
                new[] { "JavaScript", "React", "UI/UX", "Дизайнер" },
                s.Tags.OrderBy(x => x, StringComparer.Ordinal));

            var o = members.Single(m => m.JournalId == 1003);
            Assert.Equal("Дмитрий Орлов", o.Name);
            Assert.Equal("9/3-РПО-24/1", o.Group);
            Assert.Equal(1, o.Gender);
            Assert.Equal(23, o.Age);
            Assert.True(o.IsOnline);
            Assert.Equal("Люблю C# и Python", o.Description);
            Assert.Equal(
                new[] { "C#", "Git", "Python", "SQL" },
                o.Tags.OrderBy(x => x, StringComparer.Ordinal));
        }

        using (var response = await _fixture.GetAsync("api/chats/4/members", vetrov.AccessToken))
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var members = await IntegrationFixture.ReadJsonAsync<List<ChatMemberDto>>(response);
            Assert.Equal(2, members.Count);
            Assert.Equal(new long[] { 1001, 1003 }, members.Select(m => m.JournalId).OrderBy(x => x).ToArray());
        }

        var novikov = await _fixture.LoginAsync("novikov");
        using (var notParticipant = await _fixture.GetAsync("api/chats/4/members", novikov.AccessToken))
            Assert.Equal(HttpStatusCode.NotFound, notParticipant.StatusCode);
        using (var missing = await _fixture.GetAsync("api/chats/999999/members", novikov.AccessToken))
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        using (var unauthorized = await _fixture.GetAsync("api/chats/1/members"))
            Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
    }

    private async Task AssertSendBadRequestAsync(
        int chatId, SendMessageRequest request, string token, string expectedErrorPart)
    {
        using var response = await _fixture.PostAsync($"api/chats/{chatId}/messages", request, token);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(expectedErrorPart, await response.Content.ReadAsStringAsync());
    }
}