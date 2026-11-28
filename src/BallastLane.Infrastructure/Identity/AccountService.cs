using BallastLane.Application.Accounts;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BallastLane.Infrastructure.Identity;

public sealed class AccountService(UserManager<AppUser> users, SignInManager<AppUser> signIn) : IAccountService
{
    public async Task<RegistrationResult> RegisterAsync(string email, string password,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        email = email.Trim();
        if (await users.FindByEmailAsync(email) is not null)
            return DuplicateEmail();
        var user = new AppUser { Id = Guid.NewGuid(), UserName = email, Email = email };
        IdentityResult result;
        try
        {
            result = await users.CreateAsync(user, password);
        }
        catch (DbUpdateException error) when (IsUniqueViolation(error))
        {
            return DuplicateEmail();
        }
        if (result.Succeeded)
            return new(new UserAccount(user.Id, user.Email!), false, new Dictionary<string, string[]>());
        if (result.Errors.Any(error => error.Code is "DuplicateEmail" or "DuplicateUserName"))
            return DuplicateEmail();
        var errors = result.Errors.GroupBy(error => error.Code.StartsWith("Password", StringComparison.Ordinal)
            ? "password" : "email").ToDictionary(group => group.Key,
                group => group.Select(error => error.Description).ToArray());
        return new(null, false, errors);
    }

    public async Task<UserAccount?> LoginAsync(string email, string password,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await users.FindByEmailAsync(email.Trim());
        if (user is null) return null;
        var result = await signIn.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
        if (!result.Succeeded) return null;
        await signIn.SignInAsync(user, isPersistent: false);
        return new(user.Id, user.Email!);
    }

    public async Task<UserAccount?> GetAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await users.FindByIdAsync(userId.ToString());
        return user is null ? null : new(user.Id, user.Email!);
    }

    public async Task LogoutAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is not null)
        {
            var result = await users.UpdateSecurityStampAsync(user);
            if (!result.Succeeded) throw new InvalidOperationException("Could not invalidate the user session.");
        }
        await signIn.SignOutAsync();
    }

    private static bool IsUniqueViolation(DbUpdateException error)
        => error.InnerException is SqliteException { SqliteErrorCode: 19, SqliteExtendedErrorCode: 2067 };

    private static RegistrationResult DuplicateEmail()
        => new(null, true, new Dictionary<string, string[]> { ["email"] = ["This email is already registered."] });
}
