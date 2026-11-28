using System.Security.Claims;

namespace BallastLane.Api.Security;

internal static class CurrentUser
{
    public static Guid GetId(ClaimsPrincipal principal)
        => Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) && id != Guid.Empty
            ? id : throw new InvalidOperationException("The authenticated identity has no valid user identifier.");
}
