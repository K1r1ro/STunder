# STunder — база данных

Учебный проект: анкеты для поиска команды, теги, группы, личные и групповые чаты, сообщения и уведомления.

## Стек

- .NET 10
- EF Core 10
- MySQL 8.4 в Docker
- Провайдер: `MySql.EntityFrameworkCore` 10.0.12
- Дизайн-тайм пакет: `Microsoft.EntityFrameworkCore.Design` 10.0.16
- `dotnet-ef` 10.0.16

## Подключение к MySQL

| Параметр | Значение |
|---|---|
| Host | `127.0.0.1` |
| Port | `3308` |
| Database | `stunder` |
| User | `stunder` |
| Password | `stunder` |
| Root password | `root` |

Контейнер: `stunder-db-mysql`.

## Структура

```text
db/
  docker-compose.yml          MySQL 8.4 на порту 3308
  STunder.Db.slnx             решение
  src/STunder.Data/
    Models/                   сущности
    Data/AppDbContext.cs      маппинг EF Core
    Data/AppDbContextFactory.cs
    Data/DbSeeder.cs          сид через EF
    Data/ProjectScenario.cs   сценарий создания анкеты/группы/чата
    Migrations/               миграции EF
    Program.cs                запуск сида и сценария
  seed/                       SQL-дампы демо-данных
  scripts/                    setup / backup / restore / verify.sql
  backups/                    файлы бэкапов
```

## Быстрый старт

Из папки `db`:

```powershell
docker compose up -d
dotnet ef database update --project src\STunder.Data --startup-project src\STunder.Data
dotnet run --project src\STunder.Data\STunder.Data.csproj
```

Или одним скриптом:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\setup.ps1
```

С демо-сценарием (создаёт четвёртую анкету, группу, чат и личный чат):

```powershell
powershell -ExecutionPolicy Bypass -File scripts\setup.ps1 -Scenario
```

Или вручную:

```powershell
dotnet run --project src\STunder.Data\STunder.Data.csproj -- scenario
```

Сид идемпотентен: если в `Users` уже есть записи, повторно данные не добавляются. Демо-сценарий тоже не создаёт дубль: он ищет анкету по названию `Демо-анкета: команда для хакатона`.

## Проверка

Полный набор проверочных запросов лежит в `scripts\verify.sql` (только `SELECT`, база не меняется). В MySQL Workbench: `File -> Open SQL Script` -> `scripts\verify.sql` -> `Execute`. Скрипт начинается с `SET NAMES utf8mb4`, чтобы кириллица отображалась корректно, и содержит 12 блоков: подключение, таблицы, миграция, количества, группы, анкеты, чаты, сообщения, демо-сценарий, целостность связей, проверка кодировки, последние сообщения.

Через MySQL Workbench:

- Host: `127.0.0.1`
- Port: `3308`
- User: `stunder`
- Password: `stunder`
- Schema: `stunder`

Через CLI:

```powershell
docker exec stunder-db-mysql mysql --default-character-set=utf8mb4 -ustunder -pstunder stunder -e 'SELECT COUNT(*) AS users FROM Users; SELECT COUNT(*) AS groups_count FROM `Groups`;'
```

Важно: `Groups` и `group` — зарезервированные слова MySQL. В сыром SQL их нужно писать в обратных кавычках. Без `--default-character-set=utf8mb4` клиент может показать кириллицу как `?` — это проблема вывода клиента, а не данных.

## Таблицы

| Таблица | Назначение |
|---|---|
| `Users` | пользователи (данные из Journal + профиль) |
| `Tags` | справочник тегов |
| `User_tags` | теги пользователя (пользователь вводит сам) |
| `Projects` | анкеты |
| `Project_tags` | теги анкеты, они же «Ищем» |
| `Groups` | группы: групповые и личные чаты |
| `Group_members` | участники групп и их роли |
| `Chats` | чаты групп |
| `Messages` | сообщения |
| `Notifications` | уведомления, `payload` в JSON |

## Сценарий

1. Пользователь входит, выбирает свои теги (`User_tags`).
2. Пользователь создаёт анкету:
   - появляется `Projects` (владелец — `user_id`);
   - появляются `Project_tags` (теги анкеты / «Ищем»);
   - появляется `Groups` (`is_personal = 0`);
   - появляется `Chats` (`title` = название анкеты);
   - владелец добавляется в `Group_members` с `role = 1`.
3. Анкета показывается пользователю, если у него есть хотя бы один общий тег с анкетой.
4. Владелец добавляет человека в группу:
   - появляется `Group_members` с `role = 0`;
   - новый участник видит существующий чат группы.
5. Личный чат:
   - создаётся `Groups` с `is_personal = 1` и тем же `project_id`;
   - создаётся `Chats` с названием = имя собеседника;
   - в `Group_members` две строки: владелец (`role = 1`) и собеседник (`role = 0`).
6. Сообщение:
   - появляется `Messages`;
   - у чата обновляется `last_message_id`.
7. Уведомление:
   - появляется `Notifications` с JSON в `payload`.

## Демо-данные

Вымышленные пользователи: Ветров, Соколова, Орлов, Лебедева, Громова, Морозов, Белова, Новиков.

В сиде:

- 8 пользователей;
- 16 тегов;
- 3 анкеты;
- 3 групповых чата;
- 3 личных чата;
- сообщения и уведомления.

После запуска с `scenario` добавляется ещё одна анкета, группа, чат и личный чат.

## Бэкап и восстановление

Создать дамп:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\backup.ps1
```

Файл появится в `backups\stunder_YYYYMMDD_HHmmss.sql`.

Восстановить:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\restore.ps1 -File backups\stunder_YYYYMMDD_HHmmss.sql
```

Скрипт восстановления спрашивает подтверждение (`yes`). Без подтверждения данные не меняются.

Дамп создаётся с ключом `--databases`, поэтому внутри есть строки `CREATE DATABASE` и `USE` с именем `stunder`. Это значит: `restore.ps1` всегда восстанавливает именно в базу `stunder`, то есть перезаписывает её. Чтобы восстановить дамп в другую базу (например, для проверки), нужно убрать эти две строки и подать файл в `mysql` с именем целевой базы.

Проверено: дамп `backups\stunder_20261220_004335.sql` восстановлен во временную базу `stunder_restore_test`. Совпало всё: 11 таблиц, 12 внешних ключей, одинаковые `CHECKSUM TABLE` по всем 10 таблицам, 0 «сирот» по связям, кириллица в `utf8mb4` корректна. После проверки временная база удалена.

## SQL-дампы демо-данных

- `seed\01_demo_users.sql` — `Tags`, `Users`, `User_tags`;
- `seed\02_demo_groups.sql` — `Projects`, `Project_tags`, `Groups`, `Group_members`, `Chats`, `Messages`, `Notifications`.

Это снимки текущей заполненной базы (включая демо-анкету из сценария). Применять их нужно на пустую базу после миграций, иначе возможны конфликты первичных ключей.

## Миграции

Создать новую миграцию после изменения моделей:

```powershell
dotnet ef migrations add ИмяМиграции --project src\STunder.Data --startup-project src\STunder.Data
dotnet ef database update --project src\STunder.Data --startup-project src\STunder.Data
```

## Примечания

- `DateOnly` не используется: у MySQL-провайдера EF 10 с ним ошибка приведения типов. Даты — `DateTime`, тип колонки `date` задан через `HasColumnType("date")`.
- `Messages.SentAt` и `Chats.CreatedDate` — `datetime(6)`, чтобы хранить время.
- `Groups.MessageId` и `Chats.LastMessageId` — `int?` без внешнего ключа, чтобы не было циклических связей. В логике используется `Chats.LastMessageId`.
- `Users.group` — учебная группа из Journal, не путать с таблицей `Groups`.
- `Chats.Title` — до 80 символов, чтобы вмещалось название анкеты.
- `Projects.Title` — до 80, `Projects.Description` — до 2000.