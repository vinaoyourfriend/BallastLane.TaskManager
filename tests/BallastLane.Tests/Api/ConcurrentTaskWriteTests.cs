using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BallastLane.Application.Tasks;
using BallastLane.Domain.Tasks;
using BallastLane.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BallastLane.Tests.Api;

public class ConcurrentTaskWriteTests
{
    [Theory]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task Save_after_another_context_deletes_the_task_returns_404(string method)
    {
        using var factory = new ApiFactory();
        var interference = new DeleteBeforeSave(method);
        using var intercepted = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ITaskRepository>();
            services.AddScoped<ITaskRepository>(provider =>
                new DeletingTaskRepository(provider.GetRequiredService<AppDbContext>(), interference));
        }));
        using var client = intercepted.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
        await client.RegisterAndLoginAsync();
        using var created = await client.SendJsonAsync(HttpMethod.Post, "/api/tasks", ApiClientExtensions.ValidTask());
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var route = created.Headers.Location!.PathAndQuery;
        var task = await created.Content.ReadFromJsonAsync<JsonElement>();
        interference.TaskId = task.GetProperty("id").GetGuid();

        using var unrelated = await client.SendJsonAsync(HttpMethod.Post, "/api/tasks",
            ApiClientExtensions.ValidTask("Unrelated task"));
        Assert.Equal(HttpStatusCode.Created, unrelated.StatusCode);
        var unrelatedRoute = unrelated.Headers.Location!.PathAndQuery;
        using var unrelatedWrite = await client.SendJsonAsync(new HttpMethod(method), unrelatedRoute,
            method == "PUT" ? ApiClientExtensions.ValidTask("Updated unrelated task") : null);
        Assert.Equal(HttpStatusCode.NoContent, unrelatedWrite.StatusCode);
        Assert.Equal(0, interference.Deletions);
        using var before = await client.GetAsync(route);
        Assert.Equal(HttpStatusCode.OK, before.StatusCode);

        using var response = await client.SendJsonAsync(new HttpMethod(method), route,
            method == "PUT" ? ApiClientExtensions.ValidTask("Changed during request") : null);

        Assert.Equal(1, interference.Deletions);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(404, problem.GetProperty("status").GetInt32());
        using var missing = await client.GetAsync(route);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal("application/problem+json", missing.Content.Headers.ContentType?.MediaType);
        Assert.Equal(1, interference.Deletions);
    }

    private sealed class DeleteBeforeSave(string method)
    {
        public string Method { get; } = method;
        public Guid TaskId { get; set; }
        public int Deletions { get; set; }
    }

    private sealed class DeletingTaskRepository(AppDbContext database, DeleteBeforeSave interference) : ITaskRepository
    {
        private readonly TaskRepository inner = new(database);
        private Guid? deleteBeforeSave;

        public Task<IReadOnlyList<TaskItem>> ListAsync(Guid userId, CancellationToken cancellationToken = default)
            => inner.ListAsync(userId, cancellationToken);

        public Task<TaskItem?> GetAsync(Guid id, Guid userId, CancellationToken cancellationToken = default)
            => inner.GetAsync(id, userId, cancellationToken);

        public Task AddAsync(TaskItem task, CancellationToken cancellationToken = default)
            => inner.AddAsync(task, cancellationToken);

        public void Update(TaskItem task)
        {
            inner.Update(task);
            if (interference.Method == "PUT" && task.Id == interference.TaskId)
                deleteBeforeSave = task.Id;
        }

        public void Remove(TaskItem task)
        {
            inner.Remove(task);
            if (interference.Method == "DELETE" && task.Id == interference.TaskId)
                deleteBeforeSave = task.Id;
        }

        public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            if (deleteBeforeSave is Guid id)
            {
                deleteBeforeSave = null;
                await using var other = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
                    .UseSqlite(database.Database.GetDbConnection()).Options);
                var task = await other.Tasks.SingleAsync(item => item.Id == id, cancellationToken);
                other.Tasks.Remove(task);
                await other.SaveChangesAsync(cancellationToken);
                interference.Deletions++;
            }

            await inner.SaveChangesAsync(cancellationToken);
        }
    }
}
