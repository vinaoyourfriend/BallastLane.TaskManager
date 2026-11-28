namespace BallastLane.Application.Accounts;

public sealed record UserAccount(Guid Id, string Email);
public sealed record RegistrationResult(UserAccount? User, bool Duplicate, IDictionary<string, string[]> Errors);

public interface IAccountService
{
    Task<RegistrationResult> RegisterAsync(string email, string password, CancellationToken cancellationToken = default);
    Task<UserAccount?> LoginAsync(string email, string password, CancellationToken cancellationToken = default);
    Task<UserAccount?> GetAsync(Guid userId, CancellationToken cancellationToken = default);
    Task LogoutAsync(Guid userId, CancellationToken cancellationToken = default);
}
