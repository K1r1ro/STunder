using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using STunder.Data.Data;
using STunder.Data.Models;
using STunder.Shared;

namespace STunder.Server.Endpoints;

internal static class FeedEndpoints
{
    public static IEndpointRouteBuilder MapFeedEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/feed", async (ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
        {
            var user = await GetCurrentUserAsync(principal, db, ct); 
            if (user is null)
                return Results.Unauthorized();

            var myTagIds = await db.UserTags // какие теги у какого пользователя
                .Where(ut => ut.UserId == user.Id)
                .Select(ut => ut.TagId)
                .ToListAsync(ct);

            var today = DateTime.Today; // сегодняшняя дата 
            var now = DateTime.UtcNow; //  текущее время по Utc

            var query = db.Questionnaires
                .AsNoTracking() // чтение для ответа не отлеживая изменения 
                .Include(q => q.Owner) //подтянуть автора анкеты 
                .Include(q => q.QuestionnaireTags).ThenInclude(qt => qt.Tag) // подтянуть теги анкеты вместе с их названиями 
                // фильтры
                .Where(q => q.Status == "open") // только открытые 
                .Where(q => !q.IsDeleted) // кроме удалённых
                .Where(q => q.OwnerId != user.Id) // не свои 
                .Where(q => q.Deadline == null || q.Deadline >= today) //срок анкеты не истек
                .Where(q => !db.Responses.Any(r => r.QuestionnaireId == q.Id && r.CandidateId == user.Id)); // по этой анкете нет действий (лайк/пропуск)
            
            if (myTagIds.Count > 0)
            {
                query = query.Where(q => q.QuestionnaireTags.Any(qt => myTagIds.Contains(qt.TagId)));
            }

            // Только анкеты из своего филиала (если филиал известен).
            if (!string.IsNullOrWhiteSpace(user.Branch))
            {
                query = query.Where(q => q.Owner.Branch == user.Branch);
            }

            var questionnaires = await query.ToListAsync(ct);




            var cards = questionnaires// оценка и сортировака 
                .Select(q =>
                {
                    var tagIds = q.QuestionnaireTags.Select(qt => qt.TagId).ToList();// id тегов анкеты
                    var common = tagIds.Count(id => myTagIds.Contains(id));//сколько из них есть у меня 
                    var p = tagIds.Count == 0 ? 0 : (double)common / tagIds.Count;//p — общие / всего у анкеты // защита от деления на ноль
                    var days = Math.Max(0, (now - q.CreatedAt).TotalDays);//сколько дней прошло с создания // проверка на будушее вроме 
                    var f = Math.Max(0, 1 - days / 30.0);//свежесть  //  не ниже нуля.
                    var score = 100 * (0.70 * p + 0.20 * f);// Итог S
                    return (Questionnaire: q, Score: score); // Возвращаем кортеж (анкета, оценка)
                })
                .OrderByDescending(x => x.Score) // по оценке от большего к меньшему 
                .ThenByDescending(x => x.Questionnaire.CreatedAt) // при равной оценке более новые выше 
                .Select(x => new FeedCardDto( // Собираем FeedCardDto из анкеты
                    QuestionnaireId: x.Questionnaire.Id,
                    AuthorName: $"{x.Questionnaire.Owner.LastName} {x.Questionnaire.Owner.FirstName}".Trim(),
                    AuthorGroup: x.Questionnaire.Owner.Group,
                    Title: x.Questionnaire.Title,
                    Description: x.Questionnaire.Description ?? "",
                    Tags: x.Questionnaire.QuestionnaireTags.Select(qt => qt.Tag.NameTag).ToList(),
                    Deadline: x.Questionnaire.Deadline is { } d ? DateOnly.FromDateTime(d) : null,
                    EventName: x.Questionnaire.EventName,
                    AuthorAvatarUrl: x.Questionnaire.Owner.AvatarUrl))
                .ToList();

            return Results.Ok(cards);
        }).RequireAuthorization();

        app.MapPost("/api/feed/{questionnaireId:int}/decision", async (
            int questionnaireId,
            FeedDecisionRequest request,
            ClaimsPrincipal principal,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var user = await GetCurrentUserAsync(principal, db, ct);
            if (user is null)
                return Results.Unauthorized();

            var decision = request.Decision?.Trim().ToLowerInvariant();
            if (decision is not ("like" or "skip"))
                return Results.BadRequest(new { error = "decision должен быть \"like\" или \"skip\"" });

            var questionnaire = await db.Questionnaires
                .AsNoTracking()
                .Include(q => q.Owner)
                .FirstOrDefaultAsync(q => q.Id == questionnaireId && !q.IsDeleted, ct);

            if (questionnaire is null)
                return Results.NotFound();

            if (!string.IsNullOrWhiteSpace(user.Branch) && questionnaire.Owner.Branch != user.Branch)
                return Results.NotFound();

            if (questionnaire.OwnerId == user.Id)
                return Results.BadRequest(new { error = "Нельзя голосовать по своей анкете" });

            var today = DateTime.Today;
            if (questionnaire.Status != "open" || (questionnaire.Deadline is { } deadline && deadline < today))
                return Results.BadRequest(new { error = "Анкета закрыта или срок истёк" });

            var already = await db.Responses.AnyAsync(
                r => r.QuestionnaireId == questionnaireId && r.CandidateId == user.Id, ct);
            if (already)
                return Results.NoContent();

            var response = new Response
            {
                QuestionnaireId = questionnaireId,
                CandidateId = user.Id,
                Status = decision == "like" ? "pending" : "skipped",
                CreatedAt = DateTime.UtcNow
            };
            db.Responses.Add(response);
            await db.SaveChangesAsync(ct); // сохраняем, чтобы БД присвоила отклику Id

            if (decision == "like")
            {
                // «Новый отклик»: сообщаем владельцу анкеты, кто откликнулся и на какую анкету.
                db.Notifications.Add(new Notification
                {
                    UserId = questionnaire.OwnerId,
                    Type = true,
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow,
                    Payload = JsonSerializer.Serialize(new
                    {
                        kind = "response",
                        text = $"{FormatName(user.LastName, user.FirstName)} откликнулся на анкету «{questionnaire.Title}»",
                        questionnaireId = questionnaire.Id,
                        responseId = response.Id // по нему владелец нажимает «Принять» / «Отклонить»
                    })
                });
                await db.SaveChangesAsync(ct);
            }

            return Results.NoContent();
        }).RequireAuthorization();

    
        return app;
    }

    private static async Task<User?> GetCurrentUserAsync(
        ClaimsPrincipal principal, AppDbContext db, CancellationToken ct)
    {
        var journalId = long.TryParse(principal.FindFirstValue("sub"), out var id) ? id : 0;//акрытие эндпоинта и вспомогательный метод

        return await db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserJournalId == journalId, ct);
    }

    private static string FormatName(string lastName, string firstName)
        => $"{firstName} {lastName}".Trim();
}