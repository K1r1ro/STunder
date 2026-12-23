using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using STunder.Shared;

namespace STunder.Client.Services;

public partial class ApiClient
{
    // PUT /api/me — сохранить «О себе» и навыки.
    public async Task<UserProfileDto> UpdateProfileAsync(
        UpdateProfileRequest request,
        CancellationToken ct = default)
    {
        using var httpRequest = CreateAuthorizedRequest(HttpMethod.Put, "api/me");
        httpRequest.Content = JsonContent.Create(request);

        using var response = await _http.SendAsync(httpRequest, ct);

        if (response.StatusCode == HttpStatusCode.Unauthorized) // 401 — токен истёк или невалиден
            throw new UnauthorizedAccessException("Сессия истекла, войдите заново");

        if (response.StatusCode == HttpStatusCode.BadRequest) // 400 — сервер отклонил поля
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException($"Сервер отклонил профиль: {body}");
        }

        response.EnsureSuccessStatusCode();

        var profile = await response.Content.ReadFromJsonAsync<UserProfileDto>(ct);
        return profile ?? throw new HttpRequestException("Сервер вернул пустой ответ");
    }
}
