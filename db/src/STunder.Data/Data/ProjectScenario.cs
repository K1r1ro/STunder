using Microsoft.EntityFrameworkCore;
using STunder.Data.Models;

namespace STunder.Data.Data;

public static class ProjectScenario
{
    public static Project CreateProject(
        AppDbContext db,
        int ownerId,
        string title,
        string description,
        DateTime deadline,
        IEnumerable<int> tagIds,
        string? eventName = null)
    {
        var ids = tagIds.Distinct().ToList();
        var tags = db.Tags.Where(t => ids.Contains(t.Id)).ToList();

        if (tags.Count != ids.Count)
        {
            throw new InvalidOperationException("Не все теги найдены.");
        }

        return CreateProjectWithTags(db, ownerId, title, description, deadline, tags, eventName);
    }

    public static Project CreateProjectByTagNames(
        AppDbContext db,
        int ownerId,
        string title,
        string description,
        DateTime deadline,
        IEnumerable<string> tagNames,
        string? eventName = null)
    {
        var tags = GetOrCreateTags(db, tagNames);
        return CreateProjectWithTags(db, ownerId, title, description, deadline, tags, eventName);
    }

    public static List<Tag> GetOrCreateTags(AppDbContext db, IEnumerable<string> names)
    {
        var cleaned = names
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Select(n => n.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (cleaned.Count == 0)
        {
            throw new InvalidOperationException("Нужен хотя бы один тег.");
        }

        foreach (var name in cleaned)
        {
            if (name.Length > 50)
            {
                throw new InvalidOperationException($"Тег «{name}» длиннее 50 символов.");
            }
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

    public static Project CreateProjectWithTags(
        AppDbContext db,
        int ownerId,
        string title,
        string description,
        DateTime deadline,
        IEnumerable<Tag> tags,
        string? eventName = null)
    {
        var owner = db.Users.Find(ownerId)
            ?? throw new InvalidOperationException($"Пользователь {ownerId} не найден.");

        var uniqueTags = tags
            .Where(t => !string.IsNullOrWhiteSpace(t.NameTag))
            .GroupBy(t => t.NameTag.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .ToList();

        var project = new Project
        {
            Owner = owner,
            Title = title,
            Description = description,
            Deadline = deadline,
            Event = eventName
        };

        foreach (var tag in uniqueTags)
        {
            project.ProjectTags.Add(new ProjectTag { Project = project, Tag = tag });
        }

        var group = new Group
        {
            Project = project,
            IsOnline = true,
            IsDeleted = false,
            IsHidden = false,
            IsPersonal = false
        };

        var chat = new Chat
        {
            Group = group,
            Title = title,
            CreatedDate = DateTime.UtcNow,
            IsDeleted = false
        };

        group.Chat = chat;
        group.Members.Add(new GroupMember { Group = group, User = owner, Role = true });


        project.Groups.Add(group);
        db.Projects.Add(project);
        db.SaveChanges();

        return project;
    }

    public static GroupMember AddMember(AppDbContext db, int groupId, int userId, bool role = false)
    {
        var group = db.Groups.Include(g => g.Members).FirstOrDefault(g => g.Id == groupId)
            ?? throw new InvalidOperationException($"Группа {groupId} не найдена.");

        var user = db.Users.Find(userId)
            ?? throw new InvalidOperationException($"Пользователь {userId} не найден.");

        if (group.Members.Any(m => m.UserId == userId))
        {
            throw new InvalidOperationException("Пользователь уже состоит в группе.");
        }

        var member = new GroupMember { Group = group, User = user, Role = role };
        group.Members.Add(member);
        db.SaveChanges();

        return member;
    }

    public static Chat CreatePersonalChat(AppDbContext db, int projectId, int ownerId, int otherUserId)
    {
        if (ownerId == otherUserId)
        {
            throw new InvalidOperationException("Личный чат должен быть с другим пользователем.");
        }

        var project = db.Projects.Find(projectId)
            ?? throw new InvalidOperationException($"Проект {projectId} не найден.");

        var owner = db.Users.Find(ownerId)
            ?? throw new InvalidOperationException($"Пользователь {ownerId} не найден.");

        var other = db.Users.Find(otherUserId)
            ?? throw new InvalidOperationException($"Пользователь {otherUserId} не найден.");

        var group = new Group
        {
            Project = project,
            IsOnline = true,
            IsDeleted = false,
            IsHidden = false,
            IsPersonal = true
        };

        var chat = new Chat
        {
            Group = group,
            Title = $"{other.LastName} {other.FirstName}",
            CreatedDate = DateTime.UtcNow,
            IsDeleted = false
        };

        group.Chat = chat;
        group.Members.Add(new GroupMember { Group = group, User = owner, Role = true });
        group.Members.Add(new GroupMember { Group = group, User = other, Role = false });

        db.Groups.Add(group);
        db.SaveChanges();

        return chat;
    }

    public static Message SendMessage(AppDbContext db, int chatId, int senderId, string text)
    {
        var chat = db.Chats.Find(chatId)
            ?? throw new InvalidOperationException($"Чат {chatId} не найден.");

        var sender = db.Users.Find(senderId)
            ?? throw new InvalidOperationException($"Пользователь {senderId} не найден.");

        var message = new Message
        {
            Chat = chat,
            Sender = sender,
            Text = text,
            SentAt = DateTime.UtcNow
        };

        chat.Messages.Add(message);
        db.SaveChanges();

        chat.LastMessageId = message.Id;
        db.SaveChanges();

        return message;
    }

    public static List<Project> GetProjectsForUser(AppDbContext db, int userId)
    {
        var userTagIds = db.UserTags
            .Where(ut => ut.UserId == userId)
            .Select(ut => ut.TagId);

        return db.Projects
            .Include(p => p.Owner)
            .Where(p => p.ProjectTags.Any(pt => userTagIds.Contains(pt.TagId)))
            .OrderBy(p => p.Id)
            .ToList();
    }

    public static Project RunDemo(AppDbContext db)
    {
        const string title = "Демо-анкета: команда для хакатона";

        var existing = db.Projects.FirstOrDefault(p => p.Title == title);
        if (existing is not null)
        {
            return existing;
        }

        var owner = db.Users.First(u => u.UserJournalId == 1001);
        var member = db.Users.First(u => u.UserJournalId == 1002);
        var project = CreateProjectByTagNames(
            db,
            owner.Id,
            title,
            "Демо-сценарий: владелец создал анкету, второй пользователь откликнулся, отклик приняли.",
            new DateTime(2027, 6, 1),
            new[] { "C#", "MySQL" },
            "Демо-хакатон");

        var group = db.Groups
            .Include(g => g.Chat)
            .First(g => g.ProjectId == project.Id && !g.IsPersonal);

        AddMember(db, group.Id, member.Id); 

        var chat = group.Chat
            ?? throw new InvalidOperationException("У группы проекта нет чата.");

        SendMessage(db, chat.Id, owner.Id, "Привет! Добро пожаловать в проект.");
        SendMessage(db, chat.Id, member.Id, "Спасибо, готов работать.");
        CreatePersonalChat(db, project.Id, owner.Id, member.Id);

        return project;
    }
}