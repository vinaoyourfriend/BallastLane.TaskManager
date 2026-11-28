using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace BallastLane.Tests.Api;

internal static class ApiClientExtensions
{
    internal const string Password = "DemoPassword123!";

    public static async Task<HttpResponseMessage> SendJsonAsync(this HttpClient client, HttpMethod method,
        string route, object? body = null, bool csrf = true)
    {
        using var request = new HttpRequestMessage(method, route);
        if (body is not null) request.Content = JsonContent.Create(body);
        if (csrf)
        {
            using var tokenResponse = await client.GetAsync("/api/auth/csrf");
            tokenResponse.EnsureSuccessStatusCode();
            var tokens = await tokenResponse.Content.ReadFromJsonAsync<JsonElement>();
            request.Headers.Add("X-CSRF-TOKEN", tokens.GetProperty("requestToken").GetString());
        }
        return await client.SendAsync(request);
    }

    public static async Task<string> RegisterAndLoginAsync(this HttpClient client)
    {
        var email = $"user-{Guid.NewGuid():N}@example.test";
        using var registration = await client.SendJsonAsync(HttpMethod.Post, "/api/auth/register",
            new { email, password = Password });
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        using var login = await client.SendJsonAsync(HttpMethod.Post, "/api/auth/login",
            new { email, password = Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        return email;
    }

    public static object ValidTask(string title = "Demo") => new
    {
        title,
        description = "  Description  ",
        status = "ToDo",
        dueDate = "2026-12-15"
    };
}
