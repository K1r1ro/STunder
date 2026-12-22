using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using STunder.Shared;

namespace STunder.Client.Services;

public partial class ApiClient
{
    // GET /api/chats — список чатов текущего пользователя.
    public async Task<IReadOnlyList<ChatDto>> GetChatsAsync(CancellationToken ct = default)
    {
        using var request = CreateAuthorizedRequest(HttpMethod.Get, "api/chats"); // GET с Bearer-токеном
        using var response = await _http.SendAsync(request, ct);

        if (response.StatusCode == HttpStatusCode.Unauthorized) // 401 — токен истёк или невалиден
            throw new UnauthorizedAccessException("Сессия истекла, войдите заново");

        response.EnsureSuccessStatusCode(); // любой другой не-2xx статус — исключение

        var chats = await response.Content.ReadFromJsonAsync<List<ChatDto>>(ct); // разбираем JSON в список чатов

        return chats ?? new List<ChatDto>(); // сервер вернул null — отдаём пустой список
    }

    // GET /api/chats/{chatId}/messages?before=&limit= — история сообщений (старые сверху).
    // before — Id сообщения, раньше которого нужны сообщения (для подгрузки старых).
    public async Task<IReadOnlyList<MessageDto>> GetMessagesAsync(
        int chatId,
        int? before = null,
        int limit = 50,
        CancellationToken ct = default)
    {
        var url = $"api/chats/{chatId}/messages?limit={limit}"; // limit передаём всегда
        if (before.HasValue)
            url += $"&before={before.Value}"; // before — только если передан

        using var request = CreateAuthorizedRequest(HttpMethod.Get, url);
        using var response = await _http.SendAsync(request, ct);

        if (response.StatusCode == HttpStatusCode.Unauthorized) // 401 — токен истёк или невалиден
            throw new UnauthorizedAccessException("Сессия истекла, войдите заново");

        if (response.StatusCode == HttpStatusCode.NotFound) // 404 — чата нет или пользователь не участник
            throw new HttpRequestException("Чат не найден или недоступен");

        response.EnsureSuccessStatusCode();

        var messages = await response.Content.ReadFromJsonAsync<List<MessageDto>>(ct); // сервер уже вернул старые → новые

        return messages ?? new List<MessageDto>();
    }

    // POST /api/chats/{chatId}/messages — отправить сообщение в чат.
    public async Task<MessageDto> SendMessageAsync(
        int chatId,
        string text,
        CancellationToken ct = default)
    {
        using var request = CreateAuthorizedRequest(HttpMethod.Post, $"api/chats/{chatId}/messages");
        request.Content = JsonContent.Create(new SendMessageRequest(text)); // тело запроса: { "text": "..." }

        using var response = await _http.SendAsync(request, ct);

        if (response.StatusCode == HttpStatusCode.Unauthorized) // 401 — токен истёк или невалиден
            throw new UnauthorizedAccessException("Сессия истекла, войдите заново");

        if (response.StatusCode == HttpStatusCode.NotFound) // 404 — чата нет или пользователь не участник
            throw new HttpRequestException("Чат не найден или недоступен");

        if (response.StatusCode == HttpStatusCode.BadRequest) // 400 — пустой текст или длиннее 2000 символов
        {
            var body = await response.Content.ReadAsStringAsync(ct); // сервер прислал { "error": "..." }
            throw new HttpRequestException($"Сервер отклонил сообщение: {body}");
        }

        response.EnsureSuccessStatusCode();

        var message = await response.Content.ReadFromJsonAsync<MessageDto>(ct); // 201 Created — сохранённое сообщение

        return message ?? throw new HttpRequestException("Сервер вернул пустой ответ");
    }

    // GET /api/chats/{chatId}/members — участники чата.
    // В личном чате Саня берёт участника с JournalId != User.JournalId, в группе — показывает всех.
    public async Task<IReadOnlyList<ChatMemberDto>> GetChatMembersAsync(
        int chatId,
        CancellationToken ct = default)
    {
        using var request = CreateAuthorizedRequest(HttpMethod.Get, $"api/chats/{chatId}/members");
        using var response = await _http.SendAsync(request, ct);

        if (response.StatusCode == HttpStatusCode.Unauthorized) // 401 — токен истёк или невалиден
            throw new UnauthorizedAccessException("Сессия истекла, войдите заново");

        if (response.StatusCode == HttpStatusCode.NotFound) // 404 — чата нет или пользователь не участник
            throw new HttpRequestException("Чат не найден или недоступен");

        response.EnsureSuccessStatusCode();

        var members = await response.Content.ReadFromJsonAsync<List<ChatMemberDto>>(ct);

        return members ?? new List<ChatMemberDto>();
    }
}
