using BallastLane.Api.Contracts;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using BallastLane.Api.Security;
using BallastLane.Application.Accounts;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BallastLane.Api.Controllers;

[ApiController]
[Route("api/auth")]
[Tags("Authentication")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthController(IAccountService accounts, IAntiforgery antiforgery) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("session")]
    [ProducesResponseType(typeof(SessionResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<SessionResponse>> Session(CancellationToken cancellationToken)
    {
        if (User.Identity?.IsAuthenticated != true) return Ok(new SessionResponse(false));
        var user = await accounts.GetAsync(CurrentUser.GetId(User), cancellationToken);
        return Ok(user is null ? new SessionResponse(false) : new SessionResponse(true, user));
    }

    [AllowAnonymous]
    [HttpGet("csrf")]
    public IActionResult Csrf()
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        return Ok(new { tokens.RequestToken });
    }

    [AllowAnonymous]
    [HttpPost("register")]
    [ProducesResponseType(typeof(UserAccount), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(CredentialsRequest request, CancellationToken cancellationToken)
    {
        var result = await accounts.RegisterAsync(request.Email!, request.Password!, cancellationToken);
        if (result.User is not null) return Created("/api/auth/me", result.User);
        var errors = new ModelStateDictionary();
        foreach (var (field, messages) in result.Errors)
            foreach (var message in messages)
                errors.AddModelError(field, message);
        return ValidationProblem(statusCode: result.Duplicate ? StatusCodes.Status409Conflict : StatusCodes.Status400BadRequest,
            modelStateDictionary: errors);
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType(typeof(UserAccount), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(CredentialsRequest request, CancellationToken cancellationToken)
    {
        var user = await accounts.LoginAsync(request.Email!, request.Password!, cancellationToken);
        return user is null ? Unauthorized() : Ok(user);
    }

    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(typeof(UserAccount), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        var user = await accounts.GetAsync(CurrentUser.GetId(User), cancellationToken);
        return user is null ? Unauthorized() : Ok(user);
    }

    [Authorize]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await accounts.LogoutAsync(CurrentUser.GetId(User), cancellationToken);
        return NoContent();
    }
}
