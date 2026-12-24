using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using STunder.Data.Data;
using STunder.Data.Models;
using STunder.Shared;

namespace STunder.Server.Endpoints;

internal static class ResponsesEndpoints
{
    public static IEndpointRouteBuilder MapResponsesEndpoints(this IEndpointRouteBuilder app)
    {
        // GET /api/questionnaires/{id}/responses — входящие отклики своей анкеты (только владелец).
        app.MapGet("/api/questionnaires/{id:int}/responses", async (
            int id,
            ClaimsPrincipal principal,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var user = await GetCurrentUserAsync(principal, db, ct);
            if (user is null)
                return Results.Unauthorized();

            var questionnaire = await db.Questionnaires
                .AsNoTracking()
                .Where(q => q.Id == id && q.OwnerId == user.Id && !q.IsDeleted)
                .Select(q => new { q.Id, q.Title })
                .FirstOrDefaultAsync(ct);

            if (questionnaire is null)
                return Results.NotFound(); // анкеты нет, она чужая или удалена

            // "skipped" — это не отклик (кандидат пролистнул), владельцу его не показываем.
            var rows = await db.Responses
                .AsNoTracking()
                .Where(r => r.QuestionnaireId == id && r.Status != "skipped")
                .OrderByDescending(r => r.CreatedAt)
                .ThenByDescending(r => r.Id)
                .Select(r => new
                {
                    r.Id,
                    r.Status,
                    r.CreatedAt,
                    r.DecidedAt,
                    CandidateJournalId = r.Candidate.UserJournalId,
                    r.Candidate.LastName,
                    r.Candidate.FirstName,
                    r.Candidate.AvatarUrl,
                    r.Candidate.Group,
                    r.Candidate.Age,
                    r.Candidate.Description,
                    Tags = r.Candidate.UserTags.Select(ut => ut.Tag.NameTag).ToList()
                })
                .ToListAsync(ct);

            var result = rows
                .Select(r => new ResponseDto(
                    Id: r.Id,
                    QuestionnaireId: id,
                    QuestionnaireTitle: questionnaire.Title,
                    CandidateJournalId: r.CandidateJournalId,
                    CandidateName: FormatName(r.LastName, r.FirstName),
                    AvatarUrl: r.AvatarUrl,
                    Group: r.Group,
                    Age: r.Age,
                    Description: r.Description,
                    Tags: r.Tags,
                    Status: r.Status,
                    CreatedAt: ToUtc(r.CreatedAt),
                    DecidedAt: ToUtc(r.DecidedAt)))
                .ToList();

            return Results.Ok(result);
        }).RequireAuthorization();

        // POST /api/responses/{id}/accept — принять отклик: кандидат в общий чат + личный чат + уведомление.
        app.MapPost("/api/responses/{id:int}/accept", async (
            int id,
            ClaimsPrincipal principal,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var user = await GetCurrentUserAsync(principal, db, ct);
            if (user is null)
                return Results.Unauthorized();

            var response = await db.Responses
                .Include(r => r.Questionnaire)
                .Include(r => r.Candidate)
                .FirstOrDefaultAsync(r => r.Id == id, ct);

            if (response is null || response.Questionnaire.OwnerId != user.Id || response.Questionnaire.IsDeleted)
                return Results.NotFound(); // отклика нет, он чужой или анкета удалена

            if (response.Status == "accepted")
            {
                // Уже принят — повторный вызов безопасен, возвращаем тот же чат.
                if (response.GroupId is { } existingChatId)
                    return Results.Ok(new AcceptResponseResult(existingChatId));

                return Results.NotFound();
            }

            if (response.Status == "declined")
                return Results.BadRequest(new { error = "Отклик уже отклонён" });

            if (response.Status != "pending")
                return Results.NotFound(); // "skipped" — это не отклик

            // Общий чат анкеты: кандидат должен стать его участником.
            var mainGroup = await db.Groups
                .Include(g => g.Members)
                .FirstOrDefaultAsync(g => g.QuestionnaireId == response.QuestionnaireId
                                       && g.Type == "group"
                                       && !g.IsDeleted, ct);

            if (mainGroup is null)
                return Results.BadRequest(new { error = "У анкеты нет общего чата" });

            if (mainGroup.Members.All(m => m.UserId != response.CandidateId))
                mainGroup.Members.Add(new GroupMember { Group = mainGroup, User = response.Candidate, Role = false });

            // Владелец нужен как отслеживаемая сущность: как участник личного чата и для имени в уведомлении.
            var owner = await db.Users.FirstAsync(u => u.Id == user.Id, ct);

            // Ищем уже существующий личный чат между этими же двумя людьми.
            // Если пара уже общалась по другой анкете, новый чат не создаём, а переиспользуем старый.
            var personal = await db.Groups
                .Include(g => g.Members)
                .FirstOrDefaultAsync(g =>
                    g.Type == "personal" &&
                    !g.IsDeleted &&
                    g.Members.Count() == 2 &&
                    g.Members.Any(m => m.UserId == owner.Id) &&
                    g.Members.Any(m => m.UserId == response.CandidateId), ct);

            if (personal is null)
            {
                // Личный чат владельца и кандидата (создаём только если его ещё нет).
                personal = new Group
                {
                    QuestionnaireId = response.QuestionnaireId,
                    Type = "personal",
                    Title = FormatName(response.Candidate.LastName, response.Candidate.FirstName), // «Имя Фамилия»
                    CreatedAt = DateTime.UtcNow,
                    IsOnline = true,
                    IsDeleted = false,
                    IsHidden = false
                };
                personal.Members.Add(new GroupMember { Group = personal, User = owner, Role = true });
                personal.Members.Add(new GroupMember { Group = personal, User = response.Candidate, Role = false });
                db.Groups.Add(personal);
            }

            response.Status = "accepted";
            response.DecidedAt = DateTime.UtcNow;
            response.PersonalGroup = personal;

            // Уведомление владельца «Новый отклик» больше не актуально — помечаем прочитанным.
            await MarkResponseNotificationReadAsync(db, user.Id, response.Id, ct);

            await db.SaveChangesAsync(ct); // создаются чат и участники, БД присваивает personal.Id

            // «Взаимный отклик»: кандидату — кто принял, какая анкета и куда идти в чат.
            db.Notifications.Add(new Notification
            {
                UserId = response.CandidateId,
                Type = true,
                IsRead = false,
                CreatedAt = DateTime.UtcNow,
                Payload = JsonSerializer.Serialize(new
                {
                    kind = "match",
                    text = $"Вы и {FormatName(owner.LastName, owner.FirstName)} совпали: отклик на анкету «{response.Questionnaire.Title}» принят, чат создан",
                    questionnaireId = response.QuestionnaireId,
                    chatId = personal.Id,
                    // Для кандидата собеседник в личном чате — владелец анкеты, поэтому название чата — имя владельца.
                    chatTitle = FormatName(owner.LastName, owner.FirstName)
                })
            });
            await db.SaveChangesAsync(ct);

            return Results.Ok(new AcceptResponseResult(personal.Id));
        }).RequireAuthorization();

        // POST /api/responses/{id}/decline — отклонить отклик (кандидату ничего не приходит).
        app.MapPost("/api/responses/{id:int}/decline", async (
            int id,
            ClaimsPrincipal principal,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var user = await GetCurrentUserAsync(principal, db, ct);
            if (user is null)
                return Results.Unauthorized();

            var response = await db.Responses
                .Include(r => r.Questionnaire)
                .FirstOrDefaultAsync(r => r.Id == id, ct);

            if (response is null || response.Questionnaire.OwnerId != user.Id || response.Questionnaire.IsDeleted)
                return Results.NotFound(); // отклика нет, он чужой или анкета удалена

            if (response.Status == "declined")
                return Results.NoContent(); // уже отклонён — повторный вызов безопасен

            if (response.Status == "accepted")
                return Results.BadRequest(new { error = "Отклик уже принят" });

            if (response.Status != "pending")
                return Results.NotFound(); // "skipped" — это не отклик

            response.Status = "declined";
            response.DecidedAt = DateTime.UtcNow;

            // Уведомление владельца «Новый отклик» больше не актуально — помечаем прочитанным.
            await MarkResponseNotificationReadAsync(db, user.Id, response.Id, ct);

            await db.SaveChangesAsync(ct);

            return Results.NoContent(); // уведомление кандидату об отказе не отправляем
        }).RequireAuthorization();

        return app;
    }

    // Помечает прочитанным уведомление владельца «Новый отклик», относящееся к этому отклику.
    private static async Task MarkResponseNotificationReadAsync(
        AppDbContext db, int ownerId, int responseId, CancellationToken ct)
    {
        var unread = await db.Notifications
            .Where(n => n.UserId == ownerId && !n.IsRead)
            .ToListAsync(ct);

        foreach (var notification in unread)
        {
            try
            {
                using var doc = JsonDocument.Parse(notification.Payload);
                var root = doc.RootElement;

                if (root.TryGetProperty("kind", out var kindEl) && kindEl.GetString() == "response"
                    && root.TryGetProperty("responseId", out var idEl) && idEl.TryGetInt32(out var rid)
                    && rid == responseId)
                {
                    notification.IsRead = true;
                }
            }
            catch (JsonException)
            {
                // битый payload — пропускаем
            }
        }
    }

    private static async Task<User?> GetCurrentUserAsync(
        ClaimsPrincipal principal, AppDbContext db, CancellationToken ct)
    {
        var journalId = long.TryParse(principal.FindFirstValue("sub"), out var id) ? id : 0;

        return await db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserJournalId == journalId, ct);
    }

    private static string FormatName(string lastName, string firstName)
        => $"{firstName} {lastName}".Trim();

    private static DateTime ToUtc(DateTime value)
        => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private static DateTime? ToUtc(DateTime? value)
        => value is { } v ? ToUtc(v) : null;
}
