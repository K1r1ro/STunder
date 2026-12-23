using System.Net;
using Microsoft.EntityFrameworkCore;
using STunder.Shared;

namespace STunder.Tests.Integration;

[Collection(IntegrationCollection.Name)]
public class ApiQuestionnairesTests
{
    private readonly IntegrationFixture _fixture;

    public ApiQuestionnairesTests(IntegrationFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Create_Valid_ShouldPersistQuestionnaireTagsGroupAndOwner()
    {
        await _fixture.ResetApiDatabaseAsync();
        var orlov = await _fixture.LoginAsync("orlov");

        var request = new CreateQuestionnaireRequest(
            "  Тестовая анкета API  ",
            "  Описание из теста  ",
            new DateOnly(2027, 12, 31),
            "  Хакатон 2027  ",
            new[] { "C#", "Новый тег API", "c#", "  " });

        using var response = await _fixture.PostAsync("api/questionnaires", request, orlov.AccessToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var dto = await IntegrationFixture.ReadJsonAsync<QuestionnaireDto>(response);
        Assert.True(dto.Id > 0);
        Assert.EndsWith($"/api/questionnaires/{dto.Id}", response.Headers.Location!.ToString());
        Assert.Equal("Тестовая анкета API", dto.Title);
        Assert.Equal("Описание из теста", dto.Description);
        Assert.Equal("open", dto.Status);
        Assert.Equal(new DateOnly(2027, 12, 31), dto.Deadline);
        Assert.Equal("Хакатон 2027", dto.EventName);
        Assert.Equal(0, dto.ResponsesCount);
        Assert.Equal(
            new[] { "C#", "Новый тег API" },
            dto.Tags.OrderBy(x => x, StringComparer.Ordinal));
        Assert.InRange(dto.CreatedAt, DateTime.UtcNow.AddMinutes(-5), DateTime.UtcNow.AddMinutes(5));

        await using var db = _fixture.CreateApiContext();
        var owner = await db.Users.AsNoTracking().SingleAsync(u => u.UserJournalId == 1003);
        var stored = await db.Questionnaires.AsNoTracking().SingleAsync(q => q.Id == dto.Id);

        Assert.Equal(owner.Id, stored.OwnerId);
        Assert.Equal("Тестовая анкета API", stored.Title);
        Assert.Equal("Описание из теста", stored.Description);
        Assert.Equal("open", stored.Status);
        Assert.Equal(new DateTime(2027, 12, 31), stored.Deadline);
        Assert.Equal("Хакатон 2027", stored.EventName);

        var linkedTags = await db.QuestionnaireTags.AsNoTracking()
            .Where(qt => qt.QuestionnaireId == dto.Id)
            .Select(qt => qt.Tag.NameTag)
            .ToListAsync();
        Assert.Equal(
            new[] { "C#", "Новый тег API" },
            linkedTags.OrderBy(x => x, StringComparer.Ordinal));

        Assert.Equal(1, await db.Tags.CountAsync(t => t.NameTag == "C#"));
        Assert.Equal(1, await db.Tags.CountAsync(t => t.NameTag == "Новый тег API"));
        Assert.Equal(17, await db.Tags.CountAsync());

        var group = await db.Groups.AsNoTracking().SingleAsync(g => g.QuestionnaireId == dto.Id);
        Assert.Equal("group", group.Type);
        Assert.Equal("Тестовая анкета API", group.Title);
        Assert.False(group.IsDeleted);

        var member = await db.GroupMembers.AsNoTracking().SingleAsync(m => m.GroupId == group.Id);
        Assert.Equal(owner.Id, member.UserId);
        Assert.True(member.Role);

        using var myResponse = await _fixture.GetAsync("api/questionnaires/my", orlov.AccessToken);
        Assert.Equal(HttpStatusCode.OK, myResponse.StatusCode);
        var my = await IntegrationFixture.ReadJsonAsync<List<QuestionnaireDto>>(myResponse);
        var mine = Assert.Single(my);
        Assert.Equal(dto.Id, mine.Id);
        Assert.Equal(dto.Title, mine.Title);
    }

    [Fact]
    public async Task Create_Invalid_ShouldReturnBadRequestAndNotPersist()
    {
        await _fixture.ResetApiDatabaseAsync();
        var orlov = await _fixture.LoginAsync("orlov");

        var valid = new CreateQuestionnaireRequest("Анкета", "Описание", null, null, new[] { "C#" });

        using (var unauthorized = await _fixture.PostAsync("api/questionnaires", valid))
            Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);

        await AssertCreateBadRequestAsync(
            new CreateQuestionnaireRequest("   ", null, null, null, new[] { "C#" }),
            orlov.AccessToken, "Введите название анкеты");
        await AssertCreateBadRequestAsync(
            new CreateQuestionnaireRequest(new string('т', 81), null, null, null, new[] { "C#" }),
            orlov.AccessToken, "не должно быть длиннее 80");
        await AssertCreateBadRequestAsync(
            new CreateQuestionnaireRequest("Анкета", new string('d', 2001), null, null, new[] { "C#" }),
            orlov.AccessToken, "не должно быть длиннее 2000");
        await AssertCreateBadRequestAsync(
            new CreateQuestionnaireRequest("Анкета", null, null, new string('e', 101), new[] { "C#" }),
            orlov.AccessToken, "не должно быть длиннее 100");
        await AssertCreateBadRequestAsync(
            new CreateQuestionnaireRequest("Анкета", null, null, null, null),
            orlov.AccessToken, "Добавьте хотя бы один навык");
        await AssertCreateBadRequestAsync(
            new CreateQuestionnaireRequest("Анкета", null, null, null, Array.Empty<string>()),
            orlov.AccessToken, "Добавьте хотя бы один навык");
        await AssertCreateBadRequestAsync(
            new CreateQuestionnaireRequest("Анкета", null, null, null, new[] { "  ", "" }),
            orlov.AccessToken, "Добавьте хотя бы один навык");
        await AssertCreateBadRequestAsync(
            new CreateQuestionnaireRequest("Анкета", null, null, null, new[] { new string('t', 51) }),
            orlov.AccessToken, "не должно быть длиннее 50");

        using var myResponse = await _fixture.GetAsync("api/questionnaires/my", orlov.AccessToken);
        Assert.Equal(HttpStatusCode.OK, myResponse.StatusCode);
        Assert.Empty(await IntegrationFixture.ReadJsonAsync<List<QuestionnaireDto>>(myResponse));
    }

    [Fact]
    public async Task My_ShouldReturnOnlyCurrentUsersQuestionnaires()
    {
        await _fixture.ResetApiDatabaseAsync();

        var vetrov = await _fixture.LoginAsync("vetrov");
        using (var response = await _fixture.GetAsync("api/questionnaires/my", vetrov.AccessToken))
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var list = await IntegrationFixture.ReadJsonAsync<List<QuestionnaireDto>>(response);
            var card = Assert.Single(list);

            Assert.Equal(1, card.Id);
            Assert.Equal("Платформа для студенческих проектов", card.Title);
            Assert.Equal("Сервис, где студенты находят команду и проекты.", card.Description);
            Assert.Equal("open", card.Status);
            Assert.Equal(new DateOnly(2027, 3, 1), card.Deadline);
            Assert.Null(card.EventName);
            Assert.Equal(1, card.ResponsesCount);
            Assert.Equal(
                new[] { "ASP.NET Core", "C#", "MySQL", "Программист" },
                card.Tags.OrderBy(x => x, StringComparer.Ordinal));
            Assert.InRange(card.CreatedAt, DateTime.UtcNow.AddDays(-21), DateTime.UtcNow.AddDays(-19));
        }

        var orlov = await _fixture.LoginAsync("orlov");
        using (var response = await _fixture.GetAsync("api/questionnaires/my", orlov.AccessToken))
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Empty(await IntegrationFixture.ReadJsonAsync<List<QuestionnaireDto>>(response));
        }

        using (var unauthorized = await _fixture.GetAsync("api/questionnaires/my"))
            Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
    }

    [Fact]
    public async Task Update_OwnerCanEdit_ShouldSyncTagsAndGroupTitle()
    {
        await _fixture.ResetApiDatabaseAsync();
        var orlov = await _fixture.LoginAsync("orlov");

        var created = await CreateAsync(orlov.AccessToken,
            new CreateQuestionnaireRequest(
                "Исходная анкета", "Старое описание", new DateOnly(2027, 1, 1), "Старое событие",
                new[] { "C#", "Старый тег" }));

        var update = new UpdateQuestionnaireRequest(
            "  Новая анкета  ",
            "Новое описание",
            new DateOnly(2028, 1, 15),
            "Новое событие",
            "closed",
            new[] { "Python", "Старый тег", "python", "Новый тег 2", " " });

        using var response = await _fixture.PutAsync(
            $"api/questionnaires/{created.Id}", update, orlov.AccessToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updated = await IntegrationFixture.ReadJsonAsync<QuestionnaireDto>(response);
        Assert.Equal(created.Id, updated.Id);
        Assert.Equal("Новая анкета", updated.Title);
        Assert.Equal("Новое описание", updated.Description);
        Assert.Equal(new DateOnly(2028, 1, 15), updated.Deadline);
        Assert.Equal("Новое событие", updated.EventName);
        Assert.Equal("closed", updated.Status);
        Assert.Equal(0, updated.ResponsesCount);
        Assert.Equal(
            new[] { "Python", "Новый тег 2", "Старый тег" },
            updated.Tags.OrderBy(x => x, StringComparer.Ordinal));

        await using (var db = _fixture.CreateApiContext())
        {
            var stored = await db.Questionnaires.AsNoTracking().SingleAsync(q => q.Id == created.Id);
            Assert.Equal("Новая анкета", stored.Title);
            Assert.Equal("Новое описание", stored.Description);
            Assert.Equal(new DateTime(2028, 1, 15), stored.Deadline);
            Assert.Equal("Новое событие", stored.EventName);
            Assert.Equal("closed", stored.Status);

            var linkedTags = await db.QuestionnaireTags.AsNoTracking()
                .Where(qt => qt.QuestionnaireId == created.Id)
                .Select(qt => qt.Tag.NameTag)
                .ToListAsync();
            Assert.Equal(3, linkedTags.Count);
            Assert.Equal(
                new[] { "Python", "Новый тег 2", "Старый тег" },
                linkedTags.OrderBy(x => x, StringComparer.Ordinal));
            Assert.DoesNotContain("C#", linkedTags);

            Assert.Equal(1, await db.Tags.CountAsync(t => t.NameTag == "C#"));
            Assert.Equal(1, await db.Tags.CountAsync(t => t.NameTag == "Python"));
            Assert.Equal(1, await db.Tags.CountAsync(t => t.NameTag == "Старый тег"));
            Assert.Equal(1, await db.Tags.CountAsync(t => t.NameTag == "Новый тег 2"));
            Assert.Equal(0, await DbTestHelper.ScalarLongAsync(db,
                "SELECT COUNT(*) FROM Tags WHERE BINARY name_tag = 'python'"));

            var group = await db.Groups.AsNoTracking()
                .SingleAsync(g => g.QuestionnaireId == created.Id && g.Type == "group");
            Assert.Equal("Новая анкета", group.Title);
        }

        await AssertUpdateBadRequestAsync(created.Id,
            new UpdateQuestionnaireRequest("Анкета", null, null, null, "archived", new[] { "C#" }),
            orlov.AccessToken, "Статус должен быть");
        await AssertUpdateBadRequestAsync(created.Id,
            new UpdateQuestionnaireRequest("   ", null, null, null, "open", new[] { "C#" }),
            orlov.AccessToken, "Введите название анкеты");
        await AssertUpdateBadRequestAsync(created.Id,
            new UpdateQuestionnaireRequest(new string('т', 81), null, null, null, "open", new[] { "C#" }),
            orlov.AccessToken, "не должно быть длиннее 80");
        await AssertUpdateBadRequestAsync(created.Id,
            new UpdateQuestionnaireRequest("Анкета", new string('d', 2001), null, null, "open", new[] { "C#" }),
            orlov.AccessToken, "не должно быть длиннее 2000");
        await AssertUpdateBadRequestAsync(created.Id,
            new UpdateQuestionnaireRequest("Анкета", null, null, new string('e', 101), "open", new[] { "C#" }),
            orlov.AccessToken, "не должно быть длиннее 100");
        await AssertUpdateBadRequestAsync(created.Id,
            new UpdateQuestionnaireRequest("Анкета", null, null, null, "open", null),
            orlov.AccessToken, "Добавьте хотя бы один навык");
        await AssertUpdateBadRequestAsync(created.Id,
            new UpdateQuestionnaireRequest("Анкета", null, null, null, "open", Array.Empty<string>()),
            orlov.AccessToken, "Добавьте хотя бы один навык");
        await AssertUpdateBadRequestAsync(created.Id,
            new UpdateQuestionnaireRequest("Анкета", null, null, null, "open", new[] { new string('t', 51) }),
            orlov.AccessToken, "не должно быть длиннее 50");

        var validUpdate = new UpdateQuestionnaireRequest("Анкета", null, null, null, "open", new[] { "C#" });
        await AssertUpdateStatusAsync(999_999, validUpdate, orlov.AccessToken, HttpStatusCode.NotFound);
        await AssertUpdateStatusAsync(created.Id, validUpdate, token: null, HttpStatusCode.Unauthorized);

        await using (var db = _fixture.CreateApiContext())
        {
            var stored = await db.Questionnaires.AsNoTracking().SingleAsync(q => q.Id == created.Id);
            Assert.Equal("Новая анкета", stored.Title);
            Assert.Equal("closed", stored.Status);
        }
    }

    [Fact]
    public async Task Update_ForeignOrMissingQuestionnaire_ShouldReturn404()
    {
        await _fixture.ResetApiDatabaseAsync();
        var orlov = await _fixture.LoginAsync("orlov");
        var created = await CreateAsync(orlov.AccessToken,
            new CreateQuestionnaireRequest("Чужая анкета", null, null, null, new[] { "C#" }));

        var vetrov = await _fixture.LoginAsync("vetrov");
        var update = new UpdateQuestionnaireRequest("Попытка взлома", null, null, null, "open", new[] { "C#" });

        using (var response = await _fixture.PutAsync(
            $"api/questionnaires/{created.Id}", update, vetrov.AccessToken))
        {
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        using (var unauthorized = await _fixture.PutAsync($"api/questionnaires/{created.Id}", update))
            Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);

        using (var missing = await _fixture.PutAsync("api/questionnaires/999999", update, orlov.AccessToken))
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);

        await using var db = _fixture.CreateApiContext();
        var stored = await db.Questionnaires.AsNoTracking().SingleAsync(q => q.Id == created.Id);
        Assert.Equal("Чужая анкета", stored.Title);
    }

    [Fact]
    public async Task Tags_ShouldReturnExistingTagsSorted()
    {
        await _fixture.ResetApiDatabaseAsync();
        var vetrov = await _fixture.LoginAsync("vetrov");

        using var response = await _fixture.GetAsync("api/tags", vetrov.AccessToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var tags = await IntegrationFixture.ReadJsonAsync<List<string>>(response);

        var expected = new[]
        {
            "C#", "ASP.NET Core", "MySQL", "EF Core", "Дизайнер", "Программист",
            "Тестировщик", "Аналитик", "UI/UX", "Python", "JavaScript", "React",
            "SQL", "Git", "Docker", "Преподаватель"
        };

        Assert.Equal(16, tags.Count);
        Assert.Equal(tags.Count, tags.Distinct().Count());
        Assert.Equal(expected.OrderBy(x => x, StringComparer.Ordinal), tags.OrderBy(x => x, StringComparer.Ordinal));

        using var unauthorized = await _fixture.GetAsync("api/tags");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
    }

    private async Task<QuestionnaireDto> CreateAsync(string token, CreateQuestionnaireRequest request)
    {
        using var response = await _fixture.PostAsync("api/questionnaires", request, token);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await IntegrationFixture.ReadJsonAsync<QuestionnaireDto>(response);
    }

    private async Task AssertCreateBadRequestAsync(
        CreateQuestionnaireRequest request, string token, string expectedErrorPart)
    {
        using var response = await _fixture.PostAsync("api/questionnaires", request, token);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(expectedErrorPart, await response.Content.ReadAsStringAsync());
    }

    private async Task AssertUpdateBadRequestAsync(
        int id, UpdateQuestionnaireRequest request, string token, string expectedErrorPart)
    {
        using var response = await _fixture.PutAsync($"api/questionnaires/{id}", request, token);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(expectedErrorPart, await response.Content.ReadAsStringAsync());
    }

    private async Task AssertUpdateStatusAsync(
        int id, UpdateQuestionnaireRequest request, string? token, HttpStatusCode expected)
    {
        using var response = await _fixture.PutAsync($"api/questionnaires/{id}", request, token);
        Assert.Equal(expected, response.StatusCode);
    }
}