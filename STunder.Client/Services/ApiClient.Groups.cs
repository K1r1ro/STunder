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
    // POST /api/questionnaires — создать анкету.
    public async Task<QuestionnaireDto> CreateQuestionnaireAsync(
        CreateQuestionnaireRequest request,
        CancellationToken ct = default)
    {
        using var httpRequest = CreateAuthorizedRequest(HttpMethod.Post, "api/questionnaires");
        httpRequest.Content = JsonContent.Create(request);

        using var response = await _http.SendAsync(httpRequest, ct);

        if (response.StatusCode == HttpStatusCode.Unauthorized) // 401 — токен истёк или невалиден
            throw new UnauthorizedAccessException("Сессия истекла, войдите заново");

        if (response.StatusCode == HttpStatusCode.BadRequest) // 400 — сервер отклонил поля
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException($"Сервер отклонил анкету: {body}");
        }

        response.EnsureSuccessStatusCode();

        var created = await response.Content.ReadFromJsonAsync<QuestionnaireDto>(ct);
        return created ?? throw new HttpRequestException("Сервер вернул пустой ответ");
    }

    // PUT /api/questionnaires/{id} — отредактировать свою анкету.
    public async Task<QuestionnaireDto> UpdateQuestionnaireAsync(
        int id,
        UpdateQuestionnaireRequest request,
        CancellationToken ct = default)
    {
        using var httpRequest = CreateAuthorizedRequest(HttpMethod.Put, $"api/questionnaires/{id}");
        httpRequest.Content = JsonContent.Create(request);

        using var response = await _http.SendAsync(httpRequest, ct);

        if (response.StatusCode == HttpStatusCode.Unauthorized) // 401 — токен истёк или невалиден
            throw new UnauthorizedAccessException("Сессия истекла, войдите заново");

        if (response.StatusCode == HttpStatusCode.NotFound) // 404 — анкеты нет или она не твоя
            throw new HttpRequestException("Анкета не найдена или недоступна");

        if (response.StatusCode == HttpStatusCode.BadRequest) // 400 — сервер отклонил поля
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException($"Сервер отклонил анкету: {body}");
        }

        response.EnsureSuccessStatusCode();

        var updated = await response.Content.ReadFromJsonAsync<QuestionnaireDto>(ct);
        return updated ?? throw new HttpRequestException("Сервер вернул пустой ответ");
    }

    // DELETE /api/questionnaires/{id} — удалить свою анкету (мягко, чаты скрываются).
    public async Task DeleteQuestionnaireAsync(int id, CancellationToken ct = default)
    {
        using var request = CreateAuthorizedRequest(HttpMethod.Delete, $"api/questionnaires/{id}");
        using var response = await _http.SendAsync(request, ct);

        if (response.StatusCode == HttpStatusCode.Unauthorized) // 401 — токен истёк или невалиден
            throw new UnauthorizedAccessException("Сессия истекла, войдите заново");

        if (response.StatusCode == HttpStatusCode.NotFound) // 404 — анкеты нет или она не твоя
            throw new HttpRequestException("Анкета не найдена или недоступна");

        response.EnsureSuccessStatusCode(); // 204 — удалено
    }

    // GET /api/questionnaires/my — анкеты текущего пользователя.
    public async Task<IReadOnlyList<QuestionnaireDto>> GetMyQuestionnairesAsync(
        CancellationToken ct = default)
    {
        using var request = CreateAuthorizedRequest(HttpMethod.Get, "api/questionnaires/my");
        using var response = await _http.SendAsync(request, ct);

        if (response.StatusCode == HttpStatusCode.Unauthorized)
            throw new UnauthorizedAccessException("Сессия истекла, войдите заново");

        response.EnsureSuccessStatusCode();

        var list = await response.Content.ReadFromJsonAsync<List<QuestionnaireDto>>(ct);
        return list ?? new List<QuestionnaireDto>();
    }

    // GET /api/tags — существующие теги для подсказок в форме.
    public async Task<IReadOnlyList<string>> GetTagsAsync(CancellationToken ct = default)
    {
        using var request = CreateAuthorizedRequest(HttpMethod.Get, "api/tags");
        using var response = await _http.SendAsync(request, ct);

        if (response.StatusCode == HttpStatusCode.Unauthorized)
            throw new UnauthorizedAccessException("Сессия истекла, войдите заново");

        response.EnsureSuccessStatusCode();

        var tags = await response.Content.ReadFromJsonAsync<List<string>>(ct);
        return tags ?? new List<string>();
    }
}
