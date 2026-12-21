# STunder — схема базы данных

Документ фиксирует модель данных для MySQL 8.4. Это **источник правды** для сервера, EF-моделей, миграций и сидов. Если код расходится с этим документом — правим код, а не документ.

Связанные документы:

- `docs/matching.md` — правила ленты, откликов и мэтчинга;
- `docs/architecture.md` — общая архитектура;
- `docs/traceability.md` — трассировка требований.

---

## 1. Общие решения

| Решение | Значение |
|---|---|
| СУБД | MySQL 8.4, InnoDB |
| Кодировка | `utf8mb4`, collation `utf8mb4_0900_ai_ci` |
| Порт по умолчанию | `3306` (переопределяется через `.env`) |
| Имена таблиц/колонок | `snake_case` |
| Время | UTC, `DATETIME(6)` |
| Идентификаторы | `BIGINT AUTO_INCREMENT` |
| Удаление | мягкое (`is_deleted`), физически данные не удаляем |
| Refresh-токены | пока **не делаем**, только в roadmap |
| Личный чат | создаётся внутри группы, `chats.group_id NOT NULL` |
| Кик из группы | личный чат скрывается у обоих, история остаётся в БД |

Важно: `group` — зарезервированное слово MySQL. Колонку с названием учебной группы называем `group_name`, а не `group`.

---

## 2. Список таблиц

| Таблица | Назначение |
|---|---|
| `users` | профиль пользователя из журнала |
| `tags` | справочник тегов |
| `user_tags` | теги пользователя (0–5) |
| `questionnaires` | анкеты, которые показываются в ленте |
| `questionnaire_tags` | теги анкеты (1–10) |
| `responses` | лайки, пропуски и решения владельца |
| `groups` | команда/группа, созданная по анкете |
| `group_members` | участники группы |
| `chats` | личные и групповые чаты |
| `chat_participants` | участники личных чатов |
| `messages` | сообщения |
| `notifications` | уведомления |

`refresh_tokens` в текущую схему **не входит** — см. раздел 10.

Порядок создания для сырого SQL: `users` → `tags` → `user_tags` → `questionnaires` → `questionnaire_tags` → `groups` → `chats` → `chat_participants` → `responses` → `messages` → `notifications`. `responses` ссылается на `chats`, поэтому создаётся после них; EF такие зависимости разрешает сам.

---

## 3. Пользователи и теги

### 3.1. `users`

Профиль студента/преподавателя. Данные приходят из журнала при входе; пароль журнала не хранится.

| Поле | Тип | Ограничения | Комментарий |
|---|---|---|---|
| `id` | `BIGINT` | PK, AUTO_INCREMENT | внутренний id |
| `user_journal_id` | `BIGINT` | NOT NULL, UNIQUE | `student_id` из журнала |
| `role` | `VARCHAR(16)` | NOT NULL, DEFAULT `'student'` | `student` / `teacher` / `admin` |
| `last_name` | `VARCHAR(50)` | NOT NULL | фамилия |
| `first_name` | `VARCHAR(50)` | NOT NULL | имя |
| `middle_name` | `VARCHAR(50)` | NULL | отчество может отсутствовать |
| `gender` | `TINYINT` | NULL | `0` / `1` / `2`, как в журнале |
| `birth_date` | `DATE` | NULL | дата рождения |
| `group_name` | `VARCHAR(32)` | NULL | учебная группа, например `9/3-РПО-24/1` |
| `cohort` | `VARCHAR(50)` | NULL | поток, например `Колледж Осень 2024` |
| `branch` | `VARCHAR(50)` | NULL | филиал, например `chit_coll` |
| `avatar_url` | `VARCHAR(500)` | NULL | ссылка на фото |
| `description` | `TEXT` | NULL | «о себе» |
| `is_online` | `BOOLEAN` | NOT NULL, DEFAULT `FALSE` | присутствие |
| `last_seen_at` | `DATETIME(6)` | NULL | последняя активность |
| `created_at` | `DATETIME(6)` | NOT NULL, DEFAULT `CURRENT_TIMESTAMP(6)` | когда создан |
| `updated_at` | `DATETIME(6)` | NOT NULL, DEFAULT `CURRENT_TIMESTAMP(6)` ON UPDATE | когда обновлён |

Индексы:

- `UNIQUE (user_journal_id)`;
- `INDEX (group_name)`;
- `INDEX (is_online)`.

Почему так:

- `user_journal_id` уникален: один студент — одна запись, повторный вход обновляет профиль, а не создаёт дубль;
- `group_name VARCHAR(32)`: реальная группа `9/3-РПО-24/1` — 12 символов, `char(10)` её обрежет;
- `gender TINYINT`, а не `BOOLEAN`: журнал отдаёт целое число;
- `birth_date` и `middle_name` nullable: журнал может их не вернуть;
- `age` не храним: возраст считается из `birth_date` и не устаревает.

### 3.2. `tags`

| Поле | Тип | Ограничения |
|---|---|---|
| `id` | `BIGINT` | PK, AUTO_INCREMENT |
| `name` | `VARCHAR(50)` | NOT NULL, UNIQUE |
| `created_at` | `DATETIME(6)` | NOT NULL, DEFAULT `CURRENT_TIMESTAMP(6)` |

`UNIQUE (name)` при collation `utf8mb4_0900_ai_ci` означает, что `C#` и `c#` — один и тот же тег.

### 3.3. `user_tags`

| Поле | Тип | Ограничения |
|---|---|---|
| `user_id` | `BIGINT` | NOT NULL, FK → `users.id` |
| `tag_id` | `BIGINT` | NOT NULL, FK → `tags.id` |
| `created_at` | `DATETIME(6)` | NOT NULL, DEFAULT `CURRENT_TIMESTAMP(6)` |

- PK: `(user_id, tag_id)`;
- FK `user_id` → `users.id` `ON DELETE CASCADE`;
- FK `tag_id` → `tags.id` `ON DELETE CASCADE`;
- `INDEX (tag_id)`.

Ограничение «0–5 тегов» проверяется в сервисе, не в БД: это бизнес-правило, а не целостность.

---

## 4. Анкеты

### 4.1. `questionnaires`

| Поле | Тип | Ограничения | Комментарий |
|---|---|---|---|
| `id` | `BIGINT` | PK, AUTO_INCREMENT | |
| `owner_id` | `BIGINT` | NOT NULL, FK → `users.id` | автор анкеты |
| `title` | `VARCHAR(120)` | NOT NULL | название |
| `description` | `TEXT` | NOT NULL | описание |
| `status` | `VARCHAR(16)` | NOT NULL, DEFAULT `'open'` | `open` / `closed` |
| `team_needed` | `SMALLINT` | NOT NULL, DEFAULT `1` | сколько **дополнительно** нужно людей, не считая владельца |
| `team_filled` | `SMALLINT` | NOT NULL, DEFAULT `0` | сколько уже принято, не считая владельца |
| `deadline` | `DATE` | NULL | до какого числа идёт набор |
| `created_at` | `DATETIME(6)` | NOT NULL, DEFAULT `CURRENT_TIMESTAMP(6)` | для оценки свежести |
| `updated_at` | `DATETIME(6)` | NOT NULL, DEFAULT `CURRENT_TIMESTAMP(6)` ON UPDATE | |
| `closed_at` | `DATETIME(6)` | NULL | когда закрыта |

Ограничения:

- `CHECK (team_needed >= 1)`;
- `CHECK (team_filled >= 0)`;
- `CHECK (team_filled <= team_needed)`;
- `CHECK (status IN ('open', 'closed'))`.

Индексы:

- `INDEX (owner_id)`;
- `INDEX (status, deadline)`;
- `INDEX (created_at)`.

Почему так:

- `status` нужен для фильтра F2;
- `deadline` — для F3;
- `team_filled` / `team_needed` — для F4 и оценки недобора `C`;
- `created_at` — для оценки свежести `F`;
- `owner_id` — для F1 (свои анкеты не показываем).

### 4.2. `questionnaire_tags`

| Поле | Тип | Ограничения |
|---|---|---|
| `questionnaire_id` | `BIGINT` | NOT NULL, FK → `questionnaires.id` |
| `tag_id` | `BIGINT` | NOT NULL, FK → `tags.id` |
| `created_at` | `DATETIME(6)` | NOT NULL, DEFAULT `CURRENT_TIMESTAMP(6)` |

- PK: `(questionnaire_id, tag_id)`;
- FK `questionnaire_id` → `questionnaires.id` `ON DELETE CASCADE`;
- FK `tag_id` → `tags.id` `ON DELETE CASCADE`;
- `INDEX (tag_id)`.

Ограничение «1–10 тегов» проверяется в сервисе.

---

## 5. Отклики

### 5.1. `responses`

Одна строка — одно решение конкретного пользователя по конкретной анкете.

| Поле | Тип | Ограничения | Комментарий |
|---|---|---|---|
| `id` | `BIGINT` | PK, AUTO_INCREMENT | |
| `questionnaire_id` | `BIGINT` | NOT NULL, FK → `questionnaires.id` | на какую анкету |
| `candidate_id` | `BIGINT` | NOT NULL, FK → `users.id` | кто откликнулся |
| `status` | `VARCHAR(16)` | NOT NULL | `pending` / `accepted` / `rejected` / `skipped` |
| `created_at` | `DATETIME(6)` | NOT NULL, DEFAULT `CURRENT_TIMESTAMP(6)` | когда лайк/пропуск |
| `decided_at` | `DATETIME(6)` | NULL | когда владелец принял решение |
| `chat_id` | `BIGINT` | NULL, FK → `chats.id` | чат, созданный при `accepted` |

Ограничения:

- `UNIQUE (questionnaire_id, candidate_id)` — один пользователь и одна анкета = одно решение;
- `UNIQUE (chat_id)` — один чат на один принятый отклик;
- `CHECK (status IN ('pending', 'accepted', 'rejected', 'skipped'))`.

Индексы:

- `INDEX (questionnaire_id, status)`;
- `INDEX (candidate_id, status)`;
- `INDEX (chat_id)`.

Статусы:

| Статус | Кто ставит | Что значит |
|---|---|---|
| `pending` | кандидат нажал «лайк» | ждёт решения владельца |
| `skipped` | кандидат нажал «пропустить» | анкета больше не показывается |
| `accepted` | владелец принял | мэтч, кандидат добавлен в группу, создан чат |
| `rejected` | владелец отказал | повторный отклик по этой анкете запрещён |

`UNIQUE (questionnaire_id, candidate_id)` не даёт лайкнуть дважды и обойти отказ повторным откликом.

---

## 6. Группы и чаты

### 6.1. `groups`

Группа — команда, созданная по анкете. Одна анкета — одна группа.

| Поле | Тип | Ограничения | Комментарий |
|---|---|---|---|
| `id` | `BIGINT` | PK, AUTO_INCREMENT | |
| `questionnaire_id` | `BIGINT` | NOT NULL, UNIQUE, FK → `questionnaires.id` | по какой анкете |
| `title` | `VARCHAR(120)` | NOT NULL | название команды |
| `created_at` | `DATETIME(6)` | NOT NULL, DEFAULT `CURRENT_TIMESTAMP(6)` | |
| `is_deleted` | `BOOLEAN` | NOT NULL, DEFAULT `FALSE` | мягкое удаление |

Индексы:

- `UNIQUE (questionnaire_id)`;
- `INDEX (is_deleted)`.

Группа создаётся при первом принятом отклике. Владелец анкеты становится владельцем группы.

### 6.2. `group_members`

| Поле | Тип | Ограничения | Комментарий |
|---|---|---|---|
| `group_id` | `BIGINT` | NOT NULL, FK → `groups.id` | |
| `user_id` | `BIGINT` | NOT NULL, FK → `users.id` | |
| `role` | `VARCHAR(16)` | NOT NULL, DEFAULT `'member'` | `owner` / `member` |
| `joined_at` | `DATETIME(6)` | NOT NULL, DEFAULT `CURRENT_TIMESTAMP(6)` | |

- PK: `(group_id, user_id)`;
- FK `group_id` → `groups.id` `ON DELETE CASCADE`;
- FK `user_id` → `users.id` `ON DELETE CASCADE`;
- `INDEX (user_id)`;
- `CHECK (role IN ('owner', 'member'))`.

Кик из группы — это удаление строки из `group_members`. Сообщения и чаты при этом **не удаляются**.

### 6.3. `chats`

| Поле | Тип | Ограничения | Комментарий |
|---|---|---|---|
| `id` | `BIGINT` | PK, AUTO_INCREMENT | |
| `group_id` | `BIGINT` | NOT NULL, FK → `groups.id` | личный чат тоже привязан к группе |
| `type` | `VARCHAR(16)` | NOT NULL | `personal` / `group` |
| `title` | `VARCHAR(120)` | NULL | для группового чата; у личного может быть NULL |
| `direct_key` | `VARCHAR(64)` | NULL, UNIQUE | для личного чата: `group_id:minUserId:maxUserId`; у группового NULL |
| `created_at` | `DATETIME(6)` | NOT NULL, DEFAULT `CURRENT_TIMESTAMP(6)` | |
| `is_deleted` | `BOOLEAN` | NOT NULL, DEFAULT `FALSE` | мягкое удаление |

Ограничения:

- `CHECK (type IN ('personal', 'group'))`;
- `UNIQUE (direct_key)` — не даёт создать два личных чата на одну пару в одной группе.

Индексы:

- `INDEX (group_id, type)`;
- `INDEX (is_deleted)`.

`direct_key` заполняется сервером только для `type = 'personal'`:

```
group_id:min(user1, user2):max(user1, user2)
```

Для групповых чатов `direct_key = NULL`. MySQL допускает несколько `NULL` в UNIQUE-индексе, поэтому групповым чатам это не мешает.

### 6.4. `chat_participants`

Участники **личных** чатов. Для групповых чатов участники определяются через `group_members`.

| Поле | Тип | Ограничения |
|---|---|---|
| `chat_id` | `BIGINT` | NOT NULL, FK → `chats.id` |
| `user_id` | `BIGINT` | NOT NULL, FK → `users.id` |
| `joined_at` | `DATETIME(6)` | NOT NULL, DEFAULT `CURRENT_TIMESTAMP(6)` |

- PK: `(chat_id, user_id)`;
- FK `chat_id` → `chats.id` `ON DELETE CASCADE`;
- FK `user_id` → `users.id` `ON DELETE CASCADE`;
- `INDEX (user_id)`.

У личного чата должно быть ровно две строки. Это проверяет сервис при создании.

---

## 7. Сообщения и уведомления

### 7.1. `messages`

| Поле | Тип | Ограничения | Комментарий |
|---|---|---|---|
| `id` | `BIGINT` | PK, AUTO_INCREMENT | |
| `chat_id` | `BIGINT` | NOT NULL, FK → `chats.id` | |
| `sender_id` | `BIGINT` | NOT NULL, FK → `users.id` | |
| `text` | `TEXT` | NOT NULL | |
| `sent_at` | `DATETIME(6)` | NOT NULL, DEFAULT `CURRENT_TIMESTAMP(6)` | |
| `edited_at` | `DATETIME(6)` | NULL | когда изменено |
| `is_deleted` | `BOOLEAN` | NOT NULL, DEFAULT `FALSE` | мягкое удаление |

- FK `chat_id` → `chats.id` `ON DELETE CASCADE`;
- FK `sender_id` → `users.id` `ON DELETE RESTRICT`;
- `INDEX (chat_id, sent_at)`;
- `INDEX (sender_id)`.

Проверка «отправитель — участник чата» делается в сервисе перед вставкой.

### 7.2. `notifications`

| Поле | Тип | Ограничения | Комментарий |
|---|---|---|---|
| `id` | `BIGINT` | PK, AUTO_INCREMENT | |
| `user_id` | `BIGINT` | NOT NULL, FK → `users.id` | получатель |
| `type` | `VARCHAR(32)` | NOT NULL | `response`, `match`, `message`, ... |
| `payload` | `JSON` | NOT NULL | данные уведомления |
| `is_read` | `BOOLEAN` | NOT NULL, DEFAULT `FALSE` | прочитано |
| `created_at` | `DATETIME(6)` | NOT NULL, DEFAULT `CURRENT_TIMESTAMP(6)` | |

- FK `user_id` → `users.id` `ON DELETE CASCADE`;
- `INDEX (user_id, is_read, created_at)`.

---

## 8. Как схема поддерживает ленту

Лента показывает анкеты по правилам из `matching.md`.

### 8.1. Фильтры

| Фильтр | Условие в БД |
|---|---|
| F1 — не своя анкета | `questionnaires.owner_id <> :me` |
| F2 — набор открыт | `questionnaires.status = 'open'` |
| F3 — срок не истёк | `deadline IS NULL OR deadline >= CURDATE()` |
| F4 — команда не укомплектована | `team_filled < team_needed` |
| F5 — нет решения пользователя | `NOT EXISTS (SELECT 1 FROM responses WHERE questionnaire_id = q.id AND candidate_id = :me)` |
| Общий тег | `EXISTS (SELECT 1 FROM questionnaire_tags qt JOIN user_tags ut ON ut.tag_id = qt.tag_id WHERE qt.questionnaire_id = q.id AND ut.user_id = :me)` |

Если у пользователя нет тегов — показываем все анкеты, прошедшие F1–F5, по свежести (как описано в `matching.md`).

### 8.2. Оценка

```
P = |теги пользователя ∩ теги анкеты| / |теги анкеты|
F = max(0, 1 − дней_с_создания / 30)
C = 1 − team_filled / team_needed
S = 100 × (0.70·P + 0.20·F + 0.10·C)
```

Для этого в схеме есть:

- `questionnaire_tags` и `user_tags` — для `P`;
- `questionnaires.created_at` — для `F`;
- `questionnaires.team_filled` и `team_needed` — для `C`.

---

## 9. Правила чатов

### 9.1. Создание личного чата

При принятии отклика (`responses.status = 'accepted'`) в одной транзакции:

1. добавить кандидата в `group_members` (если группы ещё нет — создать `groups`);
2. увеличить `questionnaires.team_filled` на 1;
3. создать `chats` с `type = 'personal'`, `group_id = группа анкеты`;
4. заполнить `direct_key`;
5. добавить две строки в `chat_participants`: владелец и кандидат;
6. записать `chat_id` в `responses`;
7. если `team_filled >= team_needed`, закрыть анкету: `status = 'closed'`, `closed_at = NOW()`.

### 9.2. Доступ к личному чату

Пользователь может читать и писать, если одновременно:

- есть в `chat_participants` этого чата;
- есть в `group_members` группы этого чата;
- `chats.is_deleted = FALSE`;
- `groups.is_deleted = FALSE`.

Если человека кикнули из группы, второго условия нет — чат скрывается у обоих, отправка запрещена. История (`messages`) остаётся в БД.

Если человека вернуть в группу — он снова есть в `group_members`, и чат снова доступен. `chat_participants` и сообщения при кике не удаляются.

### 9.3. Групповой чат

- `chats.type = 'group'`;
- участники — все, кто есть в `group_members` группы;
- доступ проверяется по `group_members`, `groups.is_deleted` и `chats.is_deleted`.

### 9.4. Удаление

- группа удаляется мягко: `groups.is_deleted = TRUE`; все её чаты скрываются, история остаётся;
- чат удаляется мягко: `chats.is_deleted = TRUE`; сообщения остаются;
- сообщение удаляется мягко: `messages.is_deleted = TRUE`;
- физическое удаление групп, чатов и сообщений в MVP не используем.

---

## 10. Roadmap: refresh-токены

Сейчас «запомнить меня» **не реализуем**. JWT живёт 6 часов и хранится в памяти клиента. Пароль журнала не сохраняется.

Когда вернёмся к функции, добавим таблицу:

### `refresh_tokens` (не создавать сейчас)

| Поле | Тип | Ограничения |
|---|---|---|
| `id` | `BIGINT` | PK, AUTO_INCREMENT |
| `user_id` | `BIGINT` | NOT NULL, FK → `users.id` |
| `token_hash` | `CHAR(64)` | NOT NULL, UNIQUE, SHA-256 |
| `created_at` | `DATETIME(6)` | NOT NULL |
| `expires_at` | `DATETIME(6)` | NOT NULL |
| `revoked_at` | `DATETIME(6)` | NULL |
| `replaced_by_id` | `BIGINT` | NULL, FK → `refresh_tokens.id` |

До этого момента в коде не должно быть ни таблицы, ни эндпоинта `/api/auth/refresh`.

---

## 11. Что переделать в текущей ветке Вовы

Текущая ветка `VolodyPRO2008` сделана по старой модели `Projects/Groups`. Привести к этому документу:

1. `Projects` → `questionnaires`;
2. `Project_tags` → `questionnaire_tags`;
3. добавить `responses`;
4. добавить `chats.type`, `chat_participants`, `direct_key`;
5. `Groups` оставить, но использовать как команду по анкете, а не как «личный чат с `is_personal`»;
6. убрать `Groups.IsPersonal` и создание личного чата через фиктивную группу;
7. поправить `users`: `group_name`, `gender`, `birth_date`, `middle_name`, `user_journal_id`;
8. добавить `UNIQUE` на `tags.name` и `users.user_journal_id`;
9. `Refresh_tokens` **не добавлять**;
10. `STunder.Data` перенести в `STunder.Server` или подключить к `STunder.slnx` и сослаться из сервера;
11. пароли и порт — в `.env`, порт по умолчанию `3306`;
12. `ProjectScenario` пока не удалять, но в сервер не тащить: после перехода на новую схему переписать или убрать.

---

## 12. Порядок внедрения

1. Вова присылает модели и схему **без миграции**.
2. Сверяем с этим документом.
3. После «ок» — генерируем миграцию и применяем к MySQL.
4. Сервер подключает `AppDbContext`, сохраняет пользователя при входе, читает `/api/me` из БД.
5. Проверяем цепочку: Docker → миграция → вход → запись в `users` → `/api/me`.
6. Дальше — анкеты, лента, отклики, чаты.
