using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using TaskForge.Application.Projects;
using TaskForge.Application.Tasks;
using TaskForge.Application.Users;

namespace TaskForge.Tests;

public static class TestHelpers
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static HttpClient CreateClient(CustomWebApplicationFactory factory) => factory.CreateClient();

    public static async Task<(AuthResult Result, HttpResponseMessage Response)> RegisterAsync(
        HttpClient client,
        string email,
        string displayName,
        string password = "Password123")
    {
        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new { email, displayName, password });

        AuthResult? result = response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<AuthResult>(JsonOptions)
            : null;

        return (result!, response);
    }

    public static async Task<HttpResponseMessage> LoginAsync(
        HttpClient client,
        string email,
        string password)
    {
        return await client.PostAsJsonAsync("/api/auth/login", new { email, password });
    }

    public static async Task<HttpClient> CreateAuthenticatedClientAsync(
        CustomWebApplicationFactory factory,
        string email,
        string displayName)
    {
        var client = factory.CreateClient();

        var (auth, response) = await RegisterAsync(client, email, displayName);

        response.EnsureSuccessStatusCode();

        Authenticate(client, auth!.Token);

        return client;
    }

    public static void Authenticate(HttpClient client, string token) =>
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

    public static async Task<(ProjectResult Project, HttpResponseMessage Response)> CreateProjectAsync(
        HttpClient client,
        string name,
        string? key = null)
    {
        var response = await client.PostAsJsonAsync("/api/projects", new { name, key });

        ProjectResult? project = response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<ProjectResult>(JsonOptions)
            : null;

        return (project!, response);
    }

    public static async Task<(TaskResult Task, HttpResponseMessage Response)> CreateTaskAsync(
        HttpClient client,
        int projectId,
        string title,
        TaskPriority priority = TaskPriority.Medium)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/projects/{projectId}/tasks",
            new { title, description = (string?)null, priority, dueDate = (DateTime?)null });

        TaskResult? task = response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<TaskResult>(JsonOptions)
            : null;

        return (task!, response);
    }
}
