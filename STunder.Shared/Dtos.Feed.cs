namespace STunder.Shared;

// Карточка ленты — один элемент ответа GET /api/feed.
public sealed record FeedCardDto(
    int QuestionnaireId,
    string AuthorName,
    string AuthorGroup,
    string Title,
    string Description,
    IReadOnlyList<string> Tags,
    DateOnly? Deadline,
    string? EventName,
    string? AuthorAvatarUrl);       // аватар автора анкеты


public sealed record FeedDecisionRequest(string Decision);