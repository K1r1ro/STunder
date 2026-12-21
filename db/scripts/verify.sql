-- STunder: проверка базы после миграции и сида
-- Открыть в MySQL Workbench: File -> Open SQL Script -> этот файл -> Execute (Ctrl+Shift+Enter)

SET NAMES utf8mb4;

-- 0. Куда мы подключились
SELECT DATABASE() AS db, VERSION() AS mysql_version,
       @@character_set_client AS cs_client,
       @@character_set_connection AS cs_conn,
       @@character_set_results AS cs_results;

-- 1. Таблицы (ожидается 10 таблиц + __EFMigrationsHistory)
SELECT table_name, table_rows
FROM information_schema.tables
WHERE table_schema = 'stunder'
ORDER BY table_name;

-- 2. Миграция (ожидается 20261219153918_InitialCreate)
SELECT * FROM `__EFMigrationsHistory`;

-- 3. Количества (ожидается одна строка: 8 8 4 8 17 16 29 14 19 3)
SELECT
    (SELECT COUNT(*) FROM Users)          AS users,
    (SELECT COUNT(*) FROM `Groups`)       AS groups_all,
    (SELECT COUNT(*) FROM Projects)       AS projects,
    (SELECT COUNT(*) FROM Chats)          AS chats,
    (SELECT COUNT(*) FROM Messages)       AS messages,
    (SELECT COUNT(*) FROM Tags)           AS tags,
    (SELECT COUNT(*) FROM User_tags)      AS user_tags,
    (SELECT COUNT(*) FROM Project_tags)   AS project_tags,
    (SELECT COUNT(*) FROM Group_members)  AS group_members,
    (SELECT COUNT(*) FROM Notifications)  AS notifications;

-- 4. Групповые и личные группы (ожидается 4 и 4)
SELECT is_personal, COUNT(*) AS cnt
FROM `Groups`
GROUP BY is_personal
ORDER BY is_personal;

-- 5. Анкеты и владельцы (ожидается 4 строки, id 1..4)
SELECT p.id, p.title, CONCAT(u.last_name, ' ', u.first_name) AS owner, p.deadline
FROM Projects p
JOIN Users u ON u.id = p.user_id
ORDER BY p.id;

-- 6. Группы и их чаты (ожидается 8 строк)
SELECT g.id, g.project_id, g.is_personal, c.title, c.last_message_id,
       (SELECT COUNT(*) FROM Group_members gm WHERE gm.group_id = g.id) AS members
FROM `Groups` g
JOIN Chats c ON c.group_id = g.id
ORDER BY g.id;

-- 7. Сообщения по чатам (ожидается 3,3,3,2,2,2,2,0)
SELECT c.id, c.title, COUNT(m.id) AS messages
FROM Chats c
LEFT JOIN Messages m ON m.chat_id = c.id
GROUP BY c.id, c.title
ORDER BY c.id;

-- 8. Демо-сценарий: проект 4 (ожидается 2 строки: is_personal 0 и 1)
SELECT g.id, g.project_id, g.is_personal, c.title, c.last_message_id
FROM `Groups` g
JOIN Chats c ON c.group_id = g.id
WHERE g.project_id = 4
ORDER BY g.id;

-- 9. Участники демо-сценария (ожидается 4 строки: 2 группы по 2 человека)
SELECT gm.group_id, gm.role, u.last_name, u.first_name
FROM Group_members gm
JOIN Users u ON u.id = gm.user_id
WHERE gm.group_id IN (SELECT id FROM `Groups` WHERE project_id = 4)
ORDER BY gm.group_id, gm.id;

-- 10. Проверка целостности: не должно быть ни одной строки в результате
SELECT 'project without group' AS problem, p.id AS id
FROM Projects p
LEFT JOIN `Groups` g ON g.project_id = p.id AND g.is_personal = 0
WHERE g.id IS NULL
UNION ALL
SELECT 'group without chat', g.id
FROM `Groups` g
LEFT JOIN Chats c ON c.group_id = g.id
WHERE c.id IS NULL
UNION ALL
SELECT 'group without owner', g.id
FROM `Groups` g
LEFT JOIN Group_members gm ON gm.group_id = g.id AND gm.role = 1
WHERE gm.id IS NULL
UNION ALL
SELECT 'message from non-member', m.id
FROM Messages m
JOIN Chats c ON c.id = m.chat_id
LEFT JOIN Group_members gm ON gm.group_id = c.group_id AND gm.user_id = m.sender_id
WHERE gm.id IS NULL;

-- 11. Проверка кириллицы: длина в символах и в байтах
SELECT id, title, CHAR_LENGTH(title) AS chars, LENGTH(title) AS bytes
FROM Projects
ORDER BY id;

-- 12. Последние 5 сообщений
SELECT m.id, m.chat_id, CONCAT(u.last_name, ' ', u.first_name) AS sender,
       m.sent_at, m.text
FROM Messages m
JOIN Users u ON u.id = m.sender_id
ORDER BY m.id DESC
LIMIT 5;