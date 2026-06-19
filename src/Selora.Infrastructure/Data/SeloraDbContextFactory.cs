using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Selora.Infrastructure.Data;

public class SeloraDbContextFactory : IDesignTimeDbContextFactory<SeloraDbContext>
{
    public SeloraDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<SeloraDbContext>();
        optionsBuilder.UseNpgsql(
            "Host=localhost;Port=5433;Database=selora;Username=selora;Password=selora_dev");

        return new SeloraDbContext(optionsBuilder.Options);
    }
}
