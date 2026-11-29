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

    public void Update(TaskItem task) => database.Tasks.Update(task);
    public void Remove(TaskItem task) => database.Tasks.Remove(task);

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await database.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException error) when (
            error.Entries.Count > 0 &&
            error.Entries.All(entry => entry.Entity is TaskItem &&
                entry.State is EntityState.Modified or EntityState.Deleted))
        {
            throw new TaskNoLongerExistsException(error);
        }
    }
}
