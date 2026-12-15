using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskForge.Application.Users;
using Xunit;

namespace TaskForge.Tests.Integration;

public class RefreshTokenTests : IDisposable
{
    private readonly CustomWebApplicationFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private async Task<(HttpClient Client, AuthResult Auth)> RegisterAsync(string email = "rotator@example.com")
    {
        var client = _factory.CreateClient();
        var (auth, response) = await TestHelpers.RegisterAsync(client, email, "Rotator");
        response.EnsureSuccessStatusCode();
        return (client, auth!);
    }

    [Fact]
    public async Task Refresh_rotates_the_token_pair_and_the_new_access_token_works()
    {
        var (client, auth) = await RegisterAsync();

        var response = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = auth.RefreshToken });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var rotated = await response.Content.ReadFromJsonAsync<AuthResult>();
        Assert.NotEqual(auth.RefreshToken, rotated!.RefreshToken);
        Assert.Equal(auth.UserId, rotated.UserId);

        // The rotated access token authenticates.
        TestHelpers.Authenticate(client, rotated.Token);
        var me = await client.GetAsync("/api/users/me");
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }

    [Fact]
    public async Task A_rejected_token_pair_cannot_be_reused_and_the_successor_is_killed()
    {
        var (client, auth) = await RegisterAsync();

        var first = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = auth.RefreshToken });
        var rotated = await first.Content.ReadFromJsonAsync<AuthResult>();

        // Replaying the rotated-away token is a reuse signal...
        var reuse = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = auth.RefreshToken });

        Assert.Equal(HttpStatusCode.BadRequest, reuse.StatusCode);
        var problem = await reuse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("auth.refresh_token_reuse", problem.GetProperty("error").GetString());

        // ...and the successor it points to dies with it (one-hop family kill).
        var successor = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = rotated!.RefreshToken });

        Assert.Equal(HttpStatusCode.BadRequest, successor.StatusCode);
    }

    [Fact]
    public async Task An_unknown_refresh_token_is_rejected()
    {
        var (client, _) = await RegisterAsync();

        var response = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = "not-a-real-token" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("auth.invalid_refresh_token", problem.GetProperty("error").GetString());
    }

    [Fact]
    public async Task Logout_revokes_the_token_and_is_idempotent()
    {
        var (client, auth) = await RegisterAsync();

        var logout = await client.PostAsJsonAsync("/api/auth/logout", new { refreshToken = auth.RefreshToken });
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        // Logging out again is a no-op success.
        var again = await client.PostAsJsonAsync("/api/auth/logout", new { refreshToken = auth.RefreshToken });
        Assert.Equal(HttpStatusCode.NoContent, again.StatusCode);

        // The token can no longer be exchanged.
        var refresh = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = auth.RefreshToken });
        Assert.Equal(HttpStatusCode.BadRequest, refresh.StatusCode);
        var problem = await refresh.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("auth.invalid_refresh_token", problem.GetProperty("error").GetString());
    }
}
