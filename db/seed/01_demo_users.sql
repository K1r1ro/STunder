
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

/*!40000 ALTER TABLE `Tags` DISABLE KEYS */;
INSERT INTO `Tags` (`id`, `name_tag`) VALUES (1,'C#'),(2,'ASP.NET Core'),(3,'MySQL'),(4,'EF Core'),(5,'Дизайнер'),(6,'Программист'),(7,'Тестировщик'),(8,'Аналитик'),(9,'UI/UX'),(10,'Python'),(11,'JavaScript'),(12,'React'),(13,'SQL'),(14,'Git'),(15,'Docker'),(16,'Преподаватель');
/*!40000 ALTER TABLE `Tags` ENABLE KEYS */;

/*!40000 ALTER TABLE `Users` DISABLE KEYS */;
INSERT INTO `Users` (`id`, `user_journal_id`, `role_user`, `last_name`, `first_name`, `middle_name`, `is_online`, `group`, `avatar_url`, `cohort`, `birth_date`, `age`, `gender`, `branch`, `description`) VALUES (1,1001,0,'Ветров','Алексей','Иванович',1,'ИС-21',NULL,'2024','2004-05-12',22,1,'Москва','Backend-разработчик'),(2,1002,0,'Соколова','Мария','Сергеевна',1,'ИС-21',NULL,'2024','2004-08-23',22,0,'Москва','UI/UX и фронтенд'),(3,1003,0,'Орлов','Дмитрий','Андреевич',1,'ПИ-22',NULL,'2024','2003-11-02',23,1,'Москва','Люблю C# и Python'),(4,1004,0,'Лебедева','Анна','Викторовна',0,'ПИ-22',NULL,'2024','2004-02-17',22,0,'Москва','Аналитик и тестировщик'),(5,1005,1,'Громова','Екатерина','Павловна',0,'PREP',NULL,'2023','1985-06-30',41,0,'Москва','Преподаватель backend'),(6,1006,0,'Морозов','Павел','Игоревич',1,'ИС-23',NULL,'2025','2005-09-14',21,1,'Москва','Фронтенд и дизайн'),(7,1007,0,'Белова','Ольга','Дмитриевна',0,'ИС-23',NULL,'2025','2005-12-05',21,0,'Москва','Тестирование и аналитика'),(8,1008,0,'Новиков','Сергей','Олегович',1,'ПИ-21',NULL,'2023','2003-03-21',23,1,'Москва','Python и инфраструктура');
/*!40000 ALTER TABLE `Users` ENABLE KEYS */;

/*!40000 ALTER TABLE `User_tags` DISABLE KEYS */;
INSERT INTO `User_tags` (`user_id`, `tag_id`) VALUES (1,1),(3,1),(5,1),(1,2),(5,2),(1,3),(4,3),(1,4),(5,4),(2,5),(4,7),(7,7),(4,8),(7,8),(2,9),(6,9),(3,10),(8,10),(2,11),(6,11),(2,12),(6,12),(3,13),(4,13),(8,13),(3,14),(7,14),(8,15),(5,16);
/*!40000 ALTER TABLE `User_tags` ENABLE KEYS */;
/*!40103 SET TIME_ZONE=@OLD_TIME_ZONE */;

/*!40101 SET SQL_MODE=@OLD_SQL_MODE */;
/*!40014 SET FOREIGN_KEY_CHECKS=@OLD_FOREIGN_KEY_CHECKS */;
/*!40014 SET UNIQUE_CHECKS=@OLD_UNIQUE_CHECKS */;
/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
/*!40101 SET CHARACTER_SET_RESULTS=@OLD_CHARACTER_SET_RESULTS */;
/*!40101 SET COLLATION_CONNECTION=@OLD_COLLATION_CONNECTION */;
/*!40111 SET SQL_NOTES=@OLD_SQL_NOTES */;

