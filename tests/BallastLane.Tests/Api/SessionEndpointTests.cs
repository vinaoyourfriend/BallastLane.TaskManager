using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace BallastLane.Tests.Api;

public class SessionEndpointTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Anonymous_session_is_public_uncached_and_returns_200()
    {
        using var client = factory.CreateSession();
        using var response = await client.GetAsync("/api/auth/session");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(body.GetProperty("authenticated").GetBoolean());
        Assert.Equal("authenticated", Assert.Single(body.EnumerateObject()).Name);
        Assert.True(response.Headers.CacheControl?.NoStore);
        using var me = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    [Fact]
    public async Task Authenticated_session_returns_only_the_public_user_and_logout_returns_anonymous_200()
    {
        using var client = factory.CreateSession();
        var email = await client.RegisterAndLoginAsync();
        using var response = await client.GetAsync("/api/auth/session");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.GetProperty("authenticated").GetBoolean());
        var user = body.GetProperty("user");
        Assert.Equal(email, user.GetProperty("email").GetString());
        Assert.NotEqual(Guid.Empty, user.GetProperty("id").GetGuid());
        Assert.Equal(new[] { "email", "id" }, user.EnumerateObject().Select(property => property.Name).Order().ToArray());
        using var logout = await client.SendJsonAsync(HttpMethod.Post, "/api/auth/logout");
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        using var signedOut = await client.GetAsync("/api/auth/session");
        Assert.Equal(HttpStatusCode.OK, signedOut.StatusCode);
        var anonymous = await signedOut.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(anonymous.GetProperty("authenticated").GetBoolean());
        Assert.False(anonymous.TryGetProperty("user", out _));
    }

    [Fact]
    public async Task Revoked_cookie_is_reported_as_anonymous_without_a_401()
    {
        using var client = factory.CreateSession();
        var email = await client.RegisterAndLoginAsync();
        using var login = await client.SendJsonAsync(HttpMethod.Post, "/api/auth/login",
            new { email, password = ApiClientExtensions.Password });
        var ticket = Assert.Single(login.Headers.GetValues("Set-Cookie"),
            value => value.StartsWith("BallastLane.Session="));
        using var logout = await client.SendJsonAsync(HttpMethod.Post, "/api/auth/logout");
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        using var replay = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = false
        });
        replay.DefaultRequestHeaders.Add("Cookie", ticket.Split(';')[0]);
        using var response = await replay.GetAsync("/api/auth/session");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(body.GetProperty("authenticated").GetBoolean());
    }
}
