using System.Net;
using BallastLane.Infrastructure.Identity;
using BallastLane.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BallastLane.Tests.Api;

public class DemoAccountTests
{
    [Fact]
    public async Task Development_demo_does_not_lock_out_after_incorrect_passwords()
    {
        using var factory = new ApiFactory(development: true);
        using var client = factory.CreateSession();
        for (var attempt = 0; attempt < 6; attempt++)
        {
            using var failed = await client.SendJsonAsync(HttpMethod.Post, "/api/auth/login", new
            {
                email = DevelopmentDataSeeder.Email,
                password = "WrongPassword123!"
            });
            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
        }
        using var login = await client.SendJsonAsync(HttpMethod.Post, "/api/auth/login", new
        {
            email = DevelopmentDataSeeder.Email,
            password = DevelopmentDataSeeder.Password
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var demo = await users.FindByEmailAsync(DevelopmentDataSeeder.Email);
        Assert.NotNull(demo);
        Assert.False(await users.GetLockoutEnabledAsync(demo));
    }

    [Fact]
    public async Task Reseeding_an_existing_locked_demo_disables_lockout_and_preserves_tasks()
    {
        using var factory = new ApiFactory(development: true);
        using var client = factory.CreateSession();
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var demo = await users.FindByEmailAsync(DevelopmentDataSeeder.Email);
        Assert.NotNull(demo);
        Assert.True((await users.SetLockoutEnabledAsync(demo, true)).Succeeded);
        Assert.True((await users.SetLockoutEndDateAsync(demo, DateTimeOffset.UtcNow.AddMinutes(15))).Succeeded);
        var existingTaskIds = await database.Tasks.Where(task => task.UserId == demo.Id)
            .Select(task => task.Id).OrderBy(id => id).ToArrayAsync();
        await scope.ServiceProvider.GetRequiredService<DevelopmentDataSeeder>().SeedAsync();
        Assert.False(await users.GetLockoutEnabledAsync(demo));
        Assert.False(await users.IsLockedOutAsync(demo));
        Assert.Equal(existingTaskIds, await database.Tasks.Where(task => task.UserId == demo.Id)
            .Select(task => task.Id).OrderBy(id => id).ToArrayAsync());
    }
}
