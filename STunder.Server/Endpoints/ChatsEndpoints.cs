using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using STunder.Data.Data;
using STunder.Data.Models;
using STunder.Shared;

namespace STunder.Server.Endpoints;

internal static class ChatsEndpoints
{
    private const int DefaultMessagesLimit = 50;
    private const int MaxMessagesLimit = 100;
    private const int MaxMessageLength = 2000;
    private const int MaxMessageNotificationLength = 80; // сколько символов сообщения показываем в уведомлении

    public static IEndpointRouteBuilder MapChatsEndpoints(this IEndpointRouteBuilder app)
    {
        // GET /api/chats — список чатов текущего пользователя.
        app.MapGet("/api/chats", async (ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
        {
            var user = await GetCurrentUserAsync(principal, db, ct); // ищет пользователя 
            if (user is null) // если нет 401 
                return Results.Unauthorized();

            var hasBranch = !string.IsNullOrWhiteSpace(user.Branch); // проверка есть у пользователя филиал 
            var branch = user.Branch; // Филиал 

            var groups = await db.Groups // Запрос групп(чатов)
                .AsNoTracking()
                .Where(g => !g.IsDeleted && g.Members.Any(m => m.UserId == user.Id)) // чат не удален  есть ли в группе 
                .Where(g => !hasBranch || g.Questionnaire.Owner.Branch == branch) // Только чаты анкет из своего филиала (если филиал известен).

                // Личный чат виден, пока по нему есть хотя бы один принятый отклик с неудалённой анкетой.
                // Один общий личный чат пары остаётся виден, даже если одна из анкет удалена, а вторая ещё активна.
                .Where(g => g.Type != "personal" || db.Responses.Any(r =>
                    r.GroupId == g.Id &&
                    r.Status == "accepted" &&
                    !r.Questionnaire.IsDeleted))
                .Select(g => new 
                {
                    g.Id,
                    g.Type,
                    g.Title,
                    g.QuestionnaireId,
                    // personal — онлайн ли собеседник; group — всегда false (у группы нет одного статуса).
                    IsOnline = g.Type == "personal" &&
                        g.Members.Any(m => m.UserId != user.Id && m.User.IsOnline),
                    g.CreatedAt,
                    g.LastMessageId,
                    // personal — аватар собеседника; group — null (Саня рисует буквы из Title).
                    AvatarUrl = g.Type == "personal"
                        ? g.Members
                            .Where(m => m.UserId != user.Id)
                            .Select(m => m.User.AvatarUrl)
                            .FirstOrDefault()
                        : null,
                    // personal — имя собеседника (того, кто НЕ текущий пользователь), чтобы название чата было одинаково верным для обеих сторон.
                    // В БД в Title личного чата лежит имя кандидата, поэтому кандидат видел своё же имя.
                    OtherLastName = g.Type == "personal"
                        ? g.Members
                            .Where(m => m.UserId != user.Id)
                            .Select(m => m.User.LastName)
                            .FirstOrDefault()
                        : null,
                    OtherFirstName = g.Type == "personal"
                        ? g.Members
                            .Where(m => m.UserId != user.Id)
                            .Select(m => m.User.FirstName)
                            .FirstOrDefault()
                        : null
                })
                .ToListAsync(ct);

            var lastIds = groups // айди последнего сообщения может быть нулл 
                .Where(g => g.LastMessageId.HasValue)
                .Select(g => g.LastMessageId!.Value)
                .Distinct()
                .ToList();

            var lastMessages = lastIds.Count == 0 //Если id нет (все чаты пустые) — сразу пустой список, лишний запрос не делаем
                ? new List<LastMessageRow>()
                : (await db.Messages
                    .AsNoTracking()
                    .Where(m => lastIds.Contains(m.Id))
                    .Select(m => new LastMessageRow
                    {
                        Id = m.Id,
                        Text = m.Text,
                        SentAt = m.SentAt,
                        SenderLastName = m.Sender.LastName,
                        SenderFirstName = m.Sender.FirstName
                    })
                    .ToListAsync(ct));

            var lastById = lastMessages.ToDictionary(m => m.Id);  //словарь типа Id сообщения -- сообщение 

            var chats = groups // Сортировка и сборка ChatDto
                // Сортируем по времени последней активности: последнее сообщение,
                // а если сообщений нет — время создания чата.
                .OrderByDescending(g => g.LastMessageId.HasValue && lastById.TryGetValue(g.LastMessageId.Value, out var lm)
                    ? lm.SentAt
                    : g.CreatedAt)
                .ThenByDescending(g => g.Id)// при равном времени — по Id, чтобы порядок не прыгал
                .Select(g => 
                {
                    LastMessageRow? last = null;
                    if (g.LastMessageId.HasValue)
                        lastById.TryGetValue(g.LastMessageId.Value, out last);

                    // Для личного чата показываем имя собеседника относительно текущего пользователя.
                    // Если собеседника почему-то нет или имя пустое — оставляем сохранённый Title как запасной вариант.
                    var title = g.Type == "personal"
                        && (!string.IsNullOrWhiteSpace(g.OtherLastName) || !string.IsNullOrWhiteSpace(g.OtherFirstName))
                        ? FormatName(g.OtherLastName ?? string.Empty, g.OtherFirstName ?? string.Empty)
                        : g.Title;

                    return new ChatDto(
                        Id: g.Id,
                        Type: g.Type,
                        Title: title,
                        QuestionnaireId: g.QuestionnaireId,
                        LastMessageText: last?.Text,
                        LastMessageAt: last is null ? null : ToUtc(last.SentAt),
                        LastMessageSenderName: last is null
                            ? null
                            : FormatName(last.SenderLastName, last.SenderFirstName), // склеиваем имя фамилия 
                        IsOnline: g.IsOnline,
                        AvatarUrl: g.AvatarUrl);
                })
                .ToList();

            return Results.Ok(chats);
        }).RequireAuthorization();

        // GET /api/chats/{chatId}/messages?before=&limit= — история сообщений чата.
        app.MapGet("/api/chats/{chatId:int}/messages", async (
            int chatId,
            int? before,
            int? limit,
            ClaimsPrincipal principal,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var user = await GetCurrentUserAsync(principal, db, ct);
            if (user is null)
                return Results.Unauthorized();

            var chat = await GetAccessibleChatAsync(db, user, chatId, ct);
            if (chat is null)
                return Results.NotFound();

            var take = Math.Clamp(limit ?? DefaultMessagesLimit, 1, MaxMessagesLimit);

            var query = db.Messages
                .AsNoTracking()
                .Where(m => m.GroupId == chatId);

            if (before.HasValue)
                query = query.Where(m => m.Id < before.Value);

            var messages = await query
                .OrderByDescending(m => m.Id)
                .Take(take)
                .Select(m => new
                {
                    m.Id,
                    m.GroupId,
                    m.Text,
                    m.SentAt,
                    SenderJournalId = m.Sender.UserJournalId,
                    SenderLastName = m.Sender.LastName,
                    SenderFirstName = m.Sender.FirstName,
                    AvatarUrl = m.Sender.AvatarUrl
                })
                .ToListAsync(ct);

            // Из БД пришли от новых к старым — разворачиваем в хронологический порядок.
            messages.Reverse();

            var result = messages
                .Select(m => new MessageDto(
                    Id: m.Id,
                    ChatId: m.GroupId,
                    SenderJournalId: m.SenderJournalId,
                    SenderName: FormatName(m.SenderLastName, m.SenderFirstName),
                    Text: m.Text,
                    SentAt: ToUtc(m.SentAt),
                    AvatarUrl: m.AvatarUrl))
                .ToList();

            return Results.Ok(result);
        }).RequireAuthorization();

        // POST /api/chats/{chatId}/messages — отправить сообщение в чат.
        app.MapPost("/api/chats/{chatId:int}/messages", async (
            int chatId,
            SendMessageRequest request,
            ClaimsPrincipal principal,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var user = await GetCurrentUserAsync(principal, db, ct);
            if (user is null)
                return Results.Unauthorized();

            var chat = await GetAccessibleChatAsync(db, user, chatId, ct);
            if (chat is null)
                return Results.NotFound();

            var text = request.Text?.Trim();

            if (string.IsNullOrEmpty(text))
                return Results.BadRequest(new { error = "Сообщение не может быть пустым" });

            if (text.Length > MaxMessageLength)
                return Results.BadRequest(new { error = $"Сообщение слишком длинное (максимум {MaxMessageLength} символов)" });

            var message = new Message
            {
                GroupId = chatId,
                SenderId = user.Id,
                Text = text,
                SentAt = DateTime.UtcNow
            };

            db.Messages.Add(message);
            await db.SaveChangesAsync(ct);

            // Запоминаем последнее сообщение чата для списка чатов.
            var group = await db.Groups.FirstAsync(g => g.Id == chatId, ct);
            group.LastMessageId = message.Id;
            await db.SaveChangesAsync(ct);

            // «Новое сообщение»: уведомляем остальных участников чата, отправителю не шлём.
            var memberIds = await db.GroupMembers
                .AsNoTracking()
                .Where(m => m.GroupId == chatId && m.UserId != user.Id)
                .Select(m => m.UserId)
                .ToListAsync(ct);

            if (memberIds.Count > 0)
            {
                var senderName = FormatName(user.LastName, user.FirstName);
                // В личном чате для получателя собеседник — это отправитель, поэтому в уведомлении показываем его имя.
                // В групповом чате название — тема анкеты (group.Title).
                var chatTitle = group.Type == "personal" ? senderName : group.Title;
                var snippet = message.Text.Length <= MaxMessageNotificationLength
                    ? message.Text
                    : message.Text[..MaxMessageNotificationLength] + "…";

                foreach (var memberId in memberIds)
                {
                    db.Notifications.Add(new Notification
                    {
                        UserId = memberId,
                        Type = false,
                        IsRead = false,
                        CreatedAt = DateTime.UtcNow,
                        Payload = JsonSerializer.Serialize(new
                        {
                            kind = "message",
                            text = $"{senderName}: «{snippet}»",
                            chatId = chatId,
                            chatTitle = chatTitle
                        })
                    });
                }

                await db.SaveChangesAsync(ct);
            }

            var dto = new MessageDto(
                Id: message.Id,
                ChatId: chatId,
                SenderJournalId: user.UserJournalId,
                SenderName: FormatName(user.LastName, user.FirstName),
                Text: message.Text,
                SentAt: ToUtc(message.SentAt),
                AvatarUrl: user.AvatarUrl);

            return Results.Created($"/api/chats/{chatId}/messages/{message.Id}", dto);
        }).RequireAuthorization();

        // GET /api/chats/{chatId}/members — участники чата (профиль собеседника и список группы).
        app.MapGet("/api/chats/{chatId:int}/members", async (
            int chatId,
            ClaimsPrincipal principal,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var user = await GetCurrentUserAsync(principal, db, ct);
            if (user is null)
                return Results.Unauthorized();

            var chat = await GetAccessibleChatAsync(db, user, chatId, ct);
            if (chat is null)
                return Results.NotFound();

            var members = await db.GroupMembers
                .AsNoTracking()
                .Where(m => m.GroupId == chatId)
                .Select(m => new
                {
                    m.User.UserJournalId,
                    m.User.LastName,
                    m.User.FirstName,
                    m.User.MiddleName,
                    m.User.AvatarUrl,
                    m.User.IsOnline,
                    m.User.Group,
                    m.User.Gender,
                    m.User.Age,
                    m.User.Description,
                    Tags = m.User.UserTags.Select(ut => ut.Tag.NameTag).ToList()
                })
                .ToListAsync(ct);

            var result = members
                .OrderBy(m => m.LastName)
                .ThenBy(m => m.FirstName)
                .Select(m => new ChatMemberDto(
                    JournalId: m.UserJournalId,
                    LastName: m.LastName,
                    FirstName: m.FirstName,
                    MiddleName: m.MiddleName,
                    Name: FormatName(m.LastName, m.FirstName),
                    AvatarUrl: m.AvatarUrl,
                    IsOnline: m.IsOnline,
                    Group: m.Group,
                    Gender: m.Gender,
                    Age: m.Age,
                    Description: m.Description,
                    Tags: m.Tags))
                .ToList();

            return Results.Ok(result);
        }).RequireAuthorization();

        return app;
    }

    // Проверяет, что чат существует и доступен пользователю (участник, филиал, правило personal).
    private static async Task<Group?> GetAccessibleChatAsync(
        AppDbContext db, User user, int chatId, CancellationToken ct)
    {
        var chat = await db.Groups
            .AsNoTracking()
            .Include(g => g.Questionnaire).ThenInclude(q => q.Owner)
            .FirstOrDefaultAsync(g => g.Id == chatId && !g.IsDeleted, ct);

        if (chat is null)
            return null;

        var isMember = await db.GroupMembers
            .AnyAsync(m => m.GroupId == chatId && m.UserId == user.Id, ct);

        if (!isMember)
            return null;

        if (!string.IsNullOrWhiteSpace(user.Branch) && chat.Questionnaire.Owner.Branch != user.Branch)
            return null;

        if (chat.Type == "personal")
        {
            // Личный чат доступен, пока жив хотя бы один принятый отклик, породивший его.
            var hasActiveResponse = await db.Responses
                .AnyAsync(r =>
                    r.GroupId == chat.Id &&
                    r.Status == "accepted" &&
                    !r.Questionnaire.IsDeleted, ct);

            if (!hasActiveResponse)
                return null;
        }

        return chat;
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

    private sealed class LastMessageRow
    {
        public int Id { get; set; }
        public string Text { get; set; } = string.Empty;
        public DateTime SentAt { get; set; }
        public string SenderLastName { get; set; } = string.Empty;
        public string SenderFirstName { get; set; } = string.Empty;
    }
}
