
/*!40101 SET @OLD_CHARACTER_SET_CLIENT=@@CHARACTER_SET_CLIENT */;
/*!40101 SET @OLD_CHARACTER_SET_RESULTS=@@CHARACTER_SET_RESULTS */;
/*!40101 SET @OLD_COLLATION_CONNECTION=@@COLLATION_CONNECTION */;
/*!50503 SET NAMES utf8mb4 */;
/*!40103 SET @OLD_TIME_ZONE=@@TIME_ZONE */;
/*!40103 SET TIME_ZONE='+00:00' */;
/*!40014 SET @OLD_UNIQUE_CHECKS=@@UNIQUE_CHECKS, UNIQUE_CHECKS=0 */;
/*!40014 SET @OLD_FOREIGN_KEY_CHECKS=@@FOREIGN_KEY_CHECKS, FOREIGN_KEY_CHECKS=0 */;
/*!40101 SET @OLD_SQL_MODE=@@SQL_MODE, SQL_MODE='NO_AUTO_VALUE_ON_ZERO' */;
/*!40111 SET @OLD_SQL_NOTES=@@SQL_NOTES, SQL_NOTES=0 */;

/*!40000 ALTER TABLE `Projects` DISABLE KEYS */;
INSERT INTO `Projects` (`id`, `user_id`, `title`, `description`, `image_url`, `code`, `deadline`, `event`) VALUES (1,1,'Платформа для студенческих проектов','Сервис, где студенты находят команду и проекты.',NULL,'ST-001','2027-03-01','Хакатон «Цифровой прорыв» 2026'),(2,2,'Мобильный помощник студента','Приложение с расписанием, дедлайнами и заметками.',NULL,'ST-002','2027-04-15',NULL),(3,4,'Аналитика учебных данных','Дашборд по успеваемости и посещаемости.',NULL,'ST-003','2027-05-20','Весенняя конференция'),(4,1,'Демо-анкета: команда для хакатона','Демо-сценарий: владелец создал анкету и получил группу с участником.',NULL,NULL,'2027-06-01','Демо-хакатон');
/*!40000 ALTER TABLE `Projects` ENABLE KEYS */;

/*!40000 ALTER TABLE `Project_tags` DISABLE KEYS */;
INSERT INTO `Project_tags` (`project_id`, `tag_id`) VALUES (1,1),(4,1),(1,2),(1,3),(3,3),(4,3),(2,5),(1,6),(3,8),(2,9),(3,10),(2,11),(2,12),(3,13);
/*!40000 ALTER TABLE `Project_tags` ENABLE KEYS */;

/*!40000 ALTER TABLE `Groups` DISABLE KEYS */;
INSERT INTO `Groups` (`id`, `project_id`, `message_id`, `is_online`, `is_deleted`, `is_hidden`, `is_personal`) VALUES (1,1,NULL,1,0,0,0),(2,2,NULL,1,0,0,0),(3,3,NULL,1,0,0,0),(4,1,NULL,1,0,0,1),(5,2,NULL,1,0,0,1),(6,3,NULL,1,0,0,1),(7,4,NULL,1,0,0,0),(8,4,NULL,1,0,0,1);
/*!40000 ALTER TABLE `Groups` ENABLE KEYS */;

/*!40000 ALTER TABLE `Group_members` DISABLE KEYS */;
INSERT INTO `Group_members` (`id`, `group_id`, `user_id`, `role`) VALUES (1,1,1,1),(2,1,3,0),(3,1,2,0),(4,2,2,1),(5,2,6,0),(6,2,7,0),(7,3,4,1),(8,3,8,0),(9,3,5,0),(10,4,1,1),(11,4,3,0),(12,5,2,1),(13,5,6,0),(14,6,4,1),(15,6,8,0),(16,7,1,1),(17,7,2,0),(18,8,1,1),(19,8,2,0);
/*!40000 ALTER TABLE `Group_members` ENABLE KEYS */;

/*!40000 ALTER TABLE `Chats` DISABLE KEYS */;
INSERT INTO `Chats` (`id`, `group_id`, `title`, `created_date`, `is_deleted`, `last_message_id`) VALUES (1,1,'Платформа для студенческих проектов','2026-11-29 15:40:39.788308',0,3),(2,2,'Мобильный помощник студента','2026-12-04 15:40:39.788418',0,6),(3,3,'Аналитика учебных данных','2026-12-09 15:40:39.788419',0,9),(4,4,'Орлов Дмитрий','2026-12-11 15:40:39.788419',0,11),(5,5,'Морозов Павел','2026-12-12 15:40:39.788419',0,13),(6,6,'Новиков Сергей','2026-12-13 15:40:39.788419',0,15),(7,7,'Демо-анкета: команда для хакатона','2026-12-19 15:41:44.984491',0,17),(8,8,'Соколова Мария','2026-12-19 15:41:45.371437',0,NULL);
/*!40000 ALTER TABLE `Chats` ENABLE KEYS */;

/*!40000 ALTER TABLE `Messages` DISABLE KEYS */;
INSERT INTO `Messages` (`id`, `sent_at`, `chat_id`, `sender_id`, `text`) VALUES (1,'2026-11-29 15:50:39.788636',1,1,'Привет! Ищем в команду разработчика и дизайнера.'),(2,'2026-11-29 16:05:39.788675',1,3,'Я могу взяться за backend.'),(3,'2026-11-29 16:20:39.788675',1,2,'Посмотрю дизайн и предложу макет.'),(4,'2026-12-04 15:45:39.788675',2,2,'Нужен фронтенд и UI для приложения.'),(5,'2026-12-04 16:00:39.788676',2,6,'Могу помочь с React.'),(6,'2026-12-04 16:15:39.788676',2,7,'Проверю сценарии и тесты.'),(7,'2026-12-09 15:45:39.788679',3,4,'Нужны SQL и Python для аналитики.'),(8,'2026-12-09 16:00:39.788679',3,8,'Готов подключиться.'),(9,'2026-12-09 16:15:39.788680',3,5,'Помогу с данными и проверкой.'),(10,'2026-12-11 15:45:39.788680',4,1,'Привет, ты ещё ищешь проект?'),(11,'2026-12-11 16:00:39.788680',4,3,'Да, интересно, расскажи подробнее.'),(12,'2026-12-12 15:45:39.788680',5,2,'Привет! Посмотрела твой профиль.'),(13,'2026-12-12 16:00:39.788680',5,6,'Спасибо, давай обсудим.'),(14,'2026-12-13 15:45:39.788680',6,4,'Привет! Нужен человек по данным.'),(15,'2026-12-13 16:00:39.788680',6,8,'Да, давай созвонимся.'),(16,'2026-12-19 15:41:45.318411',7,1,'Привет! Добро пожаловать в проект.'),(17,'2026-12-19 15:41:45.357365',7,2,'Спасибо, готов работать.');
/*!40000 ALTER TABLE `Messages` ENABLE KEYS */;

/*!40000 ALTER TABLE `Notifications` DISABLE KEYS */;
INSERT INTO `Notifications` (`id`, `user_id`, `type`, `payload`) VALUES (1,3,1,'{\"kind\": \"invite\", \"text\": \"Вас пригласили в проект\", \"projectId\": 1}'),(2,1,0,'{\"kind\": \"message\", \"text\": \"Новое сообщение\", \"chatId\": 1}'),(3,2,1,'{\"kind\": \"invite\", \"text\": \"Вас пригласили в проект\", \"projectId\": 2}');
/*!40000 ALTER TABLE `Notifications` ENABLE KEYS */;
/*!40103 SET TIME_ZONE=@OLD_TIME_ZONE */;

/*!40101 SET SQL_MODE=@OLD_SQL_MODE */;
/*!40014 SET FOREIGN_KEY_CHECKS=@OLD_FOREIGN_KEY_CHECKS */;
/*!40014 SET UNIQUE_CHECKS=@OLD_UNIQUE_CHECKS */;
/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
/*!40101 SET CHARACTER_SET_RESULTS=@OLD_CHARACTER_SET_RESULTS */;
/*!40101 SET COLLATION_CONNECTION=@OLD_COLLATION_CONNECTION */;
/*!40111 SET SQL_NOTES=@OLD_SQL_NOTES */;

