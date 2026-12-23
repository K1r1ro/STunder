namespace STunder.Shared;

// Черновой контракт входа. Уточняется при реализации авторизации.
public sealed record LoginRequest(string Login, string Password); //то, что клиент присылает: логин и пароль журнала

public sealed record UserProfileDto(
    long JournalId,
    string LastName,
    string FirstName,
    string? MiddleName,
    int? Gender,
    int? Age,
    DateOnly? BirthDate,
    string? Group,
    string? Cohort,
    string? Branch,    //  city_data.prefix из журнала, в БД — branch
    string? AvatarUrl, //  photo из журнала, в БД — avatar_url
    string? Description,             // «О себе» — хранится только в БД
    IReadOnlyList<string> Tags);     // навыки — UserTags → Tag.NameTag

// Запрос на редактирование профиля: PUT /api/me.
// Меняются только поля приложения — «О себе» и навыки.
// Теги передаются названиями: существующие переиспользуются, новые создаются.
public sealed record UpdateProfileRequest(
    string? Description,
    IReadOnlyList<string>? Tags);

public sealed record LoginResponse(string AccessToken, UserProfileDto User); //то, что сервер возвращает