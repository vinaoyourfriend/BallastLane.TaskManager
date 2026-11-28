using Microsoft.AspNetCore.Identity;
using BallastLane.Infrastructure.Identity;

namespace BallastLane.Infrastructure.Persistence;

public sealed class DevelopmentDataSeeder(AppDbContext database, UserManager<AppUser> users)
{
    public const string Email = "demo@ballastlane.test";
    public const string Password = "DemoPassword123!";

    public Task SeedAsync(CancellationToken cancellationToken = default)
    {
        _ = database;
        _ = users;
        return Task.CompletedTask;
    }
}
