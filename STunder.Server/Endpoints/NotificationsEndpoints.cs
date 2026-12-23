using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using STunder.Data.Data;
using STunder.Data.Models;
using STunder.Shared;

namespace STunder.Server.Endpoints;

internal static class NotificationsEndpoints
{
    private const int MaxNotificationsReturned = 50; // сколько последних уведомлений отдаём в списке

    public static IEndpointRouteBuilder MapNotificationsEndpoints(this IEndpointRouteBuilder app)
    {
        // GET /api/notifications — уведомления текущего пользователя, новые сверху.
        app.MapGet("/api/notifications", async (
            ClaimsPrincipal principal,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var user = await GetCurrentUserAsync(principal, db, ct);
            if (user is null)
                return Results.Unauthorized();

            var rows = await db.Notifications
                .AsNoTracking()
                .Where(n => n.UserId == user.Id)              // только свои
                .OrderByDescending(n => n.CreatedAt)          // сначала новые
                .ThenByDescending(n => n.Id)                  // при равном времени — кто позже создан
                .Take(MaxNotificationsReturned)
                .ToListAsync(ct);

            var result = rows.Select(ToDto).ToList();
            return Results.Ok(result);
        }).RequireAuthorization();

        // GET /api/notifications/unread-count — сколько уведомлений ещё не прочитано (точка на колокольчике).
        app.MapGet("/api/notifications/unread-count", async (
            ClaimsPrincipal principal,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var user = await GetCurrentUserAsync(principal, db, ct);
            if (user is null)
                return Results.Unauthorized();

            var count = await db.Notifications
                .CountAsync(n => n.UserId == user.Id && !n.IsRead, ct);

            return Results.Ok(new UnreadCountDto(count));
        }).RequireAuthorization();

        // POST /api/notifications/{id}/read — отметить одно уведомление прочитанным.
        app.MapPost("/api/notifications/{id:int}/read", async (
            int id,
            ClaimsPrincipal principal,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var user = await GetCurrentUserAsync(principal, db, ct);
            if (user is null)
                return Results.Unauthorized();

            var notification = await db.Notifications
                .FirstOrDefaultAsync(n => n.Id == id && n.UserId == user.Id, ct);

            if (notification is null)
                return Results.NotFound(); // нет такого или оно чужое

            if (!notification.IsRead) // повторный вызов — тоже 204, лишний UPDATE не делаем
            {
                notification.IsRead = true;
                await db.SaveChangesAsync(ct);
            }

            return Results.NoContent();
        }).RequireAuthorization();

        return app;
    }

    // Превращает строку из БД в DTO: достаёт поля из payload (там лежит JSON).
    private static NotificationDto ToDto(Notification n)
    {
        var kind = string.Empty;
        var text = string.Empty;
        int? questionnaireId = null;
        int? responseId = null;
        int? chatId = null;
        string? chatTitle = null;

        try
        {
            using var doc = JsonDocument.Parse(n.Payload);
            var root = doc.RootElement;

            if (root.TryGetProperty("kind", out var kindEl))
                kind = kindEl.GetString() ?? string.Empty;

            if (root.TryGetProperty("text", out var textEl))
                text = textEl.GetString() ?? string.Empty;

            if (root.TryGetProperty("questionnaireId", out var qEl) && qEl.TryGetInt32(out var qid))
                questionnaireId = qid;

            if (root.TryGetProperty("responseId", out var rEl) && rEl.TryGetInt32(out var rid))
                responseId = rid;

            if (root.TryGetProperty("chatId", out var cEl) && cEl.TryGetInt32(out var cid))
                chatId = cid;
            else if (root.TryGetProperty("groupId", out var gEl) && gEl.TryGetInt32(out var gid))
                chatId = gid; // старый формат из сидера — поле называлось groupId

            if (root.TryGetProperty("chatTitle", out var titleEl))
                chatTitle = titleEl.GetString();
        }
        catch (JsonException)
        {
            // Битый payload не должен ломать весь список — отдаём пустые поля.
        }

        var createdAt = n.CreatedAt.Kind == DateTimeKind.Utc
            ? n.CreatedAt
            : DateTime.SpecifyKind(n.CreatedAt, DateTimeKind.Utc);

        return new NotificationDto(
            Id: n.Id,
            Kind: kind,
            Text: text,
            QuestionnaireId: questionnaireId,
            ResponseId: responseId,
            ChatId: chatId,
            ChatTitle: chatTitle,
            IsRead: n.IsRead,
            CreatedAt: createdAt);
    }

    private static async Task<User?> GetCurrentUserAsync(
        ClaimsPrincipal principal, AppDbContext db, CancellationToken ct)
    {
        var journalId = long.TryParse(principal.FindFirstValue("sub"), out var id) ? id : 0;

        return await db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserJournalId == journalId, ct);
    }
}
