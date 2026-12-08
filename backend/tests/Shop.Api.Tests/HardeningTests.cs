using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Shop.Api.Tests;

public class StartupValidationTests
{
    private static readonly Dictionary<string, string?> ValidSettings = new()
    {
        ["ConnectionStrings:Default"] = "Host=localhost;Database=unused",
        ["Jwt:Key"] = "test-only-signing-key-0123456789-abcdefghij",
        ["Cors:AllowedOrigins:0"] = "https://shop.example.test",
    };

    private static WebApplicationFactory<Program> Factory(string environment, Action<Dictionary<string, string?>> change)
    {
        var settings = new Dictionary<string, string?>(ValidSettings);
        change(settings);
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(settings));
        });
    }

    [Fact]
    public void Production_WithValidSettings_Starts()
    {
        using var factory = Factory("Production", _ => { });
        using var client = factory.CreateClient();
    }

    [Fact]
    public void Startup_WithoutJwtKey_FailsWithClearMessage()
    {
        using var factory = Factory("Production", s => s.Remove("Jwt:Key"));

        var act = () => factory.CreateClient();

        act.Should().Throw<Exception>().Which.ToString().Should().Contain("Jwt:Key");
    }

    [Fact]
    public void Startup_WithoutConnectionString_FailsWithClearMessage()
    {
        using var factory = Factory("Production", s => s.Remove("ConnectionStrings:Default"));

        var act = () => factory.CreateClient();

        act.Should().Throw<Exception>().Which.ToString().Should().Contain("ConnectionStrings:Default");
    }

    [Fact]
    public void Production_WithoutAllowedOrigins_FailsWithClearMessage()
    {
        using var factory = Factory("Production", s => s.Remove("Cors:AllowedOrigins:0"));

        var act = () => factory.CreateClient();

        act.Should().Throw<Exception>().Which.ToString().Should().Contain("Cors:AllowedOrigins");
    }
}

[Collection(ApiCollection.Name)]
public class SecurityHeaderTests(ApiFixture factory)
{
    [Fact]
    public async Task Responses_CarryTheSecurityHeaders()
    {
        var response = await factory.CreateApiClient().GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.GetValues("X-Content-Type-Options").Should().Equal("nosniff");
        response.Headers.GetValues("X-Frame-Options").Should().Equal("DENY");
        response.Headers.GetValues("Referrer-Policy").Should().Equal("strict-origin-when-cross-origin");
    }

    [Fact]
    public async Task OutsideDevelopment_ResponsesCarryHsts()
    {
        // The HSTS middleware skips localhost, so ask for a real host name.
        var response = await factory.CreateApiClient().GetAsync("https://shop.example.test/health");

        response.Headers.Contains("Strict-Transport-Security").Should().BeTrue();
    }
}
