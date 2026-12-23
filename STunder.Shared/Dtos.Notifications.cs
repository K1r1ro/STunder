namespace STunder.Shared;

// Уведомление в приложении (GET /api/notifications).
// Kind: "response" — новый отклик на анкету, "match" — взаимный отклик (чат создан), "message" — новое сообщение в чате.
public sealed record NotificationDto(
    int Id,
    string Kind,
    string Text,
    int? QuestionnaireId,           // к какой анкете ведёт уведомление (response / match)
    int? ResponseId,                // id отклика (response) — для кнопок «Принять» / «Отклонить»
    int? ChatId,                    // к какому чату ведёт уведомление (match / message)
    string? ChatTitle,              // название чата для текста «чат «...»» (message)
    bool IsRead,
    DateTime CreatedAt);            // UTC; по нему клиент пишет «5 минут назад» и делит на «Сегодня / Ранее»

// Сколько уведомлений ещё не прочитано (GET /api/notifications/unread-count).
public sealed record UnreadCountDto(int Count);
