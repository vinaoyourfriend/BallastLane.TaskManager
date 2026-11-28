using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace BallastLane.Tests.Api;

public class ValidationContractTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Theory]
    [InlineData("title", "missing")]
    [InlineData("status", "missing")]
    [InlineData("dueDate", "missing")]
    [InlineData("title", "oversized")]
    [InlineData("description", "oversized")]
    [InlineData("title", "invalid")]
    [InlineData("description", "invalid")]
    [InlineData("status", "invalid")]
    [InlineData("dueDate", "invalid")]
    [InlineData("dueDate", "sentinel")]
    public async Task All_validation_sources_use_exact_json_field_names(string field, string failure)
    {
        using var client = factory.CreateSession();
        await client.RegisterAndLoginAsync();
        var body = new Dictionary<string, object?>
        {
            ["title"] = "Demo",
            ["description"] = "",
            ["status"] = "ToDo",
            ["dueDate"] = "2026-12-15"
        };
        switch (failure)
        {
            case "missing": body.Remove(field); break;
            case "oversized": body[field] = new string('x', field == "title" ? 201 : 2001); break;
            case "sentinel": body[field] = "0001-01-01"; break;
            case "invalid":
                body[field] = field switch
                {
                    "dueDate" => "2026-12-15T12:00:00Z",
                    "status" => "Invalid",
                    _ => (object)42
                };
                break;
        }
        using var response = await client.SendJsonAsync(HttpMethod.Post, "/api/tasks", body);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(field, Assert.Single(problem.GetProperty("errors").EnumerateObject()).Name);
    }

    [Theory]
    [InlineData("/api/tasks", "title", "Title is required.")]
    [InlineData("/api/tasks", "status", "Status is required.")]
    [InlineData("/api/tasks", "dueDate", "Due date is required.")]
    [InlineData("/api/auth/register", "email", "Email is required.")]
    [InlineData("/api/auth/register", "password", "Password is required.")]
    public async Task Missing_required_fields_return_consistent_messages(string route, string field, string message)
    {
        using var client = factory.CreateSession();
        if (route == "/api/tasks") await client.RegisterAndLoginAsync();
        var body = route == "/api/tasks"
            ? new Dictionary<string, object?>
            {
                ["title"] = "Demo",
                ["description"] = "",
                ["status"] = "ToDo",
                ["dueDate"] = "2026-12-15"
            }
            : new Dictionary<string, object?>
            {
                ["email"] = $"user-{Guid.NewGuid():N}@example.test",
                ["password"] = ApiClientExtensions.Password
            };
        body.Remove(field);

        using var response = await client.SendJsonAsync(HttpMethod.Post, route, body);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        var error = Assert.Single(problem.GetProperty("errors").EnumerateObject());
        Assert.Equal(field, error.Name);
        Assert.Equal(message, Assert.Single(error.Value.EnumerateArray()).GetString());
    }

    [Theory]
    [InlineData("annotations")]
    [InlineData("domain")]
    [InlineData("json")]
    [InlineData("emptyId")]
    [InlineData("malformedId")]
    [InlineData("csrf")]
    [InlineData("password")]
    public async Task Bad_requests_share_one_validation_problem_shape(string source)
    {
        using var client = factory.CreateSession();
        await client.RegisterAndLoginAsync();
        using var response = source switch
        {
            "annotations" => await client.SendJsonAsync(HttpMethod.Post, "/api/tasks",
                new { status = "ToDo", dueDate = "2026-12-15" }),
            "domain" => await client.SendJsonAsync(HttpMethod.Post, "/api/tasks",
                new { title = new string('x', 201), status = "ToDo", dueDate = "2026-12-15" }),
            "json" => await client.SendJsonAsync(HttpMethod.Post, "/api/tasks",
                new { title = "Demo", status = "ToDo", dueDate = "bad-date" }),
            "emptyId" => await client.GetAsync($"/api/tasks/{Guid.Empty}"),
            "malformedId" => await client.GetAsync("/api/tasks/not-a-guid"),
            "csrf" => await client.SendJsonAsync(HttpMethod.Post, "/api/tasks", ApiClientExtensions.ValidTask(), csrf: false),
            _ => await client.SendJsonAsync(HttpMethod.Post, "/api/auth/register",
                new { email = $"user-{Guid.NewGuid():N}@example.test", password = "short" })
        };
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(new[] { "errors", "status", "title", "traceId", "type" },
            problem.EnumerateObject().Select(property => property.Name).Order().ToArray());
        Assert.Equal(400, problem.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("type").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("traceId").GetString()));
        Assert.NotEmpty(problem.GetProperty("errors").EnumerateObject());
    }

    [Theory]
    [InlineData("dueDate", "2026-12-15T12:00:00Z")]
    [InlineData("status", "Invalid")]
    public async Task Json_errors_do_not_disclose_runtime_types(string field, string value)
    {
        using var client = factory.CreateSession();
        await client.RegisterAndLoginAsync();
        var body = new Dictionary<string, object?>
        {
            ["title"] = "Demo",
            ["description"] = "",
            ["status"] = "ToDo",
            ["dueDate"] = "2026-12-15"
        };
        body[field] = value;
        using var response = await client.SendJsonAsync(HttpMethod.Post, "/api/tasks", body);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("System.", json, StringComparison.Ordinal);
        Assert.DoesNotContain("Nullable", json, StringComparison.Ordinal);
        Assert.DoesNotContain("BytePositionInLine", json, StringComparison.Ordinal);
        Assert.DoesNotContain("TaskItemStatus", json, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{")]
    public async Task Empty_or_malformed_bodies_produce_a_body_error_without_parameter_noise(string json)
    {
        using var client = factory.CreateSession();
        await client.RegisterAndLoginAsync();
        var token = await client.GetFromJsonAsync<JsonElement>("/api/auth/csrf");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/tasks")
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
        request.Headers.Add("X-CSRF-TOKEN", token.GetProperty("requestToken").GetString());
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("body", Assert.Single(problem.GetProperty("errors").EnumerateObject()).Name);
    }
}
