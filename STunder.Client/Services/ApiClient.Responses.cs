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
    // GET /api/questionnaires/{id}/responses — входящие отклики своей анкеты.
    public async Task<IReadOnlyList<ResponseDto>> GetQuestionnaireResponsesAsync(
        int questionnaireId,
        CancellationToken ct = default)
    {
        using var request = CreateAuthorizedRequest(HttpMethod.Get, $"api/questionnaires/{questionnaireId}/responses");
        using var response = await _http.SendAsync(request, ct);

        if (response.StatusCode == HttpStatusCode.Unauthorized) // 401 — токен истёк или невалиден
            throw new UnauthorizedAccessException("Сессия истекла, войдите заново");

        if (response.StatusCode == HttpStatusCode.NotFound) // 404 — анкеты нет или она не твоя
            throw new HttpRequestException("Анкета не найдена или недоступна");

        response.EnsureSuccessStatusCode();

        var list = await response.Content.ReadFromJsonAsync<List<ResponseDto>>(ct);
        return list ?? new List<ResponseDto>();
    }

    // POST /api/responses/{id}/accept — принять отклик; возвращает id созданного личного чата.
    public async Task<int> AcceptResponseAsync(int responseId, CancellationToken ct = default)
    {
        using var request = CreateAuthorizedRequest(HttpMethod.Post, $"api/responses/{responseId}/accept");
        using var response = await _http.SendAsync(request, ct);

        if (response.StatusCode == HttpStatusCode.Unauthorized) // 401 — токен истёк или невалиден
            throw new UnauthorizedAccessException("Сессия истекла, войдите заново");

        if (response.StatusCode == HttpStatusCode.NotFound) // 404 — отклика нет или он чужой
            throw new HttpRequestException("Отклик не найден или недоступен");

        if (response.StatusCode == HttpStatusCode.BadRequest) // 400 — например, отклик уже отклонён
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException($"Сервер отклонил действие: {body}");
        }

        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<AcceptResponseResult>(ct);
        return result?.ChatId ?? throw new HttpRequestException("Сервер вернул пустой ответ");
    }

    // POST /api/responses/{id}/decline — отклонить отклик (кандидату ничего не приходит).
    public async Task DeclineResponseAsync(int responseId, CancellationToken ct = default)
    {
        using var request = CreateAuthorizedRequest(HttpMethod.Post, $"api/responses/{responseId}/decline");
        using var response = await _http.SendAsync(request, ct);

        if (response.StatusCode == HttpStatusCode.Unauthorized) // 401 — токен истёк или невалиден
            throw new UnauthorizedAccessException("Сессия истекла, войдите заново");

        if (response.StatusCode == HttpStatusCode.NotFound) // 404 — отклика нет или он чужой
            throw new HttpRequestException("Отклик не найден или недоступен");

        if (response.StatusCode == HttpStatusCode.BadRequest) // 400 — например, отклик уже принят
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException($"Сервер отклонил действие: {body}");
        }

        response.EnsureSuccessStatusCode(); // 204 — отклонено
    }
}
