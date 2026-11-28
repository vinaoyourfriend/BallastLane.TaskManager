using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BallastLane.Tests.Api;

// This assembly is added to MVC only by ApiFactory, never by the application host.
[ApiController]
[Route("_tests/forbidden")]
[Authorize(Roles = "NeverAssigned")]
public sealed class TestAuthorizationController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok();
}
