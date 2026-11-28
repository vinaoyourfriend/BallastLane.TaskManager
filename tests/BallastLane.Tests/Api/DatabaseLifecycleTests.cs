using BallastLane.Domain.Tasks;
using BallastLane.Infrastructure.Identity;
using BallastLane.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BallastLane.Tests.Api;

public class DatabaseLifecycleTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Development_seed_is_repeatable_and_preserves_existing_demo_tasks()
    {
        using (var scope = factory.Services.CreateScope())
        {
            var seeder = ActivatorUtilities.CreateInstance<DevelopmentDataSeeder>(scope.ServiceProvider);
            await seeder.SeedAsync();
            var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await database.Users.SingleAsync(x => x.Email == DevelopmentDataSeeder.Email);
            var tasks = await database.Tasks.Where(x => x.UserId == user.Id).ToListAsync();
            Assert.Equal(3, tasks.Count);
            tasks[0].Update("Keep my edits", "", tasks[0].DueDate, TaskItemStatus.Done);
            await database.SaveChangesAsync();
            await seeder.SeedAsync();
            Assert.Equal(3, await database.Tasks.CountAsync(x => x.UserId == user.Id));
            Assert.Equal("Keep my edits", (await database.Tasks.FindAsync(tasks[0].Id))!.Title);
            Assert.Equal(1, await database.Users.CountAsync(x => x.Email == DevelopmentDataSeeder.Email));
        }
        using var client = factory.CreateSession();
        using var login = await client.SendJsonAsync(HttpMethod.Post, "/api/auth/login", new
        {
            email = DevelopmentDataSeeder.Email,
            password = DevelopmentDataSeeder.Password
        });
        Assert.Equal(System.Net.HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task Testing_environment_has_no_demo_user_unless_explicitly_seeded()
    {
        using var isolatedFactory = new ApiFactory();
        using var client = isolatedFactory.CreateSession();
        using var scope = isolatedFactory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.False(await database.Users.AnyAsync(x => x.Email == DevelopmentDataSeeder.Email));
        Assert.Empty(await database.Tasks.ToListAsync());
    }

    [Fact]
    public async Task Migrations_are_repeatable_and_records_survive_reopening_the_file()
    {
        var path = Path.Combine(Path.GetTempPath(), $"ballastlane-test-{Guid.NewGuid():N}.db");
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = path,
            ForeignKeys = true,
            Pooling = false
        }.ToString();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connectionString).Options;
        var owner = Guid.NewGuid();
        Guid taskId;
        try
        {
            await using (var database = new AppDbContext(options))
            {
                await database.Database.MigrateAsync();
                await database.Database.MigrateAsync();
                Assert.NotEmpty(await database.Database.GetAppliedMigrationsAsync());
                database.Users.Add(new AppUser
                {
                    Id = owner,
                    UserName = "persist@example.test",
                    Email = "persist@example.test"
                });
                var task = TaskItem.Create(owner, "Persistent task", "Stored", new DateOnly(2026, 12, 15));
                taskId = task.Id;
                database.Tasks.Add(task);
                await database.SaveChangesAsync();
            }
            await using (var reopened = new AppDbContext(options))
            {
                Assert.True(await reopened.Users.AnyAsync(x => x.Id == owner));
                var task = await reopened.Tasks.SingleAsync(x => x.Id == taskId);
                Assert.Equal("Persistent task", task.Title);
                Assert.Equal(owner, task.UserId);
                Assert.False(reopened.Database.HasPendingModelChanges());
            }
        }
        finally
        {
            foreach (var suffix in new[] { "", "-wal", "-shm" })
                if (File.Exists(path + suffix)) File.Delete(path + suffix);
        }
    }
}
