using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskForge.Application.Users;
using TaskForge.Application.Users.Queries;
using Xunit;

namespace TaskForge.Tests.Integration;

public class AuthEndpointsTests : IDisposable
{
    private readonly CustomWebApplicationFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task Register_returns_201_with_a_token()
    {
        var client = TestHelpers.CreateClient(_factory);

        var (result, response) = await TestHelpers.RegisterAsync(client, "ada@example.com", "Ada Lovelace");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(result);
        Assert.False(string.IsNullOrWhiteSpace(result.Token));
        Assert.Equal("ada@example.com", result.Email);
        Assert.True(result.ExpiresAt > DateTime.UtcNow);
    }

    [Fact]
    public async Task Register_with_duplicate_email_returns_400()
    {
        var client = TestHelpers.CreateClient(_factory);

        await TestHelpers.RegisterAsync(client, "ada@example.com", "Ada Lovelace");

        var (_, response) = await TestHelpers.RegisterAsync(client, "ada@example.com", "Ada Again");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("auth.duplicate_email", body.GetProperty("error").GetString());
    }

    [Fact]
    public async Task Register_with_invalid_email_returns_400()
    {
        var client = TestHelpers.CreateClient(_factory);

        var (_, response) = await TestHelpers.RegisterAsync(client, "not-an-email", "Ada Lovelace");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_with_weak_password_returns_400()
    {
        var client = TestHelpers.CreateClient(_factory);

        var (_, response) = await TestHelpers.RegisterAsync(client, "ada@example.com", "Ada Lovelace", "short");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_with_correct_credentials_returns_a_token()
    {
        var client = TestHelpers.CreateClient(_factory);

        await TestHelpers.RegisterAsync(client, "ada@example.com", "Ada Lovelace");

        var response = await TestHelpers.LoginAsync(client, "ada@example.com", "Password123");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var auth = await response.Content.ReadFromJsonAsync<AuthResult>();
        Assert.False(string.IsNullOrWhiteSpace(auth!.Token));
    }

    [Fact]
    public async Task Login_with_wrong_password_returns_400()
    {
        var client = TestHelpers.CreateClient(_factory);

        await TestHelpers.RegisterAsync(client, "ada@example.com", "Ada Lovelace");

        var response = await TestHelpers.LoginAsync(client, "ada@example.com", "WrongPassword1");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Me_without_a_token_returns_401()
    {
        var client = TestHelpers.CreateClient(_factory);

        var response = await client.GetAsync("/api/users/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_with_a_valid_token_returns_the_profile()
    {
        var client = await TestHelpers.CreateAuthenticatedClientAsync(_factory, "ada@example.com", "Ada Lovelace");

        var response = await client.GetAsync("/api/users/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var me = await response.Content.ReadFromJsonAsync<MeResult>();
        Assert.Equal("ada@example.com", me!.Email);
        Assert.Equal("Ada Lovelace", me.DisplayName);
    }
}
