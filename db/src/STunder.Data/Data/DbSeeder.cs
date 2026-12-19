using STunder.Data.Models;

namespace STunder.Data.Data;

public static class DbSeeder
{
    public static void Seed(AppDbContext db)
    {
        if (db.Users.Any())
        {
            return;
        }

        var csharp = new Tag { NameTag = "C#" };
        var aspnet = new Tag { NameTag = "ASP.NET Core" };
        var mysql = new Tag { NameTag = "MySQL" };
        var efcore = new Tag { NameTag = "EF Core" };
        var designer = new Tag { NameTag = "Дизайнер" };
        var programmer = new Tag { NameTag = "Программист" };
        var tester = new Tag { NameTag = "Тестировщик" };
        var analyst = new Tag { NameTag = "Аналитик" };
        var uiux = new Tag { NameTag = "UI/UX" };
        var python = new Tag { NameTag = "Python" };
        var js = new Tag { NameTag = "JavaScript" };
        var react = new Tag { NameTag = "React" };
        var sql = new Tag { NameTag = "SQL" };
        var git = new Tag { NameTag = "Git" };
        var docker = new Tag { NameTag = "Docker" };
        var teacherTag = new Tag { NameTag = "Преподаватель" };

        var tags = new List<Tag>
        {
            csharp, aspnet, mysql, efcore, designer, programmer, tester,
            analyst, uiux, python, js, react, sql, git, docker, teacherTag
        };

        var vetrov = new User
        {
            UserJournalId = 1001,
            RoleUser = false,
            LastName = "Ветров",
            FirstName = "Алексей",
            MiddleName = "Иванович",
            IsOnline = true,
            Group = "ИС-21",
            AvatarUrl = null,
            Cohort = "2024",
            BirthDate = new DateTime(2004, 5, 12),
            Age = 22,
            Gender = true,
            Branch = "Москва",
            Description = "Backend-разработчик"
        };

        var sokolova = new User
        {
            UserJournalId = 1002,
            RoleUser = false,
            LastName = "Соколова",
            FirstName = "Мария",
            MiddleName = "Сергеевна",
            IsOnline = true,
            Group = "ИС-21",
            AvatarUrl = null,
            Cohort = "2024",
            BirthDate = new DateTime(2004, 8, 23),
            Age = 22,
            Gender = false,
            Branch = "Москва",
            Description = "UI/UX и фронтенд"
        };

        var orlov = new User
        {
            UserJournalId = 1003,
            RoleUser = false,
            LastName = "Орлов",
            FirstName = "Дмитрий",
            MiddleName = "Андреевич",
            IsOnline = true,
            Group = "ПИ-22",
            AvatarUrl = null,
            Cohort = "2024",
            BirthDate = new DateTime(2003, 11, 2),
            Age = 23,
            Gender = true,
            Branch = "Москва",
            Description = "Люблю C# и Python"
        };

        var lebedeva = new User
        {
            UserJournalId = 1004,
            RoleUser = false,
            LastName = "Лебедева",
            FirstName = "Анна",
            MiddleName = "Викторовна",
            IsOnline = false,
            Group = "ПИ-22",
            AvatarUrl = null,
            Cohort = "2024",
            BirthDate = new DateTime(2004, 2, 17),
            Age = 22,
            Gender = false,
            Branch = "Москва",
            Description = "Аналитик и тестировщик"
        };

        var gromova = new User
        {
            UserJournalId = 1005,
            RoleUser = true,
            LastName = "Громова",
            FirstName = "Екатерина",
            MiddleName = "Павловна",
            IsOnline = false,
            Group = "PREP",
            AvatarUrl = null,
            Cohort = "2023",
            BirthDate = new DateTime(1985, 6, 30),
            Age = 41,
            Gender = false,
            Branch = "Москва",
            Description = "Преподаватель backend"
        };

        var morozov = new User
        {
            UserJournalId = 1006,
            RoleUser = false,
            LastName = "Морозов",
            FirstName = "Павел",
            MiddleName = "Игоревич",
            IsOnline = true,
            Group = "ИС-23",
            AvatarUrl = null,
            Cohort = "2025",
            BirthDate = new DateTime(2005, 9, 14),
            Age = 21,
            Gender = true,
            Branch = "Москва",
            Description = "Фронтенд и дизайн"
        };

        var belova = new User
        {
            UserJournalId = 1007,
            RoleUser = false,
            LastName = "Белова",
            FirstName = "Ольга",
            MiddleName = "Дмитриевна",
            IsOnline = false,
            Group = "ИС-23",
            AvatarUrl = null,
            Cohort = "2025",
            BirthDate = new DateTime(2005, 12, 5),
            Age = 21,
            Gender = false,
            Branch = "Москва",
            Description = "Тестирование и аналитика"
        };

        var novikov = new User
        {
            UserJournalId = 1008,
            RoleUser = false,
            LastName = "Новиков",
            FirstName = "Сергей",
            MiddleName = "Олегович",
            IsOnline = true,
            Group = "ПИ-21",
            AvatarUrl = null,
            Cohort = "2023",
            BirthDate = new DateTime(2003, 3, 21),
            Age = 23,
            Gender = true,
            Branch = "Москва",
            Description = "Python и инфраструктура"
        };

        var users = new List<User>
        {
            vetrov, sokolova, orlov, lebedeva, gromova, morozov, belova, novikov
        };

        vetrov.UserTags.Add(new UserTag { User = vetrov, Tag = csharp });
        vetrov.UserTags.Add(new UserTag { User = vetrov, Tag = aspnet });
        vetrov.UserTags.Add(new UserTag { User = vetrov, Tag = mysql });
        vetrov.UserTags.Add(new UserTag { User = vetrov, Tag = efcore });

        sokolova.UserTags.Add(new UserTag { User = sokolova, Tag = designer });
        sokolova.UserTags.Add(new UserTag { User = sokolova, Tag = uiux });
        sokolova.UserTags.Add(new UserTag { User = sokolova, Tag = js });
        sokolova.UserTags.Add(new UserTag { User = sokolova, Tag = react });

        orlov.UserTags.Add(new UserTag { User = orlov, Tag = csharp });
        orlov.UserTags.Add(new UserTag { User = orlov, Tag = python });
        orlov.UserTags.Add(new UserTag { User = orlov, Tag = sql });
        orlov.UserTags.Add(new UserTag { User = orlov, Tag = git });

        lebedeva.UserTags.Add(new UserTag { User = lebedeva, Tag = analyst });
        lebedeva.UserTags.Add(new UserTag { User = lebedeva, Tag = sql });
        lebedeva.UserTags.Add(new UserTag { User = lebedeva, Tag = mysql });
        lebedeva.UserTags.Add(new UserTag { User = lebedeva, Tag = tester });

        gromova.UserTags.Add(new UserTag { User = gromova, Tag = csharp });
        gromova.UserTags.Add(new UserTag { User = gromova, Tag = aspnet });
        gromova.UserTags.Add(new UserTag { User = gromova, Tag = efcore });
        gromova.UserTags.Add(new UserTag { User = gromova, Tag = teacherTag });

        morozov.UserTags.Add(new UserTag { User = morozov, Tag = js });
        morozov.UserTags.Add(new UserTag { User = morozov, Tag = react });
        morozov.UserTags.Add(new UserTag { User = morozov, Tag = uiux });

        belova.UserTags.Add(new UserTag { User = belova, Tag = tester });
        belova.UserTags.Add(new UserTag { User = belova, Tag = analyst });
        belova.UserTags.Add(new UserTag { User = belova, Tag = git });

        novikov.UserTags.Add(new UserTag { User = novikov, Tag = python });
        novikov.UserTags.Add(new UserTag { User = novikov, Tag = docker });
        novikov.UserTags.Add(new UserTag { User = novikov, Tag = sql });

        var project1 = new Project
        {
            Owner = vetrov,
            Title = "Платформа для студенческих проектов",
            Description = "Сервис, где студенты находят команду и проекты.",
            ImageUrl = null,
            Code = "ST-001",
            Deadline = new DateTime(2027, 3, 1),
            Event = "Хакатон «Цифровой прорыв» 2026"
        };

        var project2 = new Project
        {
            Owner = sokolova,
            Title = "Мобильный помощник студента",
            Description = "Приложение с расписанием, дедлайнами и заметками.",
            ImageUrl = null,
            Code = "ST-002",
            Deadline = new DateTime(2027, 4, 15),
            Event = null
        };

        var project3 = new Project
        {
            Owner = lebedeva,
            Title = "Аналитика учебных данных",
            Description = "Дашборд по успеваемости и посещаемости.",
            ImageUrl = null,
            Code = "ST-003",
            Deadline = new DateTime(2027, 5, 20),
            Event = "Весенняя конференция"
        };

        var projects = new List<Project> { project1, project2, project3 };

        project1.ProjectTags.Add(new ProjectTag { Project = project1, Tag = programmer });
        project1.ProjectTags.Add(new ProjectTag { Project = project1, Tag = csharp });
        project1.ProjectTags.Add(new ProjectTag { Project = project1, Tag = mysql });
        project1.ProjectTags.Add(new ProjectTag { Project = project1, Tag = aspnet });

        project2.ProjectTags.Add(new ProjectTag { Project = project2, Tag = designer });
        project2.ProjectTags.Add(new ProjectTag { Project = project2, Tag = uiux });
        project2.ProjectTags.Add(new ProjectTag { Project = project2, Tag = js });
        project2.ProjectTags.Add(new ProjectTag { Project = project2, Tag = react });

        project3.ProjectTags.Add(new ProjectTag { Project = project3, Tag = analyst });
        project3.ProjectTags.Add(new ProjectTag { Project = project3, Tag = sql });
        project3.ProjectTags.Add(new ProjectTag { Project = project3, Tag = python });
        project3.ProjectTags.Add(new ProjectTag { Project = project3, Tag = mysql });

        var group1 = new Group
        {
            Project = project1,
            MessageId = null,
            IsOnline = true,
            IsDeleted = false,
            IsHidden = false,
            IsPersonal = false
        };

        var group2 = new Group
        {
            Project = project2,
            MessageId = null,
            IsOnline = true,
            IsDeleted = false,
            IsHidden = false,
            IsPersonal = false
        };

        var group3 = new Group
        {
            Project = project3,
            MessageId = null,
            IsOnline = true,
            IsDeleted = false,
            IsHidden = false,
            IsPersonal = false
        };

        var personal1 = new Group
        {
            Project = project1,
            MessageId = null,
            IsOnline = true,
            IsDeleted = false,
            IsHidden = false,
            IsPersonal = true
        };

        var personal2 = new Group
        {
            Project = project2,
            MessageId = null,
            IsOnline = true,
            IsDeleted = false,
            IsHidden = false,
            IsPersonal = true
        };

        var personal3 = new Group
        {
            Project = project3,
            MessageId = null,
            IsOnline = true,
            IsDeleted = false,
            IsHidden = false,
            IsPersonal = true
        };

        var groups = new List<Group> { group1, group2, group3, personal1, personal2, personal3 };

        group1.Members.Add(new GroupMember { Group = group1, User = vetrov, Role = true });
        group1.Members.Add(new GroupMember { Group = group1, User = orlov, Role = false });
        group1.Members.Add(new GroupMember { Group = group1, User = sokolova, Role = false });

        group2.Members.Add(new GroupMember { Group = group2, User = sokolova, Role = true });
        group2.Members.Add(new GroupMember { Group = group2, User = morozov, Role = false });
        group2.Members.Add(new GroupMember { Group = group2, User = belova, Role = false });

        group3.Members.Add(new GroupMember { Group = group3, User = lebedeva, Role = true });
        group3.Members.Add(new GroupMember { Group = group3, User = novikov, Role = false });
        group3.Members.Add(new GroupMember { Group = group3, User = gromova, Role = false });

        personal1.Members.Add(new GroupMember { Group = personal1, User = vetrov, Role = true });
        personal1.Members.Add(new GroupMember { Group = personal1, User = orlov, Role = false });

        personal2.Members.Add(new GroupMember { Group = personal2, User = sokolova, Role = true });
        personal2.Members.Add(new GroupMember { Group = personal2, User = morozov, Role = false });

        personal3.Members.Add(new GroupMember { Group = personal3, User = lebedeva, Role = true });
        personal3.Members.Add(new GroupMember { Group = personal3, User = novikov, Role = false });

        var chat1 = new Chat
        {
            Group = group1,
            Title = project1.Title,
            CreatedDate = DateTime.UtcNow.AddDays(-20),
            IsDeleted = false,
            LastMessageId = null
        };

        var chat2 = new Chat
        {
            Group = group2,
            Title = project2.Title,
            CreatedDate = DateTime.UtcNow.AddDays(-15),
            IsDeleted = false,
            LastMessageId = null
        };

        var chat3 = new Chat
        {
            Group = group3,
            Title = project3.Title,
            CreatedDate = DateTime.UtcNow.AddDays(-10),
            IsDeleted = false,
            LastMessageId = null
        };

        var personalChat1 = new Chat
        {
            Group = personal1,
            Title = "Орлов Дмитрий",
            CreatedDate = DateTime.UtcNow.AddDays(-8),
            IsDeleted = false,
            LastMessageId = null
        };

        var personalChat2 = new Chat
        {
            Group = personal2,
            Title = "Морозов Павел",
            CreatedDate = DateTime.UtcNow.AddDays(-7),
            IsDeleted = false,
            LastMessageId = null
        };

        var personalChat3 = new Chat
        {
            Group = personal3,
            Title = "Новиков Сергей",
            CreatedDate = DateTime.UtcNow.AddDays(-6),
            IsDeleted = false,
            LastMessageId = null
        };

        group1.Chat = chat1;
        group2.Chat = chat2;
        group3.Chat = chat3;
        personal1.Chat = personalChat1;
        personal2.Chat = personalChat2;
        personal3.Chat = personalChat3;

        chat1.Messages.Add(new Message
        {
            Chat = chat1,
            Sender = vetrov,
            Text = "Привет! Ищем в команду разработчика и дизайнера.",
            SentAt = DateTime.UtcNow.AddDays(-20).AddMinutes(10)
        });
        chat1.Messages.Add(new Message
        {
            Chat = chat1,
            Sender = orlov,
            Text = "Я могу взяться за backend.",
            SentAt = DateTime.UtcNow.AddDays(-20).AddMinutes(25)
        });
        chat1.Messages.Add(new Message
        {
            Chat = chat1,
            Sender = sokolova,
            Text = "Посмотрю дизайн и предложу макет.",
            SentAt = DateTime.UtcNow.AddDays(-20).AddMinutes(40)
        });

        chat2.Messages.Add(new Message
        {
            Chat = chat2,
            Sender = sokolova,
            Text = "Нужен фронтенд и UI для приложения.",
            SentAt = DateTime.UtcNow.AddDays(-15).AddMinutes(5)
        });
        chat2.Messages.Add(new Message
        {
            Chat = chat2,
            Sender = morozov,
            Text = "Могу помочь с React.",
            SentAt = DateTime.UtcNow.AddDays(-15).AddMinutes(20)
        });
        chat2.Messages.Add(new Message
        {
            Chat = chat2,
            Sender = belova,
            Text = "Проверю сценарии и тесты.",
            SentAt = DateTime.UtcNow.AddDays(-15).AddMinutes(35)
        });

        chat3.Messages.Add(new Message
        {
            Chat = chat3,
            Sender = lebedeva,
            Text = "Нужны SQL и Python для аналитики.",
            SentAt = DateTime.UtcNow.AddDays(-10).AddMinutes(5)
        });
        chat3.Messages.Add(new Message
        {
            Chat = chat3,
            Sender = novikov,
            Text = "Готов подключиться.",
            SentAt = DateTime.UtcNow.AddDays(-10).AddMinutes(20)
        });
        chat3.Messages.Add(new Message
        {
            Chat = chat3,
            Sender = gromova,
            Text = "Помогу с данными и проверкой.",
            SentAt = DateTime.UtcNow.AddDays(-10).AddMinutes(35)
        });

        personalChat1.Messages.Add(new Message
        {
            Chat = personalChat1,
            Sender = vetrov,
            Text = "Привет, ты ещё ищешь проект?",
            SentAt = DateTime.UtcNow.AddDays(-8).AddMinutes(5)
        });
        personalChat1.Messages.Add(new Message
        {
            Chat = personalChat1,
            Sender = orlov,
            Text = "Да, интересно, расскажи подробнее.",
            SentAt = DateTime.UtcNow.AddDays(-8).AddMinutes(20)
        });

        personalChat2.Messages.Add(new Message
        {
            Chat = personalChat2,
            Sender = sokolova,
            Text = "Привет! Посмотрела твой профиль.",
            SentAt = DateTime.UtcNow.AddDays(-7).AddMinutes(5)
        });
        personalChat2.Messages.Add(new Message
        {
            Chat = personalChat2,
            Sender = morozov,
            Text = "Спасибо, давай обсудим.",
            SentAt = DateTime.UtcNow.AddDays(-7).AddMinutes(20)
        });

        personalChat3.Messages.Add(new Message
        {
            Chat = personalChat3,
            Sender = lebedeva,
            Text = "Привет! Нужен человек по данным.",
            SentAt = DateTime.UtcNow.AddDays(-6).AddMinutes(5)
        });
        personalChat3.Messages.Add(new Message
        {
            Chat = personalChat3,
            Sender = novikov,
            Text = "Да, давай созвонимся.",
            SentAt = DateTime.UtcNow.AddDays(-6).AddMinutes(20)
        });

        var chats = new List<Chat>
        {
            chat1, chat2, chat3, personalChat1, personalChat2, personalChat3
        };

        db.Tags.AddRange(tags);
        db.Users.AddRange(users);
        db.Projects.AddRange(projects);
        db.Groups.AddRange(groups);
        db.Chats.AddRange(chats);
        db.SaveChanges();

        chat1.LastMessageId = chat1.Messages.OrderBy(x => x.SentAt).Last().Id;
        chat2.LastMessageId = chat2.Messages.OrderBy(x => x.SentAt).Last().Id;
        chat3.LastMessageId = chat3.Messages.OrderBy(x => x.SentAt).Last().Id;
        personalChat1.LastMessageId = personalChat1.Messages.OrderBy(x => x.SentAt).Last().Id;
        personalChat2.LastMessageId = personalChat2.Messages.OrderBy(x => x.SentAt).Last().Id;
        personalChat3.LastMessageId = personalChat3.Messages.OrderBy(x => x.SentAt).Last().Id;

        db.Notifications.AddRange(
            new Notification
            {
                User = orlov,
                Type = true,
                Payload = "{\"kind\":\"invite\",\"projectId\":1,\"text\":\"Вас пригласили в проект\"}"
            },
            new Notification
            {
                User = vetrov,
                Type = false,
                Payload = "{\"kind\":\"message\",\"chatId\":" + chat1.Id + ",\"text\":\"Новое сообщение\"}"
            },
            new Notification
            {
                User = sokolova,
                Type = true,
                Payload = "{\"kind\":\"invite\",\"projectId\":2,\"text\":\"Вас пригласили в проект\"}"
            }
        );

        db.SaveChanges();
    }
}