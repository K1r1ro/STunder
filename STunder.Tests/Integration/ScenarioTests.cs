using Microsoft.EntityFrameworkCore;
using STunder.Data.Data;
using STunder.Data.Models;

namespace STunder.Tests.Integration;

[Collection(IntegrationCollection.Name)]
public class ScenarioTests
{
    private readonly IntegrationFixture _fixture;

    public ScenarioTests(IntegrationFixture fixture) => _fixture = fixture;

    private static async Task WithRollbackAsync(IntegrationFixture fixture, Func<AppDbContext, Task> test)
    {
        await using var db = fixture.CreateCoreContext();
        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            await test(db);
        }
        finally
        {
            await transaction.RollbackAsync();
        }
    }

    [Fact]
    public Task CreateQuestionnaireByTagNames_ShouldCreateQuestionnaireTagsGroupAndOwner()
        => WithRollbackAsync(_fixture, async db =>
        {
            var owner = await db.Users.SingleAsync(u => u.UserJournalId == 1001);

            var questionnaire = QuestionnaireScenario.CreateQuestionnaireByTagNames(
                db,
                owner.Id,
                "Тестовая анкета сценария",
                "Описание из теста",
                new DateTime(2027, 12, 31),
                new[] { "C#", "Новый тег сценария", " c# ", " " },
                "open",
                "Тест-событие");

            Assert.True(questionnaire.Id > 0);
            Assert.Equal(owner.Id, questionnaire.OwnerId);
            Assert.Equal("open", questionnaire.Status);
            Assert.Equal(new DateTime(2027, 12, 31), questionnaire.Deadline);
            Assert.Equal("Тест-событие", questionnaire.EventName);

            Assert.Equal(2, questionnaire.QuestionnaireTags.Count);
            Assert.Contains(questionnaire.QuestionnaireTags, qt => qt.Tag.NameTag == "C#");
            Assert.Contains(questionnaire.QuestionnaireTags, qt => qt.Tag.NameTag == "Новый тег сценария");

            var group = Assert.Single(questionnaire.Groups);
            Assert.Equal("group", group.Type);
            Assert.Equal("Тестовая анкета сценария", group.Title);
            Assert.False(group.IsDeleted);
            var member = Assert.Single(group.Members);
            Assert.Equal(owner.Id, member.UserId);
            Assert.True(member.Role);

            Assert.Equal(2, await db.QuestionnaireTags.CountAsync(qt => qt.QuestionnaireId == questionnaire.Id));
            Assert.Equal(1, await db.Groups.CountAsync(g => g.QuestionnaireId == questionnaire.Id));
            Assert.Equal(1, await db.GroupMembers.CountAsync(m => m.GroupId == group.Id));
            Assert.Equal(1, await db.Tags.CountAsync(t => t.NameTag == "C#"));
            Assert.Equal(1, await db.Tags.CountAsync(t => t.NameTag == "Новый тег сценария"));
        });

    [Fact]
    public Task CreateQuestionnaire_ShouldValidateTagsAndOwner()
        => WithRollbackAsync(_fixture, async db =>
        {
            var owner = await db.Users.SingleAsync(u => u.UserJournalId == 1001);

            Assert.Throws<InvalidOperationException>(() =>
                QuestionnaireScenario.CreateQuestionnaireByTagNames(
                    db, owner.Id, "Без тегов", "d", null, Array.Empty<string>()));
            Assert.Throws<InvalidOperationException>(() =>
                QuestionnaireScenario.CreateQuestionnaireByTagNames(
                    db, owner.Id, "Пустые теги", "d", null, new[] { "   " }));
            Assert.Throws<InvalidOperationException>(() =>
                QuestionnaireScenario.CreateQuestionnaireByTagNames(
                    db, owner.Id, "Длинный тег", "d", null, new[] { new string('x', 51) }));
            Assert.Throws<InvalidOperationException>(() =>
                QuestionnaireScenario.CreateQuestionnaire(
                    db, owner.Id, "Неизвестный тег", "d", null, new[] { int.MaxValue }));
            Assert.Throws<InvalidOperationException>(() =>
                QuestionnaireScenario.CreateQuestionnaireByTagNames(
                    db, 999_999, "Чужой владелец", "d", null, new[] { "C#" }));

            var csharpId = await db.Tags.Where(t => t.NameTag == "C#").Select(t => t.Id).SingleAsync();
            var byId = QuestionnaireScenario.CreateQuestionnaire(
                db, owner.Id, "Анкета по Id тега", "d", null, new[] { csharpId, csharpId });

            var link = Assert.Single(byId.QuestionnaireTags);
            Assert.Equal(csharpId, link.TagId);
        });

    [Fact]
    public Task GetOrCreateTags_ShouldReuseExistingCaseInsensitiveAndCreateNew()
        => WithRollbackAsync(_fixture, async db =>
        {
            var before = await db.Tags.CountAsync();

            var tags = QuestionnaireScenario.GetOrCreateTags(db, new[] { "c#", " C# ", "SQL", "Новый тег 2" });

            Assert.Equal(3, tags.Count);
            Assert.Equal("C#", tags.Single(t => t.NameTag.Equals("c#", StringComparison.OrdinalIgnoreCase)).NameTag);
            Assert.Contains(tags, t => t.NameTag == "SQL");
            var newTag = Assert.Single(tags, t => t.NameTag == "Новый тег 2");
            Assert.Equal(0, newTag.Id);

            Assert.Equal(before, await db.Tags.CountAsync());
            Assert.Equal(0, await DbTestHelper.ScalarLongAsync(db, "SELECT COUNT(*) FROM Tags WHERE BINARY name_tag = 'c#'"));
        });

    [Fact]
    public Task GetQuestionnairesForUser_ShouldMatchByUserTags()
        => WithRollbackAsync(_fixture, async db =>
        {
            var novikov = await db.Users.SingleAsync(u => u.UserJournalId == 1008);
            var forNovikov = QuestionnaireScenario.GetQuestionnairesForUser(db, novikov.Id);
            Assert.Equal(new[] { "Аналитика учебных данных" }, forNovikov.Select(q => q.Title).ToArray());

            var vetrov = await db.Users.SingleAsync(u => u.UserJournalId == 1001);
            var forVetrov = QuestionnaireScenario.GetQuestionnairesForUser(db, vetrov.Id);
            Assert.Equal(2, forVetrov.Count);
            Assert.Contains(forVetrov, q => q.Title == "Платформа для студенческих проектов");
            Assert.Contains(forVetrov, q => q.Title == "Аналитика учебных данных");
            Assert.DoesNotContain(forVetrov, q => q.Title == "Мобильный помощник студента");
        });

    [Fact]
    public Task AcceptResponse_ShouldAddCandidateToMainGroupAndCreatePersonalChat()
        => WithRollbackAsync(_fixture, async db =>
        {
            var owner = await db.Users.SingleAsync(u => u.UserJournalId == 1001);
            var candidate = await db.Users.SingleAsync(u => u.UserJournalId == 1003);

            var questionnaire = QuestionnaireScenario.CreateQuestionnaireByTagNames(
                db, owner.Id, "Тест принятия отклика", "desc", new DateTime(2027, 5, 1),
                new[] { "C#" }, "open", "Event");

            var response = new Response
            {
                Questionnaire = questionnaire,
                Candidate = candidate,
                Status = "pending",
                CreatedAt = DateTime.UtcNow
            };
            db.Responses.Add(response);
            await db.SaveChangesAsync();

            var accepted = QuestionnaireScenario.AcceptResponse(db, response.Id, owner.Id);

            Assert.Equal("accepted", accepted.Status);
            Assert.NotNull(accepted.DecidedAt);
            Assert.NotNull(accepted.GroupId);

            var personal = await db.Groups.SingleAsync(g => g.Id == accepted.GroupId);
            Assert.Equal("personal", personal.Type);
            Assert.Equal(questionnaire.Id, personal.QuestionnaireId);
            Assert.Equal($"{candidate.LastName} {candidate.FirstName}", personal.Title);

            var personalMembers = await db.GroupMembers.Where(m => m.GroupId == personal.Id).ToListAsync();
            Assert.Equal(2, personalMembers.Count);
            Assert.Contains(personalMembers, m => m.UserId == owner.Id && m.Role);
            Assert.Contains(personalMembers, m => m.UserId == candidate.Id && !m.Role);

            var mainGroup = await db.Groups.SingleAsync(g => g.QuestionnaireId == questionnaire.Id && g.Type == "group");
            var mainMembers = await db.GroupMembers.Where(m => m.GroupId == mainGroup.Id).ToListAsync();
            Assert.Equal(2, mainMembers.Count);
            Assert.Contains(mainMembers, m => m.UserId == candidate.Id && !m.Role);

            var again = QuestionnaireScenario.AcceptResponse(db, response.Id, owner.Id);
            Assert.Equal(accepted.GroupId, again.GroupId);
            Assert.Equal(1, await db.Groups.CountAsync(g => g.QuestionnaireId == questionnaire.Id && g.Type == "personal"));
            Assert.Equal(1, await db.GroupMembers.CountAsync(m => m.GroupId == mainGroup.Id && m.UserId == candidate.Id));
        });

    [Fact]
    public Task AcceptResponse_ShouldValidateOwnerAndExistence()
        => WithRollbackAsync(_fixture, async db =>
        {
            var owner = await db.Users.SingleAsync(u => u.UserJournalId == 1001);
            var other = await db.Users.SingleAsync(u => u.UserJournalId == 1002);
            var candidate = await db.Users.SingleAsync(u => u.UserJournalId == 1003);

            var questionnaire = QuestionnaireScenario.CreateQuestionnaireByTagNames(
                db, owner.Id, "Тест проверки владельца", "desc", null, new[] { "C#" });

            var response = new Response
            {
                Questionnaire = questionnaire,
                Candidate = candidate,
                Status = "pending",
                CreatedAt = DateTime.UtcNow
            };
            db.Responses.Add(response);
            await db.SaveChangesAsync();

            var exception = Assert.Throws<InvalidOperationException>(() =>
                QuestionnaireScenario.AcceptResponse(db, response.Id, other.Id));
            Assert.Contains("только владелец", exception.Message);

            var stored = await db.Responses.AsNoTracking().SingleAsync(r => r.Id == response.Id);
            Assert.Equal("pending", stored.Status);

            Assert.Throws<InvalidOperationException>(() =>
                QuestionnaireScenario.AcceptResponse(db, 999_999, owner.Id));
        });

    [Fact]
    public Task AcceptResponse_ShouldNotDuplicateCandidateAlreadyInMainGroup()
        => WithRollbackAsync(_fixture, async db =>
        {
            var owner = await db.Users.SingleAsync(u => u.UserJournalId == 1001);
            var candidate = await db.Users.SingleAsync(u => u.UserJournalId == 1003);

            var questionnaire = QuestionnaireScenario.CreateQuestionnaireByTagNames(
                db, owner.Id, "Тест повторного участника", "desc", null, new[] { "C#" });

            var mainGroup = await db.Groups.SingleAsync(g => g.QuestionnaireId == questionnaire.Id && g.Type == "group");
            QuestionnaireScenario.AddMember(db, mainGroup.Id, candidate.Id);

            var response = new Response
            {
                Questionnaire = questionnaire,
                Candidate = candidate,
                Status = "pending",
                CreatedAt = DateTime.UtcNow
            };
            db.Responses.Add(response);
            await db.SaveChangesAsync();

            QuestionnaireScenario.AcceptResponse(db, response.Id, owner.Id);

            Assert.Equal(1, await db.GroupMembers.CountAsync(m => m.GroupId == mainGroup.Id && m.UserId == candidate.Id));
            Assert.Equal(2, await db.GroupMembers.CountAsync(m => m.GroupId == mainGroup.Id));
        });

    [Fact]
    public Task SendMessage_ShouldPersistAndUpdateLastMessage()
        => WithRollbackAsync(_fixture, async db =>
        {
            var owner = await db.Users.SingleAsync(u => u.UserJournalId == 1001);
            var questionnaire = QuestionnaireScenario.CreateQuestionnaireByTagNames(
                db, owner.Id, "Тест сообщений", "desc", null, new[] { "C#" });
            var mainGroup = await db.Groups.SingleAsync(g => g.QuestionnaireId == questionnaire.Id && g.Type == "group");

            var message = QuestionnaireScenario.SendMessage(db, mainGroup.Id, owner.Id, "Привет из сценария");

            Assert.True(message.Id > 0);
            Assert.Equal(mainGroup.Id, message.GroupId);
            Assert.Equal(owner.Id, message.SenderId);
            Assert.Equal("Привет из сценария", message.Text);

            var storedGroup = await db.Groups.AsNoTracking().SingleAsync(g => g.Id == mainGroup.Id);
            Assert.Equal(message.Id, storedGroup.LastMessageId);

            var storedMessage = await db.Messages.AsNoTracking().SingleAsync(m => m.Id == message.Id);
            Assert.Equal(mainGroup.Id, storedMessage.GroupId);
            Assert.Equal(owner.Id, storedMessage.SenderId);
            Assert.Equal("Привет из сценария", storedMessage.Text);

            Assert.Throws<InvalidOperationException>(() =>
                QuestionnaireScenario.SendMessage(db, 999_999, owner.Id, "Нет группы"));
            Assert.Throws<InvalidOperationException>(() =>
                QuestionnaireScenario.SendMessage(db, mainGroup.Id, 999_999, "Нет отправителя"));
        });

    [Fact]
    public Task AddMember_ShouldValidateAndRejectDuplicates()
        => WithRollbackAsync(_fixture, async db =>
        {
            var owner = await db.Users.SingleAsync(u => u.UserJournalId == 1001);
            var candidate = await db.Users.SingleAsync(u => u.UserJournalId == 1003);
            var questionnaire = QuestionnaireScenario.CreateQuestionnaireByTagNames(
                db, owner.Id, "Тест участников", "desc", null, new[] { "C#" });
            var mainGroup = await db.Groups.SingleAsync(g => g.QuestionnaireId == questionnaire.Id && g.Type == "group");

            var member = QuestionnaireScenario.AddMember(db, mainGroup.Id, candidate.Id);

            Assert.True(member.Id > 0);
            Assert.Equal(candidate.Id, member.UserId);
            Assert.False(member.Role);
            Assert.Equal(2, await db.GroupMembers.CountAsync(m => m.GroupId == mainGroup.Id));

            var duplicate = Assert.Throws<InvalidOperationException>(() =>
                QuestionnaireScenario.AddMember(db, mainGroup.Id, candidate.Id));
            Assert.Contains("уже состоит", duplicate.Message);

            Assert.Throws<InvalidOperationException>(() =>
                QuestionnaireScenario.AddMember(db, 999_999, candidate.Id));
            Assert.Throws<InvalidOperationException>(() =>
                QuestionnaireScenario.AddMember(db, mainGroup.Id, 999_999));
        });

    [Fact]
    public Task CreatePersonalGroup_ShouldValidateAndCreateTwoMemberChat()
        => WithRollbackAsync(_fixture, async db =>
        {
            var owner = await db.Users.SingleAsync(u => u.UserJournalId == 1001);
            var other = await db.Users.SingleAsync(u => u.UserJournalId == 1003);
            var questionnaire = QuestionnaireScenario.CreateQuestionnaireByTagNames(
                db, owner.Id, "Тест личного чата", "desc", null, new[] { "C#" });

            var personal = QuestionnaireScenario.CreatePersonalGroup(db, questionnaire.Id, owner.Id, other.Id);

            Assert.True(personal.Id > 0);
            Assert.Equal("personal", personal.Type);
            Assert.Equal("Орлов Дмитрий", personal.Title);
            Assert.Equal(questionnaire.Id, personal.QuestionnaireId);

            var members = await db.GroupMembers.Where(m => m.GroupId == personal.Id).ToListAsync();
            Assert.Equal(2, members.Count);
            Assert.Contains(members, m => m.UserId == owner.Id && m.Role);
            Assert.Contains(members, m => m.UserId == other.Id && !m.Role);

            Assert.Throws<InvalidOperationException>(() =>
                QuestionnaireScenario.CreatePersonalGroup(db, questionnaire.Id, owner.Id, owner.Id));
            Assert.Throws<InvalidOperationException>(() =>
                QuestionnaireScenario.CreatePersonalGroup(db, 999_999, owner.Id, other.Id));
            Assert.Throws<InvalidOperationException>(() =>
                QuestionnaireScenario.CreatePersonalGroup(db, questionnaire.Id, 999_999, other.Id));
            Assert.Throws<InvalidOperationException>(() =>
                QuestionnaireScenario.CreatePersonalGroup(db, questionnaire.Id, owner.Id, 999_999));
        });

    [Fact]
    public Task RunDemo_ShouldBeIdempotentAndCreateFullScenario()
        => WithRollbackAsync(_fixture, async db =>
        {
            var demo = QuestionnaireScenario.RunDemo(db);

            Assert.True(demo.Id > 0);
            Assert.Equal("Демо-анкета: команда для хакатона", demo.Title);
            Assert.Equal("Демо-хакатон", demo.EventName);
            Assert.Equal(new DateTime(2027, 6, 1), demo.Deadline);

            var owner = await db.Users.AsNoTracking().SingleAsync(u => u.UserJournalId == 1001);
            var member = await db.Users.AsNoTracking().SingleAsync(u => u.UserJournalId == 1002);
            Assert.Equal(owner.Id, demo.OwnerId);

            var links = await db.QuestionnaireTags
                .Where(qt => qt.QuestionnaireId == demo.Id)
                .Select(qt => qt.Tag.NameTag)
                .OrderBy(name => name)
                .ToListAsync();
            Assert.Equal(new[] { "C#", "MySQL" }, links);

            var mainGroup = await db.Groups
                .Include(g => g.Members)
                .SingleAsync(g => g.QuestionnaireId == demo.Id && g.Type == "group");
            Assert.Equal(2, mainGroup.Members.Count);
            Assert.Contains(mainGroup.Members, m => m.UserId == owner.Id && m.Role);
            Assert.Contains(mainGroup.Members, m => m.UserId == member.Id && !m.Role);

            var response = await db.Responses
                .Include(r => r.PersonalGroup)
                .SingleAsync(r => r.QuestionnaireId == demo.Id);
            Assert.Equal("accepted", response.Status);
            Assert.Equal(member.Id, response.CandidateId);
            Assert.NotNull(response.PersonalGroup);
            Assert.Equal("personal", response.PersonalGroup!.Type);
            Assert.Equal(response.PersonalGroup.Id, response.GroupId);
            Assert.Equal(2, await db.GroupMembers.CountAsync(m => m.GroupId == response.PersonalGroup.Id));

            var messages = await db.Messages
                .Where(m => m.GroupId == mainGroup.Id)
                .OrderBy(m => m.Id)
                .ToListAsync();
            Assert.Equal(2, messages.Count);
            Assert.Equal(owner.Id, messages[0].SenderId);
            Assert.Equal(member.Id, messages[1].SenderId);
            var storedMainGroup = await db.Groups.AsNoTracking().SingleAsync(g => g.Id == mainGroup.Id);
            Assert.Equal(messages[1].Id, storedMainGroup.LastMessageId);

            var again = QuestionnaireScenario.RunDemo(db);

            Assert.Equal(demo.Id, again.Id);
            Assert.Equal(1, await db.Questionnaires.CountAsync(q => q.Title == "Демо-анкета: команда для хакатона"));
            Assert.Equal(1, await db.Groups.CountAsync(g => g.QuestionnaireId == demo.Id && g.Type == "group"));
            Assert.Equal(1, await db.Groups.CountAsync(g => g.QuestionnaireId == demo.Id && g.Type == "personal"));
            Assert.Equal(2, await db.Messages.CountAsync(m => m.GroupId == mainGroup.Id));
        });
}