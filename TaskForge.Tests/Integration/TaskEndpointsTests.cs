using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskForge.Application.Common.Models;
using TaskForge.Application.Projects;
using TaskForge.Application.Tasks;
using Xunit;

namespace TaskForge.Tests.Integration;

public class TaskEndpointsTests : IDisposable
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

    [Fact]
    public async Task Create_task_returns_201_with_generated_key()
    {
        var (client, project) = await CreateOwnerWithProjectAsync();

        var (task, response) = await TestHelpers.CreateTaskAsync(client, project.Id, "Write the README", TaskPriority.High);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("TF-1", task.Key);
        Assert.Equal(TaskStatus.Backlog.ToString(), task.Status);
    }

    [Fact]
    public async Task A_valid_transition_succeeds()
    {
        var (client, project) = await CreateOwnerWithProjectAsync();

        var (task, _) = await TestHelpers.CreateTaskAsync(client, project.Id, "Write the README");

        var response = await client.PatchAsJsonAsync(
            $"/api/projects/{project.Id}/tasks/{task.TaskNumber}/status",
            new { targetStatus = TaskStatus.Todo.ToString() });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var moved = await response.Content.ReadFromJsonAsync<TaskResult>();
        Assert.Equal(TaskStatus.Todo.ToString(), moved!.Status);
    }

    [Fact]
    public async Task An_invalid_transition_returns_422()
    {
        var (client, project) = await CreateOwnerWithProjectAsync();

        var (task, _) = await TestHelpers.CreateTaskAsync(client, project.Id, "Write the README");

        // Backlog -> Done is not in the state machine.
        var response = await client.PatchAsJsonAsync(
            $"/api/projects/{project.Id}/tasks/{task.TaskNumber}/status",
            new { targetStatus = TaskStatus.Done.ToString() });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("business_rule_violated", problem.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Completing_then_reopening_clears_CompletedAt()
    {
        var (client, project) = await CreateOwnerWithProjectAsync();

        var (task, _) = await TestHelpers.CreateTaskAsync(client, project.Id, "Write the README");

        await client.PatchAsJsonAsync(
            $"/api/projects/{project.Id}/tasks/{task.TaskNumber}/status",
            new { targetStatus = TaskStatus.Todo.ToString() });

        var doneResponse = await client.PatchAsJsonAsync(
            $"/api/projects/{project.Id}/tasks/{task.TaskNumber}/status",
            new { targetStatus = TaskStatus.Done.ToString() });

        var done = await doneResponse.Content.ReadFromJsonAsync<TaskResult>();
        Assert.NotNull(done!.CompletedAt);

        var reopenedResponse = await client.PatchAsJsonAsync(
            $"/api/projects/{project.Id}/tasks/{task.TaskNumber}/status",
            new { targetStatus = TaskStatus.InProgress.ToString() });

        var reopened = await reopenedResponse.Content.ReadFromJsonAsync<TaskResult>();
        Assert.Null(reopened!.CompletedAt);
    }

    [Fact]
    public async Task A_viewer_cannot_create_tasks()
    {
        var (owner, project) = await CreateOwnerWithProjectAsync();

        await owner.PostAsJsonAsync(
            $"/api/projects/{project.Id}/members",
            new { email = "viewer@example.com", role = ProjectRole.Viewer.ToString() });

        var viewer = await TestHelpers.CreateAuthenticatedClientAsync(_factory, "viewer@example.com", "Viewer");

        var (_, response) = await TestHelpers.CreateTaskAsync(viewer, project.Id, "Sneaky task");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Assigning_to_a_non_member_returns_403()
    {
        var (client, project) = await CreateOwnerWithProjectAsync();

        // The user exists, but is not a member of this project.
        await TestHelpers.CreateAuthenticatedClientAsync(_factory, "outsider@example.com", "Outsider");

        var (task, _) = await TestHelpers.CreateTaskAsync(client, project.Id, "Write the README");

        var response = await client.PatchAsJsonAsync(
            $"/api/projects/{project.Id}/tasks/{task.TaskNumber}/assignee",
            new { assigneeEmail = "outsider@example.com" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Assigning_to_an_unknown_email_returns_404()
    {
        var (client, project) = await CreateOwnerWithProjectAsync();

        var (task, _) = await TestHelpers.CreateTaskAsync(client, project.Id, "Write the README");

        var response = await client.PatchAsJsonAsync(
            $"/api/projects/{project.Id}/tasks/{task.TaskNumber}/assignee",
            new { assigneeEmail = "ghost@example.com" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Listing_tasks_supports_status_filter()
    {
        var (client, project) = await CreateOwnerWithProjectAsync();

        var (first, _) = await TestHelpers.CreateTaskAsync(client, project.Id, "First");
        await TestHelpers.CreateTaskAsync(client, project.Id, "Second");

        await client.PatchAsJsonAsync(
            $"/api/projects/{project.Id}/tasks/{first.TaskNumber}/status",
            new { targetStatus = TaskStatus.Todo.ToString() });

        var response = await client.GetAsync($"/api/projects/{project.Id}/tasks?status={TaskStatus.Todo}");

        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"GET tasks?status -> {(int)response.StatusCode}: {body}");

        var page = JsonSerializer.Deserialize<PagedList<TaskSummaryResult>>(
            body,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        var item = Assert.Single(page!.Items);
        Assert.Equal("First", item.Title);
        Assert.Equal("TF-1", item.Key);
    }

    [Fact]
    public async Task Getting_a_missing_task_returns_404()
    {
        var (client, project) = await CreateOwnerWithProjectAsync();

        var response = await client.GetAsync($"/api/projects/{project.Id}/tasks/999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Task_numbers_are_claimed_sequentially_from_the_project_sequence()
    {
        var (client, project) = await CreateOwnerWithProjectAsync();

        var (first, _) = await TestHelpers.CreateTaskAsync(client, project.Id, "One");
        var (second, _) = await TestHelpers.CreateTaskAsync(client, project.Id, "Two");
        var (third, _) = await TestHelpers.CreateTaskAsync(client, project.Id, "Three");

        Assert.Equal("TF-1", first.Key);
        Assert.Equal("TF-2", second.Key);
        Assert.Equal("TF-3", third.Key);
    }

    [Fact]
    public async Task Each_project_numbers_its_tasks_independently()
    {
        var (client, project) = await CreateOwnerWithProjectAsync();

        await TestHelpers.CreateTaskAsync(client, project.Id, "One");
        await TestHelpers.CreateTaskAsync(client, project.Id, "Two");

        // A second project starts its own sequence at 1.
        var (other, response) = await TestHelpers.CreateProjectAsync(client, "Task Sequel", "TS");
        response.EnsureSuccessStatusCode();

        var (firstOfOther, _) = await TestHelpers.CreateTaskAsync(client, other.Id, "Fresh");

        Assert.Equal("TS-1", firstOfOther.Key);
    }
}
