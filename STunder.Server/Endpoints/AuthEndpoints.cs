using System.Globalization;
using System.Security.Claims;
using STunder.Shared;

namespace STunder.Server.Endpoints;

internal static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/login", async (LoginRequest request, JournalClient journal, JwtIssuer jwt, CancellationToken ct) => //регистрация
        {
            if (string.IsNullOrWhiteSpace(request.Login) || string.IsNullOrWhiteSpace(request.Password)) // проверка пустых полей
                return Results.BadRequest(new { error = "Введите логин и пароль" });

            try
            {
                var session = await journal.LoginAsync(request.Login, request.Password, ct); /// вошли в журнал, получили JournalLogin
                var info = await journal.GetUserInfoAsync(session.AccessToken, ct); // с этим токеном получаем профиль

                var (last, first, middle) = PersonName.SplitFullName(info.FullName); //Разбор ФИО

                var profile = new UserProfileDto( /// Сборка профиля 
                    JournalId: info.StudentId,
                    LastName: last,
                    FirstName: first,
                    MiddleName: middle,
                    Gender: info.Gender,
                    Age: info.Age,
                    BirthDate: info.Birthday,
                    Group: info.GroupName,
                    Cohort: info.StreamName,
                    Branch: session.CityData?.Prefix,
                    AvatarUrl: info.Photo);

                var token = jwt.Issue(profile, DateTime.UtcNow);
                return Results.Ok(new LoginResponse(token, profile));
            }
            catch (JournalCredentialsException) // неверный пароль или логин
            {
                return Results.Json(new { error = "Неверный логин или пароль журнала" },
                    statusCode: StatusCodes.Status401Unauthorized);
            }
        });
      
        app.MapPost("/api/auth/logout", () => Results.NoContent());// Эндпоинт выхода: POST /api/auth/logout

        app.MapGet("/api/me", (ClaimsPrincipal user) =>
        {
            static string? NullIfEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;

            static DateOnly? ParseBirthDate(string? value) =>
                DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                    ? date
                    : null;

            var profile = new UserProfileDto( /// Сборка профиля из claims
                JournalId: long.TryParse(user.FindFirstValue("sub"), out var id) ? id : 0,
                LastName: user.FindFirstValue("last_name") ?? "",
                FirstName: user.FindFirstValue("first_name") ?? "",
                MiddleName: NullIfEmpty(user.FindFirstValue("middle_name")),
                Gender: int.TryParse(user.FindFirstValue("gender"), out var gender) ? gender : null,
                Age: int.TryParse(user.FindFirstValue("age"), out var age) ? age : null,
                BirthDate: ParseBirthDate(user.FindFirstValue("birth_date")),
                Group: NullIfEmpty(user.FindFirstValue("group")),
                Cohort: NullIfEmpty(user.FindFirstValue("cohort")),
                Branch: NullIfEmpty(user.FindFirstValue("branch")),
                AvatarUrl: NullIfEmpty(user.FindFirstValue("avatar")));

            return Results.Ok(profile);
        }).RequireAuthorization(); //  

        return app;
    }
}