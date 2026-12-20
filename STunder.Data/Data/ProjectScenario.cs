using Microsoft.EntityFrameworkCore;
using STunder.Data.Models;

namespace STunder.Data.Data;

public static class QuestionnaireScenario
{
    public static Questionnaire CreateQuestionnaire(
        AppDbContext db,
        int ownerId,
        string title,
        string description,
        DateTime? deadline,
        int teamNeeded,
        IEnumerable<int> tagIds,
        string? status = null,
        string? eventName = null)
    {
        var ids = tagIds.Distinct().ToList();
        var tags = db.Tags.Where(t => ids.Contains(t.Id)).ToList();

        if (tags.Count != ids.Count)
            throw new InvalidOperationException("Не все теги найдены.");

        return CreateQuestionnaireWithTags(db, ownerId, title, description, deadline, teamNeeded, tags, status, eventName);
    }

    public static Questionnaire CreateQuestionnaireByTagNames(
        AppDbContext db,
        int ownerId,
        string title,
        string description,
        DateTime? deadline,
        int teamNeeded,
        IEnumerable<string> tagNames,
        string? status = null,
        string? eventName = null)
    {
        var tags = GetOrCreateTags(db, tagNames);
        return CreateQuestionnaireWithTags(db, ownerId, title, description, deadline, teamNeeded, tags, status, eventName);
    }

    public static List<Tag> GetOrCreateTags(AppDbContext db, IEnumerable<string> names)
    {
        var cleaned = names
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Select(n => n.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (cleaned.Count == 0)
            throw new InvalidOperationException("Нужен хотя бы один тег.");

        foreach (var name in cleaned)
        {
            if (name.Length > 50)
                throw new InvalidOperationException($"Тег «{name}» длиннее 50 символов.");
        }

        var existing = db.Tags
            .Where(t => cleaned.Contains(t.NameTag))
            .ToList();

        var result = new List<Tag>();

        foreach (var name in cleaned)
        {
            var tag = existing.FirstOrDefault(t => string.Equals(t.NameTag, name, StringComparison.OrdinalIgnoreCase));

            if (tag is null)
            {
                tag = new Tag { NameTag = name };
                db.Tags.Add(tag);
                existing.Add(tag);
            }

            result.Add(tag);
        }

        return result;
    }

    public static Questionnaire CreateQuestionnaireWithTags(
        AppDbContext db,
        int ownerId,
        string title,
        string description,
        DateTime? deadline,
        int teamNeeded,
        IEnumerable<Tag> tags,
        string? status = null,
        string? eventName = null)
    {
        var owner = db.Users.Find(ownerId)
            ?? throw new InvalidOperationException($"Пользователь {ownerId} не найден.");

        var uniqueTags = tags
            .Where(t => !string.IsNullOrWhiteSpace(t.NameTag))
            .GroupBy(t => t.NameTag.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .ToList();

        var questionnaire = new Questionnaire
        {
            Owner = owner,
            Title = title,
            Description = description,
            Status = status ?? "open",
            TeamNeeded = teamNeeded,
            TeamFilled = 1, // владелец
            Deadline = deadline,
            CreatedAt = DateTime.UtcNow
        };

        foreach (var tag in uniqueTags)
            questionnaire.QuestionnaireTags.Add(new QuestionnaireTag { Questionnaire = questionnaire, Tag = tag });

        // общий чат группы (Type = "group")
        var group = new Group
        {
            Questionnaire = questionnaire,
            Type = "group",
            Title = title,
            CreatedAt = DateTime.UtcNow,
            IsOnline = true,
            IsDeleted = false,
            IsHidden = false
        };

        group.Members.Add(new GroupMember { Group = group, User = owner, Role = true });

        questionnaire.Groups.Add(group);
        db.Questionnaires.Add(questionnaire);
        db.SaveChanges();

        return questionnaire;
    }

    public static GroupMember AddMember(AppDbContext db, int groupId, int userId, bool role = false)
    {
        var group = db.Groups.Include(g => g.Members).FirstOrDefault(g => g.Id == groupId)
            ?? throw new InvalidOperationException($"Группа {groupId} не найдена.");

        var user = db.Users.Find(userId)
            ?? throw new InvalidOperationException($"Пользователь {userId} не найден.");

        if (group.Members.Any(m => m.UserId == userId))
            throw new InvalidOperationException("Пользователь уже состоит в группе.");

        var member = new GroupMember { Group = group, User = user, Role = role };
        group.Members.Add(member);
        db.SaveChanges();

        return member;
    }

    public static Group CreatePersonalGroup(AppDbContext db, int questionnaireId, int ownerId, int otherUserId)
    {
        if (ownerId == otherUserId)
            throw new InvalidOperationException("Личный чат должен быть с другим пользователем.");

        var questionnaire = db.Questionnaires.Find(questionnaireId)
            ?? throw new InvalidOperationException($"Анкета {questionnaireId} не найдена.");

        var owner = db.Users.Find(ownerId)
            ?? throw new InvalidOperationException($"Пользователь {ownerId} не найден.");

        var other = db.Users.Find(otherUserId)
            ?? throw new InvalidOperationException($"Пользователь {otherUserId} не найден.");

        var group = new Group
        {
            Questionnaire = questionnaire,
            Type = "personal",
            Title = $"{other.LastName} {other.FirstName}",
            CreatedAt = DateTime.UtcNow,
            IsOnline = true,
            IsDeleted = false,
            IsHidden = false
        };

        group.Members.Add(new GroupMember { Group = group, User = owner, Role = true });
        group.Members.Add(new GroupMember { Group = group, User = other, Role = false });

        db.Groups.Add(group);
        db.SaveChanges();

        return group;
    }

    public static Response AcceptResponse(AppDbContext db, int responseId, int ownerId)
    {
        var response = db.Responses
            .Include(r => r.Questionnaire)
            .Include(r => r.Candidate)
            .FirstOrDefault(r => r.Id == responseId)
            ?? throw new InvalidOperationException($"Отклик {responseId} не найден.");

        if (response.Questionnaire.OwnerId != ownerId)
            throw new InvalidOperationException("Принимать отклик может только владелец анкеты.");

        if (response.Status == "accepted")
            return response;

        response.Status = "accepted";
        response.DecidedAt = DateTime.UtcNow;

        // 1. кандидат в группу анкеты
        var mainGroup = db.Groups
            .Include(g => g.Members)
            .FirstOrDefault(g => g.QuestionnaireId == response.QuestionnaireId && g.Type == "group")
            ?? throw new InvalidOperationException("У анкеты нет общей группы.");

        if (mainGroup.Members.All(m => m.UserId != response.CandidateId))
            mainGroup.Members.Add(new GroupMember { Group = mainGroup, User = response.Candidate, Role = false });

        // 2. личный чат
        var personal = CreatePersonalGroup(db, response.QuestionnaireId, ownerId, response.CandidateId);
        response.PersonalGroup = personal;
        response.GroupId = personal.Id;

        // 3. team_filled
        response.Questionnaire.TeamFilled++;

        db.SaveChanges();
        return response;
    }

    public static Message SendMessage(AppDbContext db, int groupId, int senderId, string text)
    {
        var group = db.Groups.Find(groupId)
            ?? throw new InvalidOperationException($"Группа {groupId} не найдена.");

        var sender = db.Users.Find(senderId)
            ?? throw new InvalidOperationException($"Пользователь {senderId} не найден.");

        var message = new Message
        {
            Group = group,
            Sender = sender,
            Text = text,
            SentAt = DateTime.UtcNow
        };

        group.Messages.Add(message);
        db.SaveChanges();

        group.LastMessageId = message.Id;
        db.SaveChanges();

        return message;
    }

    public static List<Questionnaire> GetQuestionnairesForUser(AppDbContext db, int userId)
    {
        var userTagIds = db.UserTags
            .Where(ut => ut.UserId == userId)
            .Select(ut => ut.TagId);

        return db.Questionnaires
            .Include(q => q.Owner)
            .Where(q => q.QuestionnaireTags.Any(qt => userTagIds.Contains(qt.TagId)))
            .OrderBy(q => q.Id)
            .ToList();
    }

    public static Questionnaire RunDemo(AppDbContext db)
    {
        const string title = "Демо-анкета: команда для хакатона";

        var existing = db.Questionnaires.FirstOrDefault(q => q.Title == title);
        if (existing is not null)
            return existing;

        var owner = db.Users.First(u => u.UserJournalId == 1001);
        var member = db.Users.First(u => u.UserJournalId == 1002);

        var questionnaire = CreateQuestionnaireByTagNames(
            db,
            owner.Id,
            title,
            "Демо-сценарий: владелец создал анкету, второй пользователь откликнулся, отклик приняли.",
            new DateTime(2027, 6, 1),
            2,
            new[] { "C#", "MySQL" },
            "open",
            "Демо-хакатон");

        var mainGroup = db.Groups
            .Include(g => g.Members)
            .First(g => g.QuestionnaireId == questionnaire.Id && g.Type == "group");

        if (mainGroup.Members.All(m => m.UserId != member.Id))
            AddMember(db, mainGroup.Id, member.Id);

        // отклик + принятие (создаёт личный чат)
        var response = new Response
        {
            Questionnaire = questionnaire,
            Candidate = member,
            Status = "pending",
            CreatedAt = DateTime.UtcNow
        };
        db.Responses.Add(response);
        db.SaveChanges();

        AcceptResponse(db, response.Id, owner.Id);

        SendMessage(db, mainGroup.Id, owner.Id, "Привет! Добро пожаловать в проект.");
        SendMessage(db, mainGroup.Id, member.Id, "Спасибо, готов работать.");

        return questionnaire;
    }
}