using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BallastLane.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace BallastLane.Tests.Api;

public class AuthEndpointTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Registration_login_me_and_logout_work_with_real_identity()
    {
        using var client = factory.CreateSession();
        var email = $"user-{Guid.NewGuid():N}@example.test";
        using var registration = await client.SendJsonAsync(HttpMethod.Post, "/api/auth/register",
            new { email, password = ApiClientExtensions.Password });
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        Assert.Equal("/api/auth/me", registration.Headers.Location?.OriginalString);
        var account = await registration.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(email, account.GetProperty("email").GetString());
        Assert.False(account.TryGetProperty("passwordHash", out _));
        using (var anonymous = await client.GetAsync("/api/auth/me"))
            Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        using var login = await client.SendJsonAsync(HttpMethod.Post, "/api/auth/login",
            new { email, password = ApiClientExtensions.Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var ticket = Assert.Single(login.Headers.GetValues("Set-Cookie"),
            value => value.StartsWith("BallastLane.Session="));
        Assert.Contains("httponly", ticket.ToLowerInvariant());
        Assert.Contains("samesite=strict", ticket.ToLowerInvariant());
        Assert.Contains("secure", ticket.ToLowerInvariant());
        using (var me = await client.GetAsync("/api/auth/me"))
        {
            Assert.Equal(HttpStatusCode.OK, me.StatusCode);
            Assert.Equal(email, (await me.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("email").GetString());
        }

        using (var scope = factory.Services.CreateScope())
        {
            var manager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var user = await manager.FindByEmailAsync(email);
            Assert.NotNull(user);
            Assert.NotEqual(ApiClientExtensions.Password, user.PasswordHash);
            Assert.True(await manager.CheckPasswordAsync(user, ApiClientExtensions.Password));
        }

        using var logout = await client.SendJsonAsync(HttpMethod.Post, "/api/auth/logout");
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        using (var me = await client.GetAsync("/api/auth/me"))
            Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);

        using var replay = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = false
        });
        replay.DefaultRequestHeaders.Add("Cookie", ticket.Split(';')[0]);
        using var replayed = await replay.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, replayed.StatusCode);
    }

    [Theory]
    [InlineData("o'brien")]
    [InlineData("ana+tasks")]
    public async Task Valid_email_punctuation_can_register_and_sign_in(string localPart)
    {
        using var client = factory.CreateSession();
        var email = $"{localPart}-{Guid.NewGuid():N}@example.test";
        using var registration = await client.SendJsonAsync(HttpMethod.Post, "/api/auth/register",
            new { email, password = ApiClientExtensions.Password });
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        var account = await registration.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(email, account.GetProperty("email").GetString());

        using var login = await client.SendJsonAsync(HttpMethod.Post, "/api/auth/login",
            new { email, password = ApiClientExtensions.Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        using var me = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        Assert.Equal(email, (await me.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("email").GetString());
    }

    [Fact]
    public async Task Duplicate_email_is_case_insensitive_and_returns_conflict()
    {
        using var client = factory.CreateSession();
        var email = await client.RegisterAndLoginAsync();
        using var duplicate = await client.SendJsonAsync(HttpMethod.Post, "/api/auth/register",
            new { email = $"  {email.ToUpperInvariant()}  ", password = ApiClientExtensions.Password });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Theory]
    [InlineData("invalid-email", "DemoPassword123!")]
    [InlineData("valid@example.test", "short")]
    [InlineData("valid@example.test", "alllowercasepassword")]
    [InlineData("", "DemoPassword123!")]
    public async Task Invalid_registration_returns_field_errors(string email, string password)
    {
        using var client = factory.CreateSession();
        using var response = await client.SendJsonAsync(HttpMethod.Post, "/api/auth/register", new { email, password });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(400, problem.GetProperty("status").GetInt32());
        Assert.NotEmpty(problem.GetProperty("errors").EnumerateObject());
    }

    [Fact]
    public async Task Invalid_login_returns_401_without_redirecting()
    {
        using var client = factory.CreateSession();
        var email = await client.RegisterAndLoginAsync();
        using var response = await client.SendJsonAsync(HttpMethod.Post, "/api/auth/login",
            new { email, password = "WrongPassword123!" });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Null(response.Headers.Location);
    }

    [Fact]
    public async Task Repeated_failed_logins_lock_the_account_temporarily()
    {
        using var client = factory.CreateSession();
        var email = await client.RegisterAndLoginAsync();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var failed = await client.SendJsonAsync(HttpMethod.Post, "/api/auth/login",
                new { email, password = "WrongPassword123!" });
            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
        }
        using var locked = await client.SendJsonAsync(HttpMethod.Post, "/api/auth/login",
            new { email, password = ApiClientExtensions.Password });
        Assert.Equal(HttpStatusCode.Unauthorized, locked.StatusCode);
    }

    [Theory]
    [InlineData("/api/auth/login")]
    [InlineData("/api/auth/register")]
    public async Task Public_writes_require_csrf_even_before_authentication(string route)
    {
        using var client = factory.CreateSession();
        using var response = await client.SendJsonAsync(HttpMethod.Post, route,
            new { email = "someone@example.test", password = ApiClientExtensions.Password }, csrf: false);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }


    [Fact]
    public async Task Anonymous_antiforgery_token_cannot_be_reused_after_login()
    {
        using var client = factory.CreateSession();
        var email = await client.RegisterAndLoginAsync();
        using var logout = await client.SendJsonAsync(HttpMethod.Post, "/api/auth/logout");
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        var token = await client.GetFromJsonAsync<JsonElement>("/api/auth/csrf");
        using var login = await client.SendJsonAsync(HttpMethod.Post, "/api/auth/login",
            new { email, password = ApiClientExtensions.Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/tasks")
        {
            Content = JsonContent.Create(ApiClientExtensions.ValidTask())
        };
        request.Headers.Add("X-CSRF-TOKEN", token.GetProperty("requestToken").GetString());
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Logout_requires_a_valid_antiforgery_token()
    {
        using var client = factory.CreateSession();
        await client.RegisterAndLoginAsync();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout");
        request.Headers.Add("X-CSRF-TOKEN", "invalid-token");
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var me = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }

    [Fact]
    public async Task Forbidden_requests_return_403_without_redirecting()
    {
        using var client = factory.CreateSession();
        await client.RegisterAndLoginAsync();
        using var response = await client.GetAsync("/_tests/forbidden");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Null(response.Headers.Location);
    }
}
