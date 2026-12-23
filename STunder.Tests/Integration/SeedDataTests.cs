using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using STunder.Data.Data;
using STunder.Data.Models;

namespace STunder.Tests.Integration;

[Collection(IntegrationCollection.Name)]
public class SeedDataTests
{
    private readonly IntegrationFixture _fixture;

    public SeedDataTests(IntegrationFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Seed_ShouldCreateExpectedDemoData()
    {
        await using var db = _fixture.CreateCoreContext();

        Assert.Equal(8, await db.Users.CountAsync());
        Assert.Equal(16, await db.Tags.CountAsync());
        Assert.Equal(29, await db.UserTags.CountAsync());
        Assert.Equal(3, await db.Questionnaires.CountAsync());
        Assert.Equal(12, await db.QuestionnaireTags.CountAsync());
        Assert.Equal(3, await db.Groups.CountAsync(g => g.Type == "group"));
        Assert.Equal(3, await db.Groups.CountAsync(g => g.Type == "personal"));
        Assert.Equal(15, await db.GroupMembers.CountAsync());
        Assert.Equal(15, await db.Messages.CountAsync());
        Assert.Equal(3, await db.Responses.CountAsync());
        Assert.Equal(3, await db.Notifications.CountAsync());
    }

    [Fact]
    public async Task Seed_ShouldBeIdempotent()
    {
        await using var db = _fixture.CreateCoreContext();

        DbSeeder.Seed(db);
        DbSeeder.Seed(db);

        Assert.Equal(8, await db.Users.CountAsync());
        Assert.Equal(16, await db.Tags.CountAsync());
        Assert.Equal(3, await db.Questionnaires.CountAsync());
        Assert.Equal(6, await db.Groups.CountAsync());
        Assert.Equal(15, await db.Messages.CountAsync());
    }

    [Fact]
    public async Task Seed_ShouldHaveValidIntegrity()
    {
        await using var db = _fixture.CreateCoreContext();

        Assert.Equal(0, await DbTestHelper.ScalarLongAsync(db, """
            SELECT COUNT(*) FROM Questionnaires q
            WHERE NOT EXISTS (
                SELECT 1 FROM `Groups` g
                WHERE g.questionnaire_id = q.id AND g.type = 'group' AND g.is_deleted = 0)
            """));

        Assert.Equal(0, await DbTestHelper.ScalarLongAsync(db, """
            SELECT COUNT(*) FROM `Groups` g
            WHERE NOT EXISTS (SELECT 1 FROM Group_members gm WHERE gm.group_id = g.id)
            """));

        Assert.Equal(0, await DbTestHelper.ScalarLongAsync(db, """
            SELECT COUNT(*) FROM `Groups` g
            WHERE NOT EXISTS (
                SELECT 1 FROM Group_members gm WHERE gm.group_id = g.id AND gm.role = 1)
            """));

        Assert.Equal(0, await DbTestHelper.ScalarLongAsync(db, """
            SELECT COUNT(*) FROM Messages m
            WHERE NOT EXISTS (
                SELECT 1 FROM Group_members gm
                WHERE gm.group_id = m.group_id AND gm.user_id = m.sender_id)
            """));

        Assert.Equal(0, await DbTestHelper.ScalarLongAsync(db, """
            SELECT COUNT(*) FROM Responses r
            LEFT JOIN `Groups` g ON g.id = r.group_id
            WHERE r.status = 'accepted'
              AND (g.id IS NULL OR g.type <> 'personal' OR g.questionnaire_id <> r.questionnaire_id)
            """));

        Assert.Equal(0, await DbTestHelper.ScalarLongAsync(db, """
            SELECT COUNT(*) FROM `Groups` g
            WHERE g.type = 'personal'
              AND (SELECT COUNT(*) FROM Group_members gm WHERE gm.group_id = g.id) <> 2
            """));

        Assert.Equal(0, await DbTestHelper.ScalarLongAsync(db, """
            SELECT COUNT(*) FROM `Groups` WHERE type NOT IN ('group', 'personal')
            """));

        Assert.Equal(0, await DbTestHelper.ScalarLongAsync(db, """
            SELECT COUNT(*) FROM Notifications WHERE JSON_VALID(payload) = 0
            """));
    }

    [Fact]
    public async Task Seed_ShouldPreserveRelationshipsAndCyrillic()
    {
        await using var db = _fixture.CreateCoreContext();

        var q1 = await db.Questionnaires
            .AsNoTracking()
            .AsSplitQuery()
            .Include(q => q.Owner)
            .Include(q => q.QuestionnaireTags).ThenInclude(qt => qt.Tag)
            .Include(q => q.Groups).ThenInclude(g => g.Members)
            .Include(q => q.Responses).ThenInclude(r => r.Candidate)
            .SingleAsync(q => q.Title == "Платформа для студенческих проектов");

        Assert.Equal(1001, q1.Owner.UserJournalId);
        Assert.Equal(4, q1.QuestionnaireTags.Count);
        Assert.Equal(
            new[] { "ASP.NET Core", "C#", "MySQL", "Программист" },
            q1.QuestionnaireTags.Select(qt => qt.Tag.NameTag).OrderBy(x => x, StringComparer.Ordinal));

        var mainGroup = Assert.Single(q1.Groups, g => g.Type == "group");
        Assert.Equal(3, mainGroup.Members.Count);

        var personalGroup = Assert.Single(q1.Groups, g => g.Type == "personal");
        Assert.Equal(2, personalGroup.Members.Count);

        var response = Assert.Single(q1.Responses);
        Assert.Equal("accepted", response.Status);
        Assert.Equal(1003, response.Candidate.UserJournalId);
        Assert.Equal(personalGroup.Id, response.GroupId);

        var notifications = await db.Notifications.AsNoTracking().ToListAsync();
        Assert.Equal(3, notifications.Count);
        foreach (var notification in notifications)
        {
            using var payload = JsonDocument.Parse(notification.Payload);
            Assert.True(payload.RootElement.TryGetProperty("kind", out var kind));
            Assert.Contains(kind.GetString(), new[] { "invite", "message" });
        }
    }
}