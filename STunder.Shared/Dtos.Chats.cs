namespace STunder.Shared;

// Чат в списке чатов текущего пользователя (GET /api/chats).
// Id — это Id группы из таблицы Groups.
public sealed record ChatDto(
    int Id,
    string Type,                    // "group" — общий чат анкеты, "personal" — личный чат автора и кандидата
    string Title,
    int QuestionnaireId,
    string? LastMessageText,
    DateTime? LastMessageAt,        // UTC; null, если сообщений ещё нет
    string? LastMessageSenderName,
    bool IsOnline,
    string? AvatarUrl);             // аватар собеседника (personal) или null (group)

// Одно сообщение в чате (GET /api/chats/{id}/messages, POST /api/chats/{id}/messages).
public sealed record MessageDto(
    int Id,
    int ChatId,
    long SenderJournalId,           // Id автора из журнала (совпадает с UserProfileDto.JournalId)
    string SenderName,
    string Text,
    DateTime SentAt,                // UTC
    string? AvatarUrl);             // аватар автора сообщения

// Тело запроса на отправку сообщения.
public sealed record SendMessageRequest(string? Text);
