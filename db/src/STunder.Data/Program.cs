using STunder.Data.Data;

var factory = new AppDbContextFactory();
using var db = factory.CreateDbContext(args);

DbSeeder.Seed(db);

if (args.Contains("scenario"))
{
    ProjectScenario.RunDemo(db);
}

Console.WriteLine($"Users: {db.Users.Count()}");
Console.WriteLine($"Groups: {db.Groups.Count()}");
Console.WriteLine($"Projects: {db.Projects.Count()}");