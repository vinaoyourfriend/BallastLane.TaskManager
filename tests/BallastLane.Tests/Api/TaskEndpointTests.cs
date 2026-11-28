using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace BallastLane.Tests.Api;

public class TaskEndpointTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Theory]
    [InlineData("GET", "/api/tasks")]
    [InlineData("GET", "/api/tasks/11111111-1111-1111-1111-111111111111")]
    [InlineData("POST", "/api/tasks")]
    [InlineData("PUT", "/api/tasks/11111111-1111-1111-1111-111111111111")]
    [InlineData("DELETE", "/api/tasks/11111111-1111-1111-1111-111111111111")]
    public async Task Anonymous_task_requests_return_401_without_redirects(string method, string route)
    {
        using var client = factory.CreateSession();
        using var response = await client.SendJsonAsync(new HttpMethod(method), route,
            ApiClientExtensions.ValidTask(), csrf: false);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Null(response.Headers.Location);
    }

    [Fact]
    public async Task Owner_can_create_read_list_update_and_delete_a_task()
    {
        using var client = factory.CreateSession();
        await client.RegisterAndLoginAsync();
        using var created = await client.SendJsonAsync(HttpMethod.Post, "/api/tasks", ApiClientExtensions.ValidTask());
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.NotNull(created.Headers.Location);
        var route = created.Headers.Location.PathAndQuery;
        var body = await created.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(body.TryGetProperty("userId", out _));
        Assert.Equal("Description", body.GetProperty("description").GetString());
        Assert.Equal("ToDo", body.GetProperty("status").GetString());

        using (var get = await client.GetAsync(route))
        {
            Assert.Equal(HttpStatusCode.OK, get.StatusCode);
            var task = await get.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(body.GetProperty("id").GetGuid(), task.GetProperty("id").GetGuid());
        }
        var tasks = await client.GetFromJsonAsync<JsonElement[]>("/api/tasks");
        Assert.NotNull(tasks);
        Assert.Single(tasks);

        using var update = await client.SendJsonAsync(HttpMethod.Put, route,
            new { title = "Updated", description = (string?)null, status = "Done", dueDate = "2020-01-01" });
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        var updated = await client.GetFromJsonAsync<JsonElement>(route);
        Assert.Equal("Updated", updated.GetProperty("title").GetString());
        Assert.Equal("", updated.GetProperty("description").GetString());
        Assert.Equal("Done", updated.GetProperty("status").GetString());
        Assert.Equal("2020-01-01", updated.GetProperty("dueDate").GetString());

        using var deleted = await client.SendJsonAsync(HttpMethod.Delete, route);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        using var missing = await client.GetAsync(route);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Another_user_cannot_read_update_delete_or_list_the_owners_task()
    {
        using var owner = factory.CreateSession();
        using var other = factory.CreateSession();
        await owner.RegisterAndLoginAsync();
        await other.RegisterAndLoginAsync();
        using var created = await owner.SendJsonAsync(HttpMethod.Post, "/api/tasks", ApiClientExtensions.ValidTask());
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var route = created.Headers.Location!.PathAndQuery;
        using (var read = await other.GetAsync(route))
            Assert.Equal(HttpStatusCode.NotFound, read.StatusCode);
        using (var update = await other.SendJsonAsync(HttpMethod.Put, route, ApiClientExtensions.ValidTask("Stolen")))
            Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
        using (var delete = await other.SendJsonAsync(HttpMethod.Delete, route))
            Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
        Assert.Empty((await other.GetFromJsonAsync<JsonElement[]>("/api/tasks"))!);
        var original = await owner.GetFromJsonAsync<JsonElement>(route);
        Assert.Equal("Demo", original.GetProperty("title").GetString());
    }

    [Theory]
    [InlineData("{\"description\":\"\",\"status\":\"ToDo\",\"dueDate\":\"2026-12-15\"}")]
    [InlineData("{\"title\":\"Demo\",\"status\":\"ToDo\"}")]
    [InlineData("{\"title\":\"Demo\",\"dueDate\":\"2026-12-15\"}")]
    [InlineData("{\"title\":\"Demo\",\"status\":\"Invalid\",\"dueDate\":\"2026-12-15\"}")]
    [InlineData("{\"title\":\"Demo\",\"status\":99,\"dueDate\":\"2026-12-15\"}")]
    [InlineData("{\"title\":\"Demo\",\"status\":\"ToDo\",\"dueDate\":\"not-a-date\"}")]
    [InlineData("{\"title\":\"Demo\",\"status\":\"ToDo\",\"dueDate\":null}")]
    [InlineData("{\"title\":\"Demo\",\"status\":\"ToDo\",\"dueDate\":\"2026-12-15\",\"userId\":\"11111111-1111-1111-1111-111111111111\"}")]
    public async Task Invalid_task_payloads_return_400(string json)
    {
        using var client = factory.CreateSession();
        await client.RegisterAndLoginAsync();
        using var tokenResponse = await client.GetAsync("/api/auth/csrf");
        var token = await tokenResponse.Content.ReadFromJsonAsync<JsonElement>();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/tasks")
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
        request.Headers.Add("X-CSRF-TOKEN", token.GetProperty("requestToken").GetString());
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(400, problem.GetProperty("status").GetInt32());
        Assert.NotEmpty(problem.GetProperty("errors").EnumerateObject());
    }

    [Theory]
    [InlineData("title")]
    [InlineData("description")]
    public async Task Domain_field_limits_return_validation_problem_details(string field)
    {
        using var client = factory.CreateSession();
        await client.RegisterAndLoginAsync();
        using var response = await client.SendJsonAsync(HttpMethod.Post, "/api/tasks", new
        {
            title = field == "title" ? new string('x', 201) : "Demo",
            description = field == "description" ? new string('x', 2001) : "",
            status = "ToDo",
            dueDate = "2026-12-15"
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problem.GetProperty("errors").TryGetProperty(field, out _));
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task Malformed_ids_return_400(string method)
    {
        using var client = factory.CreateSession();
        await client.RegisterAndLoginAsync();
        using var response = await client.SendJsonAsync(new HttpMethod(method), "/api/tasks/not-a-guid",
            method == "PUT" ? ApiClientExtensions.ValidTask() : null);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Writes_without_antiforgery_tokens_are_rejected()
    {
        using var client = factory.CreateSession();
        await client.RegisterAndLoginAsync();
        using var response = await client.SendJsonAsync(HttpMethod.Post, "/api/tasks",
            ApiClientExtensions.ValidTask(), csrf: false);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty((await client.GetFromJsonAsync<JsonElement[]>("/api/tasks"))!);
    }


    [Fact]
    public async Task Invalid_update_leaves_the_persisted_task_unchanged()
    {
        using var client = factory.CreateSession();
        await client.RegisterAndLoginAsync();
        using var created = await client.SendJsonAsync(HttpMethod.Post, "/api/tasks", ApiClientExtensions.ValidTask());
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var route = created.Headers.Location!.PathAndQuery;
        using var invalid = await client.SendJsonAsync(HttpMethod.Put, route, new
        {
            title = new string('x', 201),
            description = "Changed",
            status = "Done",
            dueDate = "2020-01-01"
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        var unchanged = await client.GetFromJsonAsync<JsonElement>(route);
        Assert.Equal("Demo", unchanged.GetProperty("title").GetString());
        Assert.Equal("Description", unchanged.GetProperty("description").GetString());
        Assert.Equal("ToDo", unchanged.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Unknown_task_returns_404_for_read_update_and_delete()
    {
        using var client = factory.CreateSession();
        await client.RegisterAndLoginAsync();
        var route = $"/api/tasks/{Guid.NewGuid()}";
        using var get = await client.GetAsync(route);
        using var update = await client.SendJsonAsync(HttpMethod.Put, route, ApiClientExtensions.ValidTask());
        using var delete = await client.SendJsonAsync(HttpMethod.Delete, route);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
    }
}
