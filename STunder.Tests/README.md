# STunder.Tests — программа тестирования приложения и БД

Проект xUnit-тестов для `STunder.Data` (EF Core + MySQL) и `STunder.Server` (Minimal API).
Проверяет три уровня: модульную логику, реальную БД MySQL и HTTP-API приложения целиком.

## Быстрый запуск

Нужны:
- .NET SDK 10 (проект `net10.0`);
- запущенный MySQL 8.4 из `db/docker-compose.yml` на `127.0.0.1:3308`
  (контейнер `stunder-db-mysql`, пользователь `root` / пароль `root`).

```powershell
# из корня репозитория STunder
docker ps --filter "name=stunder-db-mysql"

# если контейнер остановлен:
docker start stunder-db-mysql
# или поднять весь compose из корня:
# docker compose -f db\docker-compose.yml up -d

# все тесты (59 шт.)
dotnet test STunder.Tests\STunder.Tests.csproj

# то же через удобный скрипт
powershell -ExecutionPolicy Bypass -File .\STunder.Tests\run-tests.ps1
```

Запуск отдельных групп через скрипт:

```powershell
powershell -ExecutionPolicy Bypass -File .\STunder.Tests\run-tests.ps1 -Suite unit   # только модульные, БД не нужна
powershell -ExecutionPolicy Bypass -File .\STunder.Tests\run-tests.ps1 -Suite db     # схема, сид, бизнес-сценарии
powershell -ExecutionPolicy Bypass -File .\STunder.Tests\run-tests.ps1 -Suite api    # HTTP API + реальный сервер
powershell -ExecutionPolicy Bypass -File .\STunder.Tests\run-tests.ps1 -List         # список тестов
```

Напрямую через `dotnet test`:

```powershell
dotnet test STunder.Tests\STunder.Tests.csproj --filter "FullyQualifiedName~STunder.Tests.Unit"
dotnet test STunder.Tests\STunder.Tests.csproj --filter "FullyQualifiedName~STunder.Tests.Integration"
dotnet test STunder.Tests\STunder.Tests.csproj --filter "FullyQualifiedName~ApiChatsTests"
```

## Что за тесты

### 1. Модульные тесты (`Unit/`, 16 шт., без БД и сети)

Быстрые тесты чистой логики сервера:

| Файл | Что проверяет |
|---|---|
| `PersonNameTests.cs` | `PersonName.SplitFullName`: null/пустая строка, 1–4 слова, лишние пробелы, отчество из нескольких слов. |
| `JwtIssuerTests.cs` | выпуск JWT: `sub`, ФИО и остальные claims, срок жизни 6 часов, issuer/audience, подпись; чужой ключ не проходит проверку. |
| `JournalClientTests.cs` | клиент внешнего журнала через подменённый `HttpMessageHandler`: тело запроса `auth/login`, разбор сессии и профиля, заголовок `Bearer`, коды 400/422 → `JournalCredentialsException`, 500 → ошибка HTTP. |

### 2. Интеграционные тесты БД (`Integration/`, БД `stunder_test_core`)

Работают с настоящим MySQL 8.4, но в отдельной временной базе `stunder_test_core`.
Она создаётся с нуля миграциями EF Core и заполняется `DbSeeder`.

| Файл | Что проверяет |
|---|---|
| `DatabaseSchemaTests.cs` | применены миграции (включая `AddQuestionnaireEventName`); есть все 10 таблиц; у `Questionnaires` есть колонка `event_name` (`varchar(100)`, nullable); уникальные индексы (`Users.UserJournalId`, `Tags.name_tag`, `Responses(questionnaire_id, candidate_id)`, `Group_members(group_id, user_id)`); правила `ON DELETE` у внешних ключей (`CASCADE`, `RESTRICT`, `SET NULL`). |
| `SeedDataTests.cs` | сид создаёт 8 пользователей, 16 тегов, 3 анкеты, 6 групп (3 общих + 3 личных), 15 сообщений, 3 отклика, 3 уведомления; повторный запуск сида идемпотентен; нет сирот; отправители сообщений — участники чатов; у всех групп есть владелец (`role = 1`); у личных чатов ровно 2 участника; у принятых откликов есть личный чат; `payload` уведомлений — валидный JSON; кириллица сохраняется, связи сущностей корректны. |
| `ScenarioTests.cs` | бизнес-сценарии `QuestionnaireScenario` в транзакции с откатом: создание анкеты с тегами, общим чатом и владельцем; валидация тегов/владельца; поиск существующих тегов без учёта регистра и создание новых; подбор анкет пользователю по тегам; принятие отклика (кандидат добавляется в общий чат, создаётся личный чат, повтор не плодит дубли); запрет принятия отклика не владельцем; отправка сообщения и обновление `LastMessageId`; запрет дубля участника; личный чат; идемпотентность `RunDemo`. |

Контекст для сценариев открывается в транзакции, которая в конце всегда откатывается (`ROLLBACK`),
поэтому демо-данные в тестовой БД не накапливаются.

### 3. Сквозные тесты API (`Integration/Api*.cs`, БД `stunder_test_api`)

Проверяют приложение целиком: тестовая сборка запускает реальный процесс `STunder.Server`
на случайном свободном порту, который смотрит в `stunder_test_api` и в фейковый журнал.
Перед каждым API-тестом база очищается (`TRUNCATE` + `DbSeeder.Seed`), чтобы данные были предсказуемы.
Запросы идут по HTTP с настоящей JWT-авторизацией.

| Файл | Что проверяет |
|---|---|
| `ApiAuthTests.cs` | `/health`; `/api/auth/login` (пустые поля, неверные данные, успешный вход, создание нового пользователя из журнала, обновление профиля и `IsOnline`); `/api/me` (с токеном и без); `/api/auth/logout` (переводит в offline). |
| `ApiFeedTests.cs` | лента `/api/feed`: фильтр по тегам, владельцу, статусу, сроку, филиалу; решения `like`/`skip`, скрытие анкеты после решения, статусы `pending`/`skipped`, защита от дублей; ошибки валидации, своей анкеты, несуществующей анкеты, без токена. |
| `ApiQuestionnairesTests.cs` | создание анкеты (нормализация строк, теги без дублей, общий чат и владелец, `event_name` в БД, `Location`); валидация всех полей и лимитов; `GET /api/questionnaires/my`; редактирование владельцем (синхронизация тегов и названия общего чата, удаление старых связей, статус, дедлайн, событие); запрет чужого редактирования (404); `GET /api/tags`. |
| `ApiChatsTests.cs` | список чатов `/api/chats` (только доступные, сортировка по последней активности, `IsOnline` и аватар для личных, правило «личный чат виден только участнику общего чата»); история сообщений (хронологический порядок, `limit`, `before`, ограничения, доступ); отправка сообщения (обрезка пробелов, лимит 2000, обновление `LastMessageId`, запреты для чужих/несуществующих чатов); участники чата с профилем и тегами. |

Фейковый журнал (`FakeJournalServer` в `IntegrationFixture.cs`) поднимается на Kestrel внутри тестового процесса
и отдаёт `POST /auth/login` и `GET /settings/user-info` для логинов `vetrov`, `orlov`, `lebedeva`, `novikov`, `testov`
(пароль `pass`). Так вход в приложение проверяется полностью, но без реального внешнего журнала и сети.

## Безопасность тестовых данных

- Тесты работают **только** с базами `stunder_test_core` и `stunder_test_api` на том же MySQL (`127.0.0.1:3308`).
- Основная БД `stunder` не используется и не изменяется.
- Имя любой изменяемой тестовой БД проверяется регулярным выражением `^stunder_test_[a-z0-9_]+$`;
  `DROP DATABASE` для других имён невозможен.
- В начале запуска тестовые БД пересоздаются, в конце — удаляются (если процесс убит, при следующем запуске пересоздадутся).
- Для `CREATE/DROP DATABASE` используется `root/root` из `db/docker-compose.yml`.
  Переопределить параметры подключения можно переменными окружения:
  `STUNDER_TEST_DB_HOST` (по умолчанию `127.0.0.1`), `STUNDER_TEST_DB_PORT` (`3308`),
  `STUNDER_TEST_DB_ROOT_USER` (`root`), `STUNDER_TEST_DB_ROOT_PASSWORD` (`root`).
- Тестовая БД создаётся по всем файлам миграций из `STunder.Data/Migrations`, включая ещё не закоммиченные.
  Если миграции в репозитории расходятся с моделью, тесты это покажут.
- SCENARIO-тесты БД откатывают свои изменения транзакцией; API-тесты пересоздают только `stunder_test_api`.

## Требования и ограничения

- Запускать тесты из корня репозитория `STunder` (рядом с `STunder.slnx`): фикстура ищет корень по `STunder.slnx`.
- Перед запуском `STunder.Server` собирается автоматически как зависимость тестового проекта.
- Сервер запускается на случайном порту `127.0.0.1`, фейковый журнал — тоже; внешние порты не занимаются.
- Проект `STunder.Tests` пока не добавлен в `STunder.slnx`; при желании:
  `dotnet sln STunder.slnx add STunder.Tests\STunder.Tests.csproj`.
- Если MySQL не запущен, интеграционные и API-тесты упадут с ошибкой подключения; модульные (`-Suite unit`) пройдут.

## Если тесты не проходят

1. Проверьте контейнер: `docker ps --filter "name=stunder-db-mysql"` — должен быть `healthy`, порт `3308->3306`.
2. Проверьте доступ root: `docker exec stunder-db-mysql mysql -uroot -proot -e "SELECT 1"`.
3. Если ошибка запуска `STunder.Server`, в тексте исключения будет лог процесса (`[out]`/`[err]`).
4. Конфликт `Build failed` с открытой Visual Studio: остановите отладку/пересборку и повторите `dotnet test`.