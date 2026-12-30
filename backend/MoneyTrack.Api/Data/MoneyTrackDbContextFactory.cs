using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MoneyTrack.Api.Data;

public sealed class MoneyTrackDbContextFactory : IDesignTimeDbContextFactory<MoneyTrackDbContext>
{
    public MoneyTrackDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder().AddEnvironmentVariables().Build();
        var options = new DbContextOptionsBuilder<MoneyTrackDbContext>()
            .UseMySQL(DatabaseOptions.ConnectionString(configuration))
            .Options;
        return new MoneyTrackDbContext(options);
    }
}
