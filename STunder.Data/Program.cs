using STunder.Data.Data;

namespace STunder.Data;

public static class Program
{
    public static void Main(string[] args)
    {
        using var db = new AppDbContextFactory().CreateDbContext(args);

        // сид демо-данных (идемпотентно)
        DbSeeder.Seed(db);

        // если передан аргумент scenario — запускаем демо-сценарий
        if (args.Contains("scenario", StringComparer.OrdinalIgnoreCase))
        {
            QuestionnaireScenario.RunDemo(db);
        }

        // проверка, что данные есть
        Console.WriteLine($"Users: {db.Users.Count()}");
        Console.WriteLine($"Questionnaires: {db.Questionnaires.Count()}");
        Console.WriteLine($"Groups: {db.Groups.Count()}");
        Console.WriteLine($"Messages: {db.Messages.Count()}");
        Console.WriteLine($"Responses: {db.Responses.Count()}");
    }
}