namespace STunder.Shared;

// Запрос на создание анкеты: POST /api/questionnaires.
// Теги передаются названиями — сервер сам найдёт существующие или создаст новые.
public sealed record CreateQuestionnaireRequest(
    string Title,
    string? Description,
    DateOnly? Deadline,
    string? EventName,
    IReadOnlyList<string>? Tags);

// Запрос на редактирование анкеты: PUT /api/questionnaires/{id}.
public sealed record UpdateQuestionnaireRequest(
    string Title,
    string? Description,
    DateOnly? Deadline,
    string? EventName,
    string Status,                 // open / closed
    IReadOnlyList<string>? Tags);

// Анкета в ответах сервера (создание, редактирование и список «Мои анкеты»).
public sealed record QuestionnaireDto(
    int Id,
    string Title,
    string? Description,
    string Status,                 // open / closed
    DateOnly? Deadline,
    string? EventName,
    IReadOnlyList<string> Tags,
    int ResponsesCount,
    DateTime CreatedAt);
