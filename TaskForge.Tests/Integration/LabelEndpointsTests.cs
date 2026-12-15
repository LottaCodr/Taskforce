using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskForge.Application.Labels;
using TaskForge.Application.Projects;
using TaskForge.Application.Tasks;
using Xunit;

namespace TaskForge.Tests.Integration;

public class LabelEndpointsTests : IDisposable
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

    private static async Task<LabelResult> CreateLabelAsync(HttpClient client, int projectId, string name, string? color = null)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/projects/{projectId}/labels",
            new { name, color });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return (await response.Content.ReadFromJsonAsync<LabelResult>())!;
    }

    [Fact]
    public async Task The_owner_creates_a_label()
    {
        var (client, project) = await CreateOwnerWithProjectAsync();

        var label = await CreateLabelAsync(client, project.Id, "Bug", "#ff0000");

        Assert.Equal("Bug", label.Name);
        Assert.Equal("#ff0000", label.Color);
    }

    [Fact]
    public async Task A_duplicate_label_name_returns_400()
    {
        var (client, project) = await CreateOwnerWithProjectAsync();

        await CreateLabelAsync(client, project.Id, "Bug");

        var response = await client.PostAsJsonAsync(
            $"/api/projects/{project.Id}/labels",
            new { name = "Bug", color = (string?)null });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("labels.duplicate_name", problem.GetProperty("error").GetString());
    }

    [Fact]
    public async Task A_member_cannot_create_labels()
    {
        var (owner, project) = await CreateOwnerWithProjectAsync();

        var member = await TestHelpers.CreateAuthenticatedClientAsync(_factory, "member@example.com", "Member");
        await owner.PostAsJsonAsync(
            $"/api/projects/{project.Id}/members",
            new { email = "member@example.com", role = ProjectRole.Member.ToString() });

        var response = await member.PostAsJsonAsync(
            $"/api/projects/{project.Id}/labels",
            new { name = "Bug", color = (string?)null });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Labels_appear_on_the_task()
    {
        var (client, project) = await CreateOwnerWithProjectAsync();
        var label = await CreateLabelAsync(client, project.Id, "Bug");
        var (task, _) = await TestHelpers.CreateTaskAsync(client, project.Id, "Fix the bug");

        var response = await client.PutAsJsonAsync(
            $"/api/projects/{project.Id}/tasks/{task.TaskNumber}/labels",
            new { labelIds = new[] { label.Id } });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updated = await response.Content.ReadFromJsonAsync<TaskResult>();
        Assert.Single(updated!.Labels);
        Assert.Equal("Bug", updated.Labels[0].Name);
    }

    [Fact]
    public async Task Tasks_can_be_filtered_by_label()
    {
        var (client, project) = await CreateOwnerWithProjectAsync();
        var label = await CreateLabelAsync(client, project.Id, "Bug");

        var (labelled, _) = await TestHelpers.CreateTaskAsync(client, project.Id, "Fix the bug");
        await TestHelpers.CreateTaskAsync(client, project.Id, "Write the docs");

        await client.PutAsJsonAsync(
            $"/api/projects/{project.Id}/tasks/{labelled.TaskNumber}/labels",
            new { labelIds = new[] { label.Id } });

        var response = await client.GetAsync($"/api/projects/{project.Id}/tasks?labelId={label.Id}");
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"GET tasks?labelId -> {(int)response.StatusCode}: {body}");

        var list = JsonDocument.Parse(body).RootElement;

        Assert.Equal(1, list.GetProperty("items").GetArrayLength());
        Assert.Equal(
            "Fix the bug",
            list.GetProperty("items")[0].GetProperty("title").GetString());
    }

    [Fact]
    public async Task Tasks_can_be_searched_by_text()
    {
        var (client, project) = await CreateOwnerWithProjectAsync();

        await TestHelpers.CreateTaskAsync(client, project.Id, "Fix the login bug");
        await TestHelpers.CreateTaskAsync(client, project.Id, "Write the documentation");

        var response = await client.GetAsync($"/api/projects/{project.Id}/tasks?search=login");
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"GET tasks?search -> {(int)response.StatusCode}: {body}");

        var list = JsonDocument.Parse(body).RootElement;

        Assert.Equal(1, list.GetProperty("items").GetArrayLength());
        Assert.Equal(
            "Fix the login bug",
            list.GetProperty("items")[0].GetProperty("title").GetString());
    }

    [Fact]
    public async Task Setting_unknown_label_ids_returns_400()
    {
        var (client, project) = await CreateOwnerWithProjectAsync();
        var (task, _) = await TestHelpers.CreateTaskAsync(client, project.Id, "Fix the bug");

        var response = await client.PutAsJsonAsync(
            $"/api/projects/{project.Id}/tasks/{task.TaskNumber}/labels",
            new { labelIds = new[] { 9999 } });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("labels.not_found", problem.GetProperty("error").GetString());
    }

    [Fact]
    public async Task Deleting_a_label_detaches_it_from_tasks()
    {
        var (client, project) = await CreateOwnerWithProjectAsync();
        var label = await CreateLabelAsync(client, project.Id, "Bug");
        var (task, _) = await TestHelpers.CreateTaskAsync(client, project.Id, "Fix the bug");

        await client.PutAsJsonAsync(
            $"/api/projects/{project.Id}/tasks/{task.TaskNumber}/labels",
            new { labelIds = new[] { label.Id } });

        var deleteResponse = await client.DeleteAsync($"/api/projects/{project.Id}/labels/{label.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var updated = await client.GetFromJsonAsync<TaskResult>(
            $"/api/projects/{project.Id}/tasks/{task.TaskNumber}");
        Assert.Empty(updated!.Labels);
    }
}
