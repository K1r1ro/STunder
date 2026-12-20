using STunder.Data.Models;

namespace STunder.Data.Data;

public static class DbSeeder
{
    public static void Seed(AppDbContext db)
    {
        if (db.Users.Any())
            return;

        //  Теги 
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

        //  Пользователи 
        var vetrov = new User
        {
            UserJournalId = 1001,
            RoleUser = false,
            LastName = "Ветров",
            FirstName = "Алексей",
            MiddleName = "Иванович",
            IsOnline = true,
            Group = "9/3-РПО-24/1",
            Cohort = "2024",
            BirthDate = new DateTime(2004, 5, 12),
            Age = 22,
            Gender = 1,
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
            Group = "9/3-КГиД-24/1",
            Cohort = "2024",
            BirthDate = new DateTime(2004, 8, 23),
            Age = 22,
            Gender = 0,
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
            Group = "9/3-РПО-24/1",
            Cohort = "2024",
            BirthDate = new DateTime(2003, 11, 2),
            Age = 23,
            Gender = 1,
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
            Group = "9/3-КГиД-24/1",
            Cohort = "2024",
            BirthDate = new DateTime(2004, 2, 17),
            Age = 21,
            Gender = 0,
            Branch = "Москва",
            Description = "Дизайнер"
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
            Cohort = "2023",
            BirthDate = new DateTime(1985, 6, 30),
            Age = 41,
            Gender = 0,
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
            Group = "9/3-КГиД-24/1",
            Cohort = "2025",
            BirthDate = new DateTime(2005, 9, 14),
            Age = 21,
            Gender = 1,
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
            Group = "9/3-РПО-23/1",
            Cohort = "2025",
            BirthDate = new DateTime(2005, 12, 5),
            Age = 21,
            Gender = 0,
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
            Group = "9/3-РПО-23/1",
            Cohort = "2023",
            BirthDate = new DateTime(2003, 3, 21),
            Age = 23,
            Gender = 1,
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

        //  Анкеты 
        var q1 = new Questionnaire
        {
            Owner = vetrov,
            Title = "Платформа для студенческих проектов",
            Description = "Сервис, где студенты находят команду и проекты.",
            Status = "open",
            TeamNeeded = 3,
            TeamFilled = 1,
            Deadline = new DateTime(2027, 3, 1),
            CreatedAt = DateTime.UtcNow.AddDays(-20)
        };
        q1.QuestionnaireTags.Add(new QuestionnaireTag { Questionnaire = q1, Tag = programmer });
        q1.QuestionnaireTags.Add(new QuestionnaireTag { Questionnaire = q1, Tag = csharp });
        q1.QuestionnaireTags.Add(new QuestionnaireTag { Questionnaire = q1, Tag = mysql });
        q1.QuestionnaireTags.Add(new QuestionnaireTag { Questionnaire = q1, Tag = aspnet });

        var q2 = new Questionnaire
        {
            Owner = sokolova,
            Title = "Мобильный помощник студента",
            Description = "Приложение с расписанием, дедлайнами и заметками.",
            Status = "open",
            TeamNeeded = 2,
            TeamFilled = 1,
            Deadline = new DateTime(2027, 4, 15),
            CreatedAt = DateTime.UtcNow.AddDays(-15)
        };
        q2.QuestionnaireTags.Add(new QuestionnaireTag { Questionnaire = q2, Tag = designer });
        q2.QuestionnaireTags.Add(new QuestionnaireTag { Questionnaire = q2, Tag = uiux });
        q2.QuestionnaireTags.Add(new QuestionnaireTag { Questionnaire = q2, Tag = js });
        q2.QuestionnaireTags.Add(new QuestionnaireTag { Questionnaire = q2, Tag = react });

        var q3 = new Questionnaire
        {
            Owner = lebedeva,
            Title = "Аналитика учебных данных",
            Description = "Дашборд по успеваемости и посещаемости.",
            Status = "open",
            TeamNeeded = 2,
            TeamFilled = 1,
            Deadline = new DateTime(2027, 5, 20),
            CreatedAt = DateTime.UtcNow.AddDays(-10)
        };
        q3.QuestionnaireTags.Add(new QuestionnaireTag { Questionnaire = q3, Tag = analyst });
        q3.QuestionnaireTags.Add(new QuestionnaireTag { Questionnaire = q3, Tag = sql });
        q3.QuestionnaireTags.Add(new QuestionnaireTag { Questionnaire = q3, Tag = python });
        q3.QuestionnaireTags.Add(new QuestionnaireTag { Questionnaire = q3, Tag = mysql });

        var questionnaires = new List<Questionnaire> { q1, q2, q3 };
        db.Questionnaires.AddRange(questionnaires);

        //  Общие группы (чаты анкет) 
        var group1 = new Group
        {
            Questionnaire = q1,
            Type = "group",
            Title = q1.Title,
            CreatedAt = DateTime.UtcNow.AddDays(-20),
            IsOnline = true,
            IsDeleted = false,
            IsHidden = false
        };
        var group2 = new Group
        {
            Questionnaire = q2,
            Type = "group",
            Title = q2.Title,
            CreatedAt = DateTime.UtcNow.AddDays(-15),
            IsOnline = true,
            IsDeleted = false,
            IsHidden = false
        };
        var group3 = new Group
        {
            Questionnaire = q3,
            Type = "group",
            Title = q3.Title,
            CreatedAt = DateTime.UtcNow.AddDays(-10),
            IsOnline = true,
            IsDeleted = false,
            IsHidden = false
        };

        group1.Members.Add(new GroupMember { Group = group1, User = vetrov, Role = true });
        group1.Members.Add(new GroupMember { Group = group1, User = orlov, Role = false });
        group1.Members.Add(new GroupMember { Group = group1, User = sokolova, Role = false });

        group2.Members.Add(new GroupMember { Group = group2, User = sokolova, Role = true });
        group2.Members.Add(new GroupMember { Group = group2, User = morozov, Role = false });
        group2.Members.Add(new GroupMember { Group = group2, User = belova, Role = false });

        group3.Members.Add(new GroupMember { Group = group3, User = lebedeva, Role = true });
        group3.Members.Add(new GroupMember { Group = group3, User = novikov, Role = false });
        group3.Members.Add(new GroupMember { Group = group3, User = gromova, Role = false });

        db.Groups.AddRange(group1, group2, group3);

        //  Сообщения в общих чатах 
        group1.Messages.Add(new Message
        {
            Group = group1,
            Sender = vetrov,
            Text = "Привет! Ищем в команду разработчика и дизайнера.",
            SentAt = DateTime.UtcNow.AddDays(-20).AddMinutes(10)
        });
        group1.Messages.Add(new Message
        {
            Group = group1,
            Sender = orlov,
            Text = "Я могу взяться за backend.",
            SentAt = DateTime.UtcNow.AddDays(-20).AddMinutes(25)
        });
        group1.Messages.Add(new Message
        {
            Group = group1,
            Sender = sokolova,
            Text = "Посмотрю дизайн и предложу макет.",
            SentAt = DateTime.UtcNow.AddDays(-20).AddMinutes(40)
        });

        group2.Messages.Add(new Message
        {
            Group = group2,
            Sender = sokolova,
            Text = "Нужен фронтенд и UI для приложения.",
            SentAt = DateTime.UtcNow.AddDays(-15).AddMinutes(5)
        });
        group2.Messages.Add(new Message
        {
            Group = group2,
            Sender = morozov,
            Text = "Могу помочь с React.",
            SentAt = DateTime.UtcNow.AddDays(-15).AddMinutes(20)
        });
        group2.Messages.Add(new Message
        {
            Group = group2,
            Sender = belova,
            Text = "Проверю сценарии и тесты.",
            SentAt = DateTime.UtcNow.AddDays(-15).AddMinutes(35)
        });

        group3.Messages.Add(new Message
        {
            Group = group3,
            Sender = lebedeva,
            Text = "Нужны SQL и Python для аналитики.",
            SentAt = DateTime.UtcNow.AddDays(-10).AddMinutes(5)
        });
        group3.Messages.Add(new Message
        {
            Group = group3,
            Sender = novikov,
            Text = "Готов подключиться.",
            SentAt = DateTime.UtcNow.AddDays(-10).AddMinutes(20)
        });
        group3.Messages.Add(new Message
        {
            Group = group3,
            Sender = gromova,
            Text = "Помогу с данными и проверкой.",
            SentAt = DateTime.UtcNow.AddDays(-10).AddMinutes(35)
        });

        db.SaveChanges();


        group1.LastMessageId = group1.Messages.OrderBy(m => m.SentAt).Last().Id;
        group2.LastMessageId = group2.Messages.OrderBy(m => m.SentAt).Last().Id;
        group3.LastMessageId = group3.Messages.OrderBy(m => m.SentAt).Last().Id;

        //  Отклики и личные чаты (вариант Б: Group.Type = personal) 
        var personal1 = new Group
        {
            Questionnaire = q1,
            Type = "personal",
            Title = "Орлов Дмитрий",
            CreatedAt = DateTime.UtcNow.AddDays(-8),
            IsOnline = true,
            IsDeleted = false,
            IsHidden = false
        };
        personal1.Members.Add(new GroupMember { Group = personal1, User = vetrov, Role = true });
        personal1.Members.Add(new GroupMember { Group = personal1, User = orlov, Role = false });
        personal1.Messages.Add(new Message
        {
            Group = personal1,
            Sender = vetrov,
            Text = "Привет, ты ещё ищешь проект?",
            SentAt = DateTime.UtcNow.AddDays(-8).AddMinutes(5)
        });
        personal1.Messages.Add(new Message
        {
            Group = personal1,
            Sender = orlov,
            Text = "Да, интересно, расскажи подробнее.",
            SentAt = DateTime.UtcNow.AddDays(-8).AddMinutes(20)
        });

        var personal2 = new Group
        {
            Questionnaire = q2,
            Type = "personal",
            Title = "Морозов Павел",
            CreatedAt = DateTime.UtcNow.AddDays(-7),
            IsOnline = true,
            IsDeleted = false,
            IsHidden = false
        };
        personal2.Members.Add(new GroupMember { Group = personal2, User = sokolova, Role = true });
        personal2.Members.Add(new GroupMember { Group = personal2, User = morozov, Role = false });
        personal2.Messages.Add(new Message
        {
            Group = personal2,
            Sender = sokolova,
            Text = "Привет! Посмотрела твой профиль.",
            SentAt = DateTime.UtcNow.AddDays(-7).AddMinutes(5)
        });
        personal2.Messages.Add(new Message
        {
            Group = personal2,
            Sender = morozov,
            Text = "Спасибо, давай обсудим.",
            SentAt = DateTime.UtcNow.AddDays(-7).AddMinutes(20)
        });

        var personal3 = new Group
        {
            Questionnaire = q3,
            Type = "personal",
            Title = "Новиков Сергей",
            CreatedAt = DateTime.UtcNow.AddDays(-6),
            IsOnline = true,
            IsDeleted = false,
            IsHidden = false
        };
        personal3.Members.Add(new GroupMember { Group = personal3, User = lebedeva, Role = true });
        personal3.Members.Add(new GroupMember { Group = personal3, User = novikov, Role = false });
        personal3.Messages.Add(new Message
        {
            Group = personal3,
            Sender = lebedeva,
            Text = "Привет! Нужен человек по данным.",
            SentAt = DateTime.UtcNow.AddDays(-6).AddMinutes(5)
        });
        personal3.Messages.Add(new Message
        {
            Group = personal3,
            Sender = novikov,
            Text = "Да, давай созвонимся.",
            SentAt = DateTime.UtcNow.AddDays(-6).AddMinutes(20)
        });

        db.Groups.AddRange(personal1, personal2, personal3);
        db.SaveChanges();

        personal1.LastMessageId = personal1.Messages.OrderBy(m => m.SentAt).Last().Id;
        personal2.LastMessageId = personal2.Messages.OrderBy(m => m.SentAt).Last().Id;
        personal3.LastMessageId = personal3.Messages.OrderBy(m => m.SentAt).Last().Id;

        var r1 = new Response
        {
            Questionnaire = q1,
            Candidate = orlov,
            Status = "accepted",
            CreatedAt = DateTime.UtcNow.AddDays(-8),
            DecidedAt = DateTime.UtcNow.AddDays(-7),
            PersonalGroup = personal1
        };
        var r2 = new Response
        {
            Questionnaire = q2,
            Candidate = morozov,
            Status = "accepted",
            CreatedAt = DateTime.UtcNow.AddDays(-7),
            DecidedAt = DateTime.UtcNow.AddDays(-6),
            PersonalGroup = personal2
        };
        var r3 = new Response
        {
            Questionnaire = q3,
            Candidate = novikov,
            Status = "accepted",
            CreatedAt = DateTime.UtcNow.AddDays(-6),
            DecidedAt = DateTime.UtcNow.AddDays(-5),
            PersonalGroup = personal3
        };

        db.Responses.AddRange(r1, r2, r3);
        db.SaveChanges();

        //  Уведомления 
        db.Notifications.AddRange(
            new Notification
            {
                User = orlov,
                Type = true,
                Payload = "{\"kind\":\"invite\",\"questionnaireId\":1,\"text\":\"Вас пригласили в проект\"}"
            },
            new Notification
            {
                User = vetrov,
                Type = false,
                Payload = "{\"kind\":\"message\",\"groupId\":" + group1.Id + ",\"text\":\"Новое сообщение\"}"
            },
            new Notification
            {
                User = sokolova,
                Type = true,
                Payload = "{\"kind\":\"invite\",\"questionnaireId\":2,\"text\":\"Вас пригласили в проект\"}"
            }
        );
        db.SaveChanges();
    }
}