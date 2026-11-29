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
    /// <summary>Commits staged task changes.</summary>
    /// <exception cref="TaskNoLongerExistsException">
    /// A task being updated or deleted no longer exists when the changes are saved.
    /// </exception>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
