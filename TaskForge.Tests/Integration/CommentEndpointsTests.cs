using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskForge.Application.Comments;
using TaskForge.Application.Projects;
using TaskForge.Application.Tasks;
using Xunit;

namespace TaskForge.Tests.Integration;

public class CommentEndpointsTests : IDisposable
{
    private readonly CustomWebApplicationFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private async Task<(HttpClient Client, ProjectResult Project, TaskResult Task)> CreateOwnerWithTaskAsync()
    {
        var client = await TestHelpers.CreateAuthenticatedClientAsync(_factory, "owner@example.com", "Owner");
        var (project, _) = await TestHelpers.CreateProjectAsync(client, "Task Forge", "TF");
        var (task, _) = await TestHelpers.CreateTaskAsync(client, project.Id, "Write the README");
        return (client, project, task);
    }

    private static async Task<CommentResult> AddCommentAsync(HttpClient client, int projectId, int taskNumber, string body)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/projects/{projectId}/tasks/{taskNumber}/comments",
            new { body });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return (await response.Content.ReadFromJsonAsync<CommentResult>())!;
    }

    [Fact]
    public async Task A_member_can_comment_on_a_task()
    {
        var (client, project, task) = await CreateOwnerWithTaskAsync();

        var comment = await AddCommentAsync(client, project.Id, task.TaskNumber, "  Ship it.  ");

        Assert.Equal("Ship it.", comment.Body);
        Assert.True(comment.TaskItemId > 0);
    }

    [Fact]
    public async Task A_viewer_cannot_comment()
    {
        var (owner, project, task) = await CreateOwnerWithTaskAsync();

        await owner.PostAsJsonAsync(
            $"/api/projects/{project.Id}/members",
            new { email = "viewer@example.com", role = ProjectRole.Viewer.ToString() });

        var viewer = await TestHelpers.CreateAuthenticatedClientAsync(_factory, "viewer@example.com", "Viewer");

        var response = await viewer.PostAsJsonAsync(
            $"/api/projects/{project.Id}/tasks/{task.TaskNumber}/comments",
            new { body = "Sneaky comment" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Comments_are_listed_in_chronological_order()
    {
        var (client, project, task) = await CreateOwnerWithTaskAsync();

        await AddCommentAsync(client, project.Id, task.TaskNumber, "First");
        await AddCommentAsync(client, project.Id, task.TaskNumber, "Second");

        var response = await client.GetAsync($"/api/projects/{project.Id}/tasks/{task.TaskNumber}/comments");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var list = await response.Content.ReadFromJsonAsync<JsonElement>();
        var items = list.GetProperty("items");

        Assert.Equal(2, items.GetArrayLength());
        Assert.Equal("First", items[0].GetProperty("body").GetString());
        Assert.Equal("Second", items[1].GetProperty("body").GetString());
    }

    [Fact]
    public async Task The_author_can_edit_their_comment()
    {
        var (client, project, task) = await CreateOwnerWithTaskAsync();
        var comment = await AddCommentAsync(client, project.Id, task.TaskNumber, "First draft");

        var response = await client.PutAsJsonAsync(
            $"/api/projects/{project.Id}/tasks/{task.TaskNumber}/comments/{comment.Id}",
            new { body = "Final wording" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var edited = await response.Content.ReadFromJsonAsync<CommentResult>();
        Assert.Equal("Final wording", edited!.Body);
        Assert.NotNull(edited.ModifiedAt);
    }

    [Fact]
    public async Task A_non_author_member_cannot_edit_a_comment()
    {
        var (owner, project, task) = await CreateOwnerWithTaskAsync();
        var comment = await AddCommentAsync(owner, project.Id, task.TaskNumber, "Owner's words");

        var member = await TestHelpers.CreateAuthenticatedClientAsync(_factory, "member@example.com", "Member");
        await owner.PostAsJsonAsync(
            $"/api/projects/{project.Id}/members",
            new { email = "member@example.com", role = ProjectRole.Member.ToString() });

        var response = await member.PutAsJsonAsync(
            $"/api/projects/{project.Id}/tasks/{task.TaskNumber}/comments/{comment.Id}",
            new { body = "Tampered" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task The_owner_can_delete_another_users_comment()
    {
        var (owner, project, task) = await CreateOwnerWithTaskAsync();

        var member = await TestHelpers.CreateAuthenticatedClientAsync(_factory, "member@example.com", "Member");
        await owner.PostAsJsonAsync(
            $"/api/projects/{project.Id}/members",
            new { email = "member@example.com", role = ProjectRole.Member.ToString() });

        var comment = await AddCommentAsync(member, project.Id, task.TaskNumber, "Please remove this");

        var response = await owner.DeleteAsync(
            $"/api/projects/{project.Id}/tasks/{task.TaskNumber}/comments/{comment.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var list = await owner.GetFromJsonAsync<JsonElement>(
            $"/api/projects/{project.Id}/tasks/{task.TaskNumber}/comments");
        Assert.Equal(0, list.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task A_non_member_gets_404_when_listing_and_403_when_commenting()
    {
        var (_, project, task) = await CreateOwnerWithTaskAsync();

        var outsider = await TestHelpers.CreateAuthenticatedClientAsync(_factory, "outsider@example.com", "Outsider");

        // Reading follows the no-existence-disclosure rule: 404, not 403.
        var listResponse = await outsider.GetAsync(
            $"/api/projects/{project.Id}/tasks/{task.TaskNumber}/comments");
        Assert.Equal(HttpStatusCode.NotFound, listResponse.StatusCode);

        var postResponse = await outsider.PostAsJsonAsync(
            $"/api/projects/{project.Id}/tasks/{task.TaskNumber}/comments",
            new { body = "Let me in" });
        Assert.Equal(HttpStatusCode.Forbidden, postResponse.StatusCode);
    }
}
