using Microsoft.EntityFrameworkCore;
using STunder.Data.Data;
using STunder.Data.Models;
using System.Globalization;////////////////
using System.Security.Claims;
using STunder.Shared;

namespace STunder.Server.Endpoints;

internal static class AuthEndpoints
{
    private const int MaxProfileDescriptionLength = 500; // Users.description
    private const int MaxTagLength = 50;                  // Tags.name_tag

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {   
        app.MapPost("/api/auth/login", async (LoginRequest request, JournalClient journal, JwtIssuer jwt, AppDbContext db, CancellationToken ct) =>//регистрация
        {
            if (string.IsNullOrWhiteSpace(request.Login) || string.IsNullOrWhiteSpace(request.Password)) // проверка пустых полей
                return Results.BadRequest(new { error = "Введите логин и пароль" });

            try
            {
                var session = await journal.LoginAsync(request.Login, request.Password, ct); /// вошли в журнал, получили JournalLogin
                var info = await journal.GetUserInfoAsync(session.AccessToken, ct); // с этим токеном получаем профиль

                var (last, first, middle) = PersonName.SplitFullName(info.FullName); //Разбор ФИО

                var profile = new UserProfileDto( /// Сборка профиля 
                    JournalId: info.StudentId,
                    LastName: last,
                    FirstName: first,
                    MiddleName: middle,
                    Gender: info.Gender,
                    Age: info.Age,
                    BirthDate: info.Birthday,
                    Group: info.GroupName,
                    Cohort: info.StreamName,
                    Branch: session.CityData?.Prefix,
                    AvatarUrl: info.Photo,
                    Description: null,          // «О себе» живёт только в БД
                    Tags: Array.Empty<string>()); // навыки живут только в БД
                
                var user = await db.Users.FirstOrDefaultAsync(u => u.UserJournalId == profile.JournalId, ct); // ищем пользователя в бд
                
                if (user is null) // Если пользователя нет --- создаем 
                {
                    user = new User
                    {
                        UserJournalId = profile.JournalId,
                        LastName = profile.LastName,
                        FirstName = profile.FirstName,
                        MiddleName = profile.MiddleName,
                        Group = profile.Group ?? "",
                        Cohort = profile.Cohort ?? "",
                        Branch = profile.Branch ?? ""
                    };
                    db.Users.Add(user); 
                }
                 else // Если же  пользователь уже есть  --- обновляем
                {
                    user.LastName = profile.LastName;
                    user.FirstName = profile.FirstName;
                    user.MiddleName = profile.MiddleName;
                    if (profile.Group is not null) user.Group = profile.Group;
                    if (profile.Cohort is not null) user.Cohort = profile.Cohort;
                    if (profile.Branch is not null) user.Branch = profile.Branch;
                }
                // Общие поля — для обоих случаев
                user.Gender = profile.Gender;
                user.Age = profile.Age ?? user.Age;
                user.BirthDate = profile.BirthDate?.ToDateTime(TimeOnly.MinValue);
                user.AvatarUrl = profile.AvatarUrl;
                user.IsOnline = true;

                await db.SaveChangesAsync(ct); // сохроняем в бд 

                // Ответ клиенту собираем из БД: к журнальным полям добавляются данные приложения
                // («О себе» и навыки), которых в журнале нет.
                var tags = await db.UserTags
                    .Where(ut => ut.UserId == user.Id)
                    .Select(ut => ut.Tag.NameTag)
                    .ToListAsync(ct);

                var dbProfile = new UserProfileDto(
                    JournalId: user.UserJournalId,
                    LastName: user.LastName,
                    FirstName: user.FirstName,
                    MiddleName: user.MiddleName,
                    Gender: user.Gender,
                    Age: user.Age,
                    BirthDate: user.BirthDate is { } birth ? DateOnly.FromDateTime(birth) : null,
                    Group: user.Group,
                    Cohort: user.Cohort,
                    Branch: user.Branch,
                    AvatarUrl: user.AvatarUrl,
                    Description: user.Description,
                    Tags: tags);

                var token = jwt.Issue(dbProfile, DateTime.UtcNow);
                return Results.Ok(new LoginResponse(token, dbProfile));
            }
            catch (JournalCredentialsException) // неверный пароль или логин
            {
                return Results.Json(new { error = "Неверный логин или пароль журнала" },
                    statusCode: StatusCodes.Status401Unauthorized);
            }
        });
      
        app.MapPost("/api/auth/logout", async (ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
        {
            var journalId = long.TryParse(principal.FindFirstValue("sub"), out var id) ? id : 0;

            var user = await db.Users.FirstOrDefaultAsync(u => u.UserJournalId == journalId, ct);
            if (user is null)
                return Results.NoContent();

            user.IsOnline = false;
            await db.SaveChangesAsync(ct);

            return Results.NoContent();
        }).RequireAuthorization();


        
        app.MapGet("/api/me", async (ClaimsPrincipal user, AppDbContext db, CancellationToken ct) => // регистрирует эндпоинт: GET /api/me.
        {
            var journalId = long.TryParse(user.FindFirstValue("sub"), out var id) ? id : 0;

            var dbUser = await db.Users.AsNoTracking()
                .FirstOrDefaultAsync(u => u.UserJournalId == journalId, ct);

            if (dbUser is null)
                return Results.NotFound();

            var tags = await db.UserTags
                .AsNoTracking()
                .Where(ut => ut.UserId == dbUser.Id)
                .Select(ut => ut.Tag.NameTag)
                .ToListAsync(ct);

            var profile = new UserProfileDto( // Собираем профиль из полей бд
                JournalId: dbUser.UserJournalId,
                LastName: dbUser.LastName,
                FirstName: dbUser.FirstName,
                MiddleName: dbUser.MiddleName,
                Gender: dbUser.Gender,
                Age: dbUser.Age,
                BirthDate: dbUser.BirthDate is { } birth ? DateOnly.FromDateTime(birth) : null,
                Group: dbUser.Group,
                Cohort: dbUser.Cohort,
                Branch: dbUser.Branch,
                AvatarUrl: dbUser.AvatarUrl,
                Description: dbUser.Description,
                Tags: tags);

            return Results.Ok(profile);
        }).RequireAuthorization();

        // PUT /api/me — редактирование «О себе» и навыков текущего пользователя.
        app.MapPut("/api/me", async (
            UpdateProfileRequest request,
            ClaimsPrincipal principal,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var journalId = long.TryParse(principal.FindFirstValue("sub"), out var id) ? id : 0;

            // Без AsNoTracking — пользователя нужно изменить и сохранить.
            var dbUser = await db.Users
                .FirstOrDefaultAsync(u => u.UserJournalId == journalId, ct);

            if (dbUser is null)
                return Results.Unauthorized();

            // «О себе»: обрезаем пробелы, пустое превращаем в null.
            var description = string.IsNullOrWhiteSpace(request.Description)
                ? null
                : request.Description.Trim();

            if (description is not null && description.Length > MaxProfileDescriptionLength)
                return Results.BadRequest(new { error = $"Описание не должно быть длиннее {MaxProfileDescriptionLength} символов" });

            // Навыки: чистим от пустых, убираем дубли, проверяем длину.
            var tagNames = (request.Tags ?? Array.Empty<string>())
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Select(t => t.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (tagNames.Any(t => t.Length > MaxTagLength))
                return Results.BadRequest(new { error = $"Название навыка не должно быть длиннее {MaxTagLength} символов" });

            dbUser.Description = description;

            // Находим существующие теги или создаём новые (как при создании анкеты).
            var desiredTags = tagNames.Count == 0
                ? new List<Tag>()
                : QuestionnaireScenario.GetOrCreateTags(db, tagNames)
                    .GroupBy(t => t.NameTag, StringComparer.OrdinalIgnoreCase)
                    .Select(g => g.First())
                    .ToList();

            var existingLinks = await db.UserTags
                .Where(ut => ut.UserId == dbUser.Id)
                .ToListAsync(ct);

            var desiredIds = desiredTags.Where(t => t.Id != 0).Select(t => t.Id).ToHashSet();

            // Убираем связи с навыками, которых больше нет в профиле.
            foreach (var link in existingLinks.Where(ut => !desiredIds.Contains(ut.TagId)).ToList())
                db.UserTags.Remove(link);

            // Добавляем недостающие связи (у новых Tag Id ещё 0).
            var existingIds = existingLinks
                .Where(ut => desiredIds.Contains(ut.TagId))
                .Select(ut => ut.TagId)
                .ToHashSet();

            foreach (var tag in desiredTags)
            {
                if (tag.Id != 0 && existingIds.Contains(tag.Id))
                    continue;

                db.UserTags.Add(new UserTag
                {
                    User = dbUser,
                    Tag = tag
                });
            }

            await db.SaveChangesAsync(ct);

            var profile = new UserProfileDto(
                JournalId: dbUser.UserJournalId,
                LastName: dbUser.LastName,
                FirstName: dbUser.FirstName,
                MiddleName: dbUser.MiddleName,
                Gender: dbUser.Gender,
                Age: dbUser.Age,
                BirthDate: dbUser.BirthDate is { } birth ? DateOnly.FromDateTime(birth) : null,
                Group: dbUser.Group,
                Cohort: dbUser.Cohort,
                Branch: dbUser.Branch,
                AvatarUrl: dbUser.AvatarUrl,
                Description: dbUser.Description,
                Tags: desiredTags.Select(t => t.NameTag).ToList());

            return Results.Ok(profile);
        }).RequireAuthorization();

        return app;
    }
}