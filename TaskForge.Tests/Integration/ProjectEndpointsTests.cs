using System.Net;
using System.Net.Http.Json;
using TaskForge.Application.Common.Models;
using TaskForge.Application.Projects;
using Xunit;

namespace TaskForge.Tests.Integration;

public class ProjectEndpointsTests : IDisposable
{
    private readonly CustomWebApplicationFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task Create_project_derives_the_key_and_returns_201()
    {
        var client = await TestHelpers.CreateAuthenticatedClientAsync(_factory, "owner@example.com", "Owner");

        var (project, response) = await TestHelpers.CreateProjectAsync(client, "Task Forge");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("TF", project.Key);
        Assert.Equal(ProjectRole.Owner.ToString(), project.Role);
    }

    [Fact]
    public async Task Create_project_with_duplicate_key_returns_400()
    {
        var client = await TestHelpers.CreateAuthenticatedClientAsync(_factory, "owner@example.com", "Owner");

        await TestHelpers.CreateProjectAsync(client, "Task Forge", "TF");

        var (_, response) = await TestHelpers.CreateProjectAsync(client, "Task Force", "TF");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task My_projects_lists_projects_the_user_belongs_to()
    {
        var client = await TestHelpers.CreateAuthenticatedClientAsync(_factory, "owner@example.com", "Owner");

        await TestHelpers.CreateProjectAsync(client, "Task Forge", "TF");

        var response = await client.GetAsync("/api/projects?page=1&pageSize=10");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var page = await response.Content.ReadFromJsonAsync<PagedList<ProjectSummaryResult>>();
        var item = Assert.Single(page!.Items);
        Assert.Equal("Task Forge", item.Name);
        Assert.Equal(0, item.TaskCount);
    }

    [Fact]
    public async Task Added_member_can_read_the_project()
    {
        var owner = await TestHelpers.CreateAuthenticatedClientAsync(_factory, "owner@example.com", "Owner");

        var (project, _) = await TestHelpers.CreateProjectAsync(owner, "Task Forge", "TF");

        // The invited user must already exist; membership is by account, not by invite.
        var member = await TestHelpers.CreateAuthenticatedClientAsync(_factory, "dev@example.com", "Dev");

        var addResponse = await owner.PostAsJsonAsync(
            $"/api/projects/{project.Id}/members",
            new { email = "dev@example.com", role = ProjectRole.Viewer.ToString() });

        Assert.Equal(HttpStatusCode.NoContent, addResponse.StatusCode);

        var getResponse = await member.GetAsync($"/api/projects/{project.Id}");

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var viewed = await getResponse.Content.ReadFromJsonAsync<ProjectResult>();
        Assert.Equal(ProjectRole.Viewer.ToString(), viewed!.Role);
    }

    [Fact]
    public async Task Non_member_getting_a_project_returns_404()
    {
        var owner = await TestHelpers.CreateAuthenticatedClientAsync(_factory, "owner@example.com", "Owner");

        var (project, _) = await TestHelpers.CreateProjectAsync(owner, "Task Forge", "TF");

        var stranger = await TestHelpers.CreateAuthenticatedClientAsync(_factory, "stranger@example.com", "Stranger");

        var response = await stranger.GetAsync($"/api/projects/{project.Id}");

        // Deliberately not 403: the project's existence is not disclosed.
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_viewer_cannot_manage_members()
    {
        var owner = await TestHelpers.CreateAuthenticatedClientAsync(_factory, "owner@example.com", "Owner");

        var (project, _) = await TestHelpers.CreateProjectAsync(owner, "Task Forge", "TF");

        await owner.PostAsJsonAsync(
            $"/api/projects/{project.Id}/members",
            new { email = "viewer@example.com", role = ProjectRole.Viewer.ToString() });

        var viewer = await TestHelpers.CreateAuthenticatedClientAsync(_factory, "viewer@example.com", "Viewer");

        var response = await viewer.PostAsJsonAsync(
            $"/api/projects/{project.Id}/members",
            new { email = "someone@example.com", role = ProjectRole.Member.ToString() });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Removing_the_owner_is_rejected_with_422()
    {
        var owner = await TestHelpers.CreateAuthenticatedClientAsync(_factory, "owner@example.com", "Owner");

        var (project, _) = await TestHelpers.CreateProjectAsync(owner, "Task Forge", "TF");

        var response = await owner.DeleteAsync($"/api/projects/{project.Id}/members?email=owner@example.com");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }
}
