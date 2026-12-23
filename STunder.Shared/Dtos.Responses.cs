namespace STunder.Shared;

// Входящий отклик на анкету (GET /api/questionnaires/{id}/responses).
public sealed record ResponseDto(
    int Id,
    int QuestionnaireId,
    string QuestionnaireTitle,
    long CandidateJournalId,        // Id кандидата из журнала (совпадает с UserProfileDto.JournalId)
    string CandidateName,           // «Имя Фамилия» — как в чатах
    string? AvatarUrl,
    string? Group,
    int? Age,
    string? Description,            // «О себе»
    IReadOnlyList<string> Tags,     // навыки кандидата
    string Status,                  // pending / accepted / declined
    DateTime CreatedAt,             // UTC
    DateTime? DecidedAt);           // UTC; null, пока отклик не принят и не отклонён

// Ответ на принятие отклика (POST /api/responses/{id}/accept).
public sealed record AcceptResponseResult(int ChatId); // id созданного личного чата
