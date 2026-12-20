using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace STunder.Data.Data;

public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseMySQL(
            "Server=127.0.0.1;Port=3308;Database=stunder;User=stunder;Password=stunder;");

        return new AppDbContext(optionsBuilder.Options);
    }
}