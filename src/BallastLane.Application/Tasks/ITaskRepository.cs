using BallastLane.Domain.Tasks;

namespace BallastLane.Application.Tasks;

// Mutations are staged until SaveChangesAsync; application use cases own the commit boundary.
// GetAsync returns an owner-scoped entity. Update explicitly stages changes without requiring
// callers to know whether the implementation tracks entities.
public interface ITaskRepository
{
    Task<IReadOnlyList<TaskItem>> ListAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<TaskItem?> GetAsync(Guid id, Guid userId, CancellationToken cancellationToken = default);
    Task AddAsync(TaskItem task, CancellationToken cancellationToken = default);
    void Update(TaskItem task);
    void Remove(TaskItem task);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
