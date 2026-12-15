using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskForge.Application.Projects;
using TaskForge.Application.Tasks;
using Xunit;

namespace TaskForge.Tests.Integration;

public class IdempotencyTests : IDisposable
{
    private readonly CustomWebApplicationFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private async Task<(HttpClient Client, ProjectResult Project)> CreateOwnerWithProjectAsync()
    {
        var client = await TestHelpers.CreateAuthenticatedClientAsync(_factory, "owner@example.com", "Owner");
        var (project, response) = await TestHelpers.CreateProjectAsync(client, "Task Forge", "TF");
        response.EnsureSuccessStatusCode();
        return (client, project);
    }

    private static Task<HttpResponseMessage> PostTaskWithKeyAsync(
        HttpClient client,
        int projectId,
        string title,
        string key)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/projects/{projectId}/tasks")
        {
            Content = JsonContent.Create(new
            {
                title,
                description = (string?)null,
                priority = TaskPriority.Medium,
                dueDate = (DateTime?)null
            })
        };

        request.Headers.Add("Idempotency-Key", key);

        return client.SendAsync(request);
    }

    [Fact]
    public async Task A_retried_create_replays_the_same_response_and_creates_one_task()
    {
        var (client, project) = await CreateOwnerWithProjectAsync();

        var first = await PostTaskWithKeyAsync(client, project.Id, "Idempotent task", "key-1");
        var second = await PostTaskWithKeyAsync(client, project.Id, "Idempotent task", "key-1");

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);

        // The replay is byte-identical: same task number, same body.
        var body1 = await first.Content.ReadAsStringAsync();
        var body2 = await second.Content.ReadAsStringAsync();
        Assert.Equal(body1, body2);

        var firstTask = JsonSerializer.Deserialize<TaskResult>(body1,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        Assert.Equal("TF-1", firstTask!.Key);

        // And only one task actually exists.
        var list = await client.GetFromJsonAsync<JsonElement>($"/api/projects/{project.Id}/tasks");
        Assert.Equal(1, list.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task The_same_key_with_a_different_payload_is_rejected()
    {
        var (client, project) = await CreateOwnerWithProjectAsync();

        var first = await PostTaskWithKeyAsync(client, project.Id, "First shape", "key-2");
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var second = await PostTaskWithKeyAsync(client, project.Id, "Different shape", "key-2");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, second.StatusCode);
        var problem = await second.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("idempotency.payload_mismatch", problem.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Requests_without_a_key_are_unaffected()
    {
        var (client, project) = await CreateOwnerWithProjectAsync();

        var (first, _) = await TestHelpers.CreateTaskAsync(client, project.Id, "One");
        var (second, _) = await TestHelpers.CreateTaskAsync(client, project.Id, "Two");

        // No header means no idempotency: both creates run.
        Assert.Equal("TF-1", first.Key);
        Assert.Equal("TF-2", second.Key);
    }
}
