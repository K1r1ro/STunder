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
    // GET /api/notifications — последние уведомления текущего пользователя (новые сверху).
    public async Task<IReadOnlyList<NotificationDto>> GetNotificationsAsync(CancellationToken ct = default)
    {
        using var request = CreateAuthorizedRequest(HttpMethod.Get, "api/notifications");
        using var response = await _http.SendAsync(request, ct);

        if (response.StatusCode == HttpStatusCode.Unauthorized) // 401 — токен истёк или невалиден
            throw new UnauthorizedAccessException("Сессия истекла, войдите заново");

        response.EnsureSuccessStatusCode();

        var list = await response.Content.ReadFromJsonAsync<List<NotificationDto>>(ct);
        return list ?? new List<NotificationDto>();
    }

    // GET /api/notifications/unread-count — сколько уведомлений не прочитано (для точки на колокольчике).
    public async Task<int> GetUnreadNotificationsCountAsync(CancellationToken ct = default)
    {
        using var request = CreateAuthorizedRequest(HttpMethod.Get, "api/notifications/unread-count");
        using var response = await _http.SendAsync(request, ct);

        if (response.StatusCode == HttpStatusCode.Unauthorized) // 401 — токен истёк или невалиден
            throw new UnauthorizedAccessException("Сессия истекла, войдите заново");

        response.EnsureSuccessStatusCode();

        var dto = await response.Content.ReadFromJsonAsync<UnreadCountDto>(ct);
        return dto?.Count ?? 0;
    }

    // POST /api/notifications/{id}/read — отметить одно уведомление прочитанным.
    public async Task MarkNotificationReadAsync(int id, CancellationToken ct = default)
    {
        using var request = CreateAuthorizedRequest(HttpMethod.Post, $"api/notifications/{id}/read");
        using var response = await _http.SendAsync(request, ct);

        if (response.StatusCode == HttpStatusCode.Unauthorized) // 401 — токен истёк или невалиден
            throw new UnauthorizedAccessException("Сессия истекла, войдите заново");

        if (response.StatusCode == HttpStatusCode.NotFound) // 404 — уведомления нет или оно чужое
            throw new HttpRequestException("Уведомление не найдено");

        response.EnsureSuccessStatusCode(); // 204 — прочитано
    }
}
