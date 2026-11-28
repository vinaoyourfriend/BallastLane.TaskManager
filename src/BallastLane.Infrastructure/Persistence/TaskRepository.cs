using BallastLane.Application.Tasks;
using BallastLane.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace BallastLane.Infrastructure.Persistence;

public sealed class TaskRepository(AppDbContext database) : ITaskRepository
{
    public async Task<IReadOnlyList<TaskItem>> ListAsync(Guid userId, CancellationToken cancellationToken = default)
        => await database.Tasks.AsNoTracking().Where(x => x.UserId == userId)
            .OrderBy(x => x.DueDate).ThenBy(x => x.Id).ToListAsync(cancellationToken);

    public Task<TaskItem?> GetAsync(Guid id, Guid userId, CancellationToken cancellationToken = default)
        => database.Tasks.SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId, cancellationToken);

    public async Task AddAsync(TaskItem task, CancellationToken cancellationToken = default)
        => await database.Tasks.AddAsync(task, cancellationToken);

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
        => await database.SaveChangesAsync(cancellationToken);

    public async Task<bool> DeleteAsync(Guid id, Guid userId, CancellationToken cancellationToken = default)
    {
        var task = await GetAsync(id, userId, cancellationToken);
        if (task is null) return false;
        database.Tasks.Remove(task);
        await database.SaveChangesAsync(cancellationToken);
        return true;
    }
}
