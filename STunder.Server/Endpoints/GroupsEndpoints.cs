using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using STunder.Data.Data;
using STunder.Data.Models;
using STunder.Shared;

namespace STunder.Server.Endpoints;

internal static class GroupsEndpoints
{
    private const int MaxTitleLength = 80;        // Questionnaires.title и Groups.title — varchar(80)
    private const int MaxDescriptionLength = 2000;
    private const int MaxEventNameLength = 100;
    private const int MaxTagLength = 50;

    public static IEndpointRouteBuilder MapGroupsEndpoints(this IEndpointRouteBuilder app)
    {
        // POST /api/questionnaires — создать анкету вместе с общим чатом группы.
        app.MapPost("/api/questionnaires", async (
            CreateQuestionnaireRequest request,
            ClaimsPrincipal principal,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var user = await GetCurrentUserAsync(principal, db, ct);
            if (user is null)
                return Results.Unauthorized();

            var title = request.Title?.Trim() ?? string.Empty;
            if (title.Length == 0)
                return Results.BadRequest(new { error = "Введите название анкеты" });
            if (title.Length > MaxTitleLength)
                return Results.BadRequest(new { error = $"Название не должно быть длиннее {MaxTitleLength} символов" });

            var description = string.IsNullOrWhiteSpace(request.Description)
                ? null
                : request.Description.Trim();
            if (description is not null && description.Length > MaxDescriptionLength)
                return Results.BadRequest(new { error = $"Описание не должно быть длиннее {MaxDescriptionLength} символов" });

            var eventName = string.IsNullOrWhiteSpace(request.EventName)
                ? null
                : request.EventName.Trim();
            if (eventName is not null && eventName.Length > MaxEventNameLength)
                return Results.BadRequest(new { error = $"Название события не должно быть длиннее {MaxEventNameLength} символов" });

            // Теги: чистим от пустых, убираем дубли, проверяем длину.
            var tagNames = (request.Tags ?? Array.Empty<string>())
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Select(t => t.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (tagNames.Count == 0)
                return Results.BadRequest(new { error = "Добавьте хотя бы один навык (тег)" });

            if (tagNames.Any(t => t.Length > MaxTagLength))
                return Results.BadRequest(new { error = $"Название навыка не должно быть длиннее {MaxTagLength} символов" });

            var deadline = request.Deadline?.ToDateTime(TimeOnly.MinValue);

            // Создаёт анкету, теги (существующие или новые) и общий чат,
            // где владелец сразу становится участником.
            var created = QuestionnaireScenario.CreateQuestionnaireByTagNames(
                db,
                user.Id,
                title,
                description ?? string.Empty,
                deadline,
                tagNames,
                status: "open",
                eventName: eventName);

            var createdTags = created.QuestionnaireTags.Select(qt => qt.Tag.NameTag).ToList();
            var dto = ToDto(created, createdTags, 0);
            return Results.Created($"/api/questionnaires/{created.Id}", dto);
        }).RequireAuthorization();

        // PUT /api/questionnaires/{id} — редактирование своей анкеты.
        app.MapPut("/api/questionnaires/{id:int}", async (
            int id,
            UpdateQuestionnaireRequest request,
            ClaimsPrincipal principal,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var user = await GetCurrentUserAsync(principal, db, ct);
            if (user is null)
                return Results.Unauthorized();

            // Редактировать можно только свою анкету; чужую не отличаем от несуществующей.
            var questionnaire = await db.Questionnaires
                .Include(q => q.QuestionnaireTags).ThenInclude(qt => qt.Tag)
                .FirstOrDefaultAsync(q => q.Id == id && q.OwnerId == user.Id && !q.IsDeleted, ct);

            if (questionnaire is null)
                return Results.NotFound();

            var title = request.Title?.Trim() ?? string.Empty;
            if (title.Length == 0)
                return Results.BadRequest(new { error = "Введите название анкеты" });
            if (title.Length > MaxTitleLength)
                return Results.BadRequest(new { error = $"Название не должно быть длиннее {MaxTitleLength} символов" });

            var description = string.IsNullOrWhiteSpace(request.Description)
                ? null
                : request.Description.Trim();
            if (description is not null && description.Length > MaxDescriptionLength)
                return Results.BadRequest(new { error = $"Описание не должно быть длиннее {MaxDescriptionLength} символов" });

            var eventName = string.IsNullOrWhiteSpace(request.EventName)
                ? null
                : request.EventName.Trim();
            if (eventName is not null && eventName.Length > MaxEventNameLength)
                return Results.BadRequest(new { error = $"Название события не должно быть длиннее {MaxEventNameLength} символов" });

            var status = request.Status?.Trim().ToLowerInvariant();
            if (status is not ("open" or "closed"))
                return Results.BadRequest(new { error = "Статус должен быть \"open\" или \"closed\"" });

            var tagNames = (request.Tags ?? Array.Empty<string>())
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Select(t => t.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (tagNames.Count == 0)
                return Results.BadRequest(new { error = "Добавьте хотя бы один навык (тег)" });

            if (tagNames.Any(t => t.Length > MaxTagLength))
                return Results.BadRequest(new { error = $"Название навыка не должно быть длиннее {MaxTagLength} символов" });

            questionnaire.Title = title;
            questionnaire.Description = description;
            questionnaire.Deadline = request.Deadline?.ToDateTime(TimeOnly.MinValue);
            questionnaire.EventName = eventName;
            questionnaire.Status = status;

            // Теги: находим существующие или создаём новые.
            var desiredTags = QuestionnaireScenario.GetOrCreateTags(db, tagNames)
                .GroupBy(t => t.NameTag, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .ToList();

            // Убираем связи с тегами, которых больше нет в анкете.
            var desiredIds = desiredTags.Where(t => t.Id != 0).Select(t => t.Id).ToHashSet();
            foreach (var link in questionnaire.QuestionnaireTags
                .Where(qt => !desiredIds.Contains(qt.TagId))
                .ToList())
            {
                questionnaire.QuestionnaireTags.Remove(link);
                db.QuestionnaireTags.Remove(link);
            }

            // Добавляем связи для новых тегов (у новых Tag Id ещё 0).
            var existingIds = questionnaire.QuestionnaireTags.Select(qt => qt.TagId).ToHashSet();
            foreach (var tag in desiredTags)
            {
                if (tag.Id != 0 && existingIds.Contains(tag.Id))
                    continue;

                questionnaire.QuestionnaireTags.Add(new QuestionnaireTag
                {
                    Questionnaire = questionnaire,
                    Tag = tag
                });
            }

            // Общий чат анкеты носит её название — синхронизируем, если название изменилось.
            var mainGroup = await db.Groups
                .FirstOrDefaultAsync(g => g.QuestionnaireId == questionnaire.Id
                                       && g.Type == "group"
                                       && !g.IsDeleted, ct);

            if (mainGroup is not null)
                mainGroup.Title = title;

            await db.SaveChangesAsync(ct);

            var responsesCount = await db.Responses
                .CountAsync(r => r.QuestionnaireId == questionnaire.Id, ct);

            var dto = ToDto(questionnaire, desiredTags.Select(t => t.NameTag).ToList(), responsesCount);
            return Results.Ok(dto);
        }).RequireAuthorization();

        // DELETE /api/questionnaires/{id} — мягкое удаление своей анкеты и её чатов.
        app.MapDelete("/api/questionnaires/{id:int}", async (
            int id,
            ClaimsPrincipal principal,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var user = await GetCurrentUserAsync(principal, db, ct);
            if (user is null)
                return Results.Unauthorized();

            var questionnaire = await db.Questionnaires
                .Include(q => q.Groups)
                .FirstOrDefaultAsync(q => q.Id == id && q.OwnerId == user.Id, ct);

            if (questionnaire is null)
                return Results.NotFound(); // анкеты нет или она чужая

            if (questionnaire.IsDeleted)
                return Results.NoContent(); // уже удалена — повторный вызов безопасен

            questionnaire.IsDeleted = true;

            // Все чаты анкеты (общий и личные) скрываются из списка чатов,
            // кроме личного чата, который переиспользуется другой активной анкетой этой же пары.
            foreach (var group in questionnaire.Groups.Where(g => !g.IsDeleted))
            {
                if (group.Type == "personal")
                {
                    var linkedToOtherActive = await db.Responses
                        .AnyAsync(r =>
                            r.GroupId == group.Id &&
                            r.QuestionnaireId != questionnaire.Id &&
                            r.Status == "accepted" &&
                            !r.Questionnaire.IsDeleted, ct);

                    if (linkedToOtherActive)
                        continue; // чат ещё нужен паре по другой анкете — не скрываем
                }

                group.IsDeleted = true;
            }

            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).RequireAuthorization();

        // GET /api/questionnaires/my — анкеты текущего пользователя для профиля.
        app.MapGet("/api/questionnaires/my", async (
            ClaimsPrincipal principal,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var user = await GetCurrentUserAsync(principal, db, ct);
            if (user is null)
                return Results.Unauthorized();

            var questionnaires = await db.Questionnaires
                .AsNoTracking()
                .Where(q => q.OwnerId == user.Id && !q.IsDeleted)
                .Include(q => q.QuestionnaireTags).ThenInclude(qt => qt.Tag)
                .Include(q => q.Responses)
                .OrderByDescending(q => q.CreatedAt)
                .ThenByDescending(q => q.Id)
                .ToListAsync(ct);

            var result = questionnaires
                .Select(q => ToDto(
                    q,
                    q.QuestionnaireTags.Select(qt => qt.Tag.NameTag).ToList(),
                    q.Responses.Count))
                .ToList();

            return Results.Ok(result);
        }).RequireAuthorization();

        // GET /api/tags — существующие теги для подсказок в форме анкеты.
        app.MapGet("/api/tags", async (
            ClaimsPrincipal principal,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var user = await GetCurrentUserAsync(principal, db, ct);
            if (user is null)
                return Results.Unauthorized();

            var tags = await db.Tags
                .AsNoTracking()
                .OrderBy(t => t.NameTag)
                .Select(t => t.NameTag)
                .ToListAsync(ct);

            return Results.Ok(tags);
        }).RequireAuthorization();

        return app;
    }

    private static QuestionnaireDto ToDto(Questionnaire q, IReadOnlyList<string> tags, int responsesCount) =>
        new(
            Id: q.Id,
            Title: q.Title,
            Description: q.Description,
            Status: q.Status,
            Deadline: q.Deadline is { } d ? DateOnly.FromDateTime(d) : null,
            EventName: q.EventName,
            Tags: tags,
            ResponsesCount: responsesCount,
            CreatedAt: q.CreatedAt);

    private static async Task<User?> GetCurrentUserAsync(
        ClaimsPrincipal principal, AppDbContext db, CancellationToken ct)
    {
        var journalId = long.TryParse(principal.FindFirstValue("sub"), out var id) ? id : 0;

        return await db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserJournalId == journalId, ct);
    }
}
