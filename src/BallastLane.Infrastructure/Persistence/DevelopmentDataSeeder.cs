using BallastLane.Domain.Tasks;
using BallastLane.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BallastLane.Infrastructure.Persistence;

public sealed class DevelopmentDataSeeder(AppDbContext database, UserManager<AppUser> users)
{
    public const string Email = "demo@ballastlane.test";
    public const string Password = "DemoPassword123!";

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var user = await users.FindByEmailAsync(Email);
        if (user is null)
        {
            user = new AppUser { Id = Guid.NewGuid(), UserName = Email, Email = Email };
            var result = await users.CreateAsync(user, Password);
            if (!result.Succeeded)
                throw new InvalidOperationException("Could not create the Development demo account.");
        }
        if (await users.GetLockoutEnabledAsync(user))
        {
            var result = await users.SetLockoutEnabledAsync(user, false);
            if (!result.Succeeded)
                throw new InvalidOperationException("Could not disable lockout for the Development demo account.");
        }
        if (await database.Tasks.AnyAsync(task => task.UserId == user.Id, cancellationToken)) return;
        // Sample dates use UTC as the server reference; the UI uses the browser's local date for overdue badges.
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        database.Tasks.AddRange(
            TaskItem.Create(user.Id, "Prepare the API walkthrough", "Demonstrate the authenticated CRUD flow.",
                today.AddDays(2)),
            TaskItem.Create(user.Id, "Review authorization tests", "Verify access is scoped to the current user.",
                today.AddDays(1), TaskItemStatus.InProgress),
            TaskItem.Create(user.Id, "Create the initial scaffold", "Separate domain, application, infrastructure, and API.",
                today, TaskItemStatus.Done));
        await database.SaveChangesAsync(cancellationToken);
    }
}
