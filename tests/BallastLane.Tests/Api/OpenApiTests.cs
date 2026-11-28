using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace BallastLane.Tests.Api;

public class OpenApiTests
{
    [Theory]
    [InlineData("/openapi/v1.json")]
    [InlineData("/scalar/v1")]
    public async Task Documentation_is_not_exposed_outside_development(string route)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateSession();
        using var response = await client.GetAsync(route);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Development_document_distinguishes_public_cookie_and_csrf_requirements()
    {
        using var factory = new ApiFactory(development: true);
        using var client = factory.CreateSession();
        var document = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
        var schemes = document.GetProperty("components").GetProperty("securitySchemes");
        Assert.Equal("cookie", schemes.GetProperty("CookieAuth").GetProperty("in").GetString());
        Assert.Equal("X-CSRF-TOKEN", schemes.GetProperty("CsrfToken").GetProperty("name").GetString());
        var paths = document.GetProperty("paths");
        Assert.False(paths.GetProperty("/api/health").GetProperty("get").TryGetProperty("security", out _));
        var taskSecurity = paths.GetProperty("/api/tasks").GetProperty("post").GetProperty("security")[0];
        Assert.True(taskSecurity.TryGetProperty("CookieAuth", out _));
        Assert.True(taskSecurity.TryGetProperty("CsrfToken", out _));
        var loginSecurity = paths.GetProperty("/api/auth/login").GetProperty("post").GetProperty("security")[0];
        Assert.False(loginSecurity.TryGetProperty("CookieAuth", out _));
        Assert.True(loginSecurity.TryGetProperty("CsrfToken", out _));
        Assert.True(paths.GetProperty("/api/tasks").GetProperty("post").GetProperty("responses").TryGetProperty("201", out _));
        using var ui = await client.GetAsync("/scalar/v1");
        Assert.Equal(HttpStatusCode.OK, ui.StatusCode);
    }
}
