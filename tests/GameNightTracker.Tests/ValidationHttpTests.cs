using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace GameNightTracker.Tests;

// Sends a real HTTP request through the whole API, to prove invalid input becomes a 400.
// No database is needed: [ApiController] rejects the request before the controller action runs.
public class ValidationHttpTests
{
    [Fact]
    public async Task Post_player_without_email_returns_400()
    {
        // "Testing" keeps Development-only startup code out of this test.
        await using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Testing"));
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/players", new { name = "Ada" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Email", await response.Content.ReadAsStringAsync());
    }
}
