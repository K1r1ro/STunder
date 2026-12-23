namespace STunder.Shared;

// Запрос на создание анкеты: POST /api/questionnaires.
// Теги передаются названиями — сервер сам найдёт существующие или создаст новые.
public sealed record CreateQuestionnaireRequest(
    string Title,
    string? Description,
    DateOnly? Deadline,
    string? EventName,
    IReadOnlyList<string>? Tags);

// Анкета в ответах сервера (создание и список «Мои анкеты»).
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
