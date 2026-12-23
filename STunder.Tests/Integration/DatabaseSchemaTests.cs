using STunder.Tests.Integration;

namespace STunder.Tests.Integration;

[Collection(IntegrationCollection.Name)]
public class DatabaseSchemaTests
{
    private readonly IntegrationFixture _fixture;

    public DatabaseSchemaTests(IntegrationFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Migrations_ShouldBeApplied()
    {
        await using var db = _fixture.CreateCoreContext();

        var migrations = await DbTestHelper.ScalarStringsAsync(
            db, "SELECT MigrationId FROM `__EFMigrationsHistory` ORDER BY MigrationId");

        Assert.Contains("20261219153918_InitialCreate", migrations);
        Assert.Contains("20261220105626_QuestionnaireSchema", migrations);
        Assert.Contains("20261221043938_UpdateModel", migrations);
        Assert.Contains("20261221135251_AddQuestionnaireEventName", migrations);
    }

    [Fact]
    public async Task Tables_ShouldMatchExpectedSchema()
    {
        await using var db = _fixture.CreateCoreContext();

        var actual = await DbTestHelper.ScalarStringsAsync(
            db, "SELECT table_name FROM information_schema.tables WHERE table_schema = DATABASE()");

        var expected = new[]
        {
            "Users", "Tags", "User_tags", "Questionnaires", "Questionnaire_tags",
            "Responses", "Groups", "Group_members", "Messages", "Notifications",
            "__EFMigrationsHistory"
        };

        Assert.Equal(
            expected.OrderBy(x => x, StringComparer.Ordinal),
            actual.OrderBy(x => x, StringComparer.Ordinal));
    }

    [Fact]
    public async Task Questionnaires_ShouldHaveEventNameColumn()
    {
        await using var db = _fixture.CreateCoreContext();

        var rows = await DbTestHelper.QueryAsync(db, """
            SELECT DATA_TYPE, CHARACTER_MAXIMUM_LENGTH, IS_NULLABLE
            FROM information_schema.columns
            WHERE table_schema = DATABASE()
              AND table_name = 'Questionnaires'
              AND column_name = 'event_name'
            """);

        var row = Assert.Single(rows);
        Assert.Equal("varchar", row[0]);
        Assert.Equal(100L, Convert.ToInt64(row[1]));
        Assert.Equal("YES", row[2]);
    }

    [Fact]
    public async Task UniqueIndexes_ShouldProtectAgainstDuplicates()
    {
        await using var db = _fixture.CreateCoreContext();

        var rows = await DbTestHelper.QueryAsync(db, """
            SELECT table_name, index_name, GROUP_CONCAT(column_name ORDER BY seq_in_index)
            FROM information_schema.statistics
            WHERE table_schema = DATABASE()
              AND non_unique = 0
              AND index_name <> 'PRIMARY'
            GROUP BY table_name, index_name
            """);

        var actual = rows.ToDictionary(
            row => $"{row[0]}.{row[1]}",
            row => Convert.ToString(row[2]) ?? "");

        Assert.Equal("UserJournalId", actual["Users.ux_users_user_journal_id"]);
        Assert.Equal("name_tag", actual["Tags.ux_tags_name_tag"]);
        Assert.Equal("questionnaire_id,candidate_id", actual["Responses.ux_responses_questionnaire_candidate"]);
        Assert.Equal("group_id,user_id", actual["Group_members.IX_Group_members_group_id_user_id"]);
    }

    [Fact]
    public async Task ForeignKeys_ShouldHaveExpectedDeleteRules()
    {
        await using var db = _fixture.CreateCoreContext();

        var rows = await DbTestHelper.QueryAsync(db, """
            SELECT kcu.table_name, kcu.column_name, kcu.referenced_table_name,
                   kcu.referenced_column_name, rc.delete_rule
            FROM information_schema.key_column_usage kcu
            JOIN information_schema.referential_constraints rc
              ON rc.constraint_schema = kcu.table_schema
             AND rc.constraint_name = kcu.constraint_name
            WHERE kcu.table_schema = DATABASE()
              AND kcu.referenced_table_name IS NOT NULL
            """);

        var actual = rows
            .Select(row => $"{row[0]}.{row[1]}->{row[2]}.{row[3]}:{row[4]}")
            .ToHashSet(StringComparer.Ordinal);

        var expected = new[]
        {
            "Group_members.group_id->Groups.id:CASCADE",
            "Group_members.user_id->Users.id:RESTRICT",
            "Groups.questionnaire_id->Questionnaires.id:CASCADE",
            "Messages.group_id->Groups.id:CASCADE",
            "Messages.sender_id->Users.id:RESTRICT",
            "Notifications.user_id->Users.id:CASCADE",
            "Questionnaire_tags.questionnaire_id->Questionnaires.id:CASCADE",
            "Questionnaire_tags.tag_id->Tags.id:CASCADE",
            "Questionnaires.owner_id->Users.id:RESTRICT",
            "Responses.group_id->Groups.id:SET NULL",
            "Responses.questionnaire_id->Questionnaires.id:CASCADE",
            "Responses.candidate_id->Users.id:CASCADE",
            "User_tags.tag_id->Tags.id:CASCADE",
            "User_tags.user_id->Users.id:CASCADE"
        };

        Assert.Equal(expected.Length, actual.Count);
        foreach (var relation in expected)
            Assert.Contains(relation, actual);
    }
}