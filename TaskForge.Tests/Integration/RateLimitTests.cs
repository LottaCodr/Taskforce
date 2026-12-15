using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace TaskForge.Tests.Integration;

public class RateLimitTests : IDisposable
{
    private readonly CustomWebApplicationFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task Brute_forcing_the_auth_endpoint_eventually_gets_429()
    {
        var client = _factory.CreateClient();

        HttpResponseMessage last = null!;

        for (var i = 0; i < 11; i++)
        {
            last = await client.PostAsJsonAsync(
                "/api/auth/login",
                new { email = "brute@example.com", password = "Password123" });
        }

        // The fixed window allows 10 attempts per minute per IP; the 11th is
        // rejected before it ever reaches the credential check.
        Assert.Equal(HttpStatusCode.TooManyRequests, last.StatusCode);

        var problem = await last.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("rate.too_many_requests", problem.GetProperty("code").GetString());
    }
}
