using Microsoft.AspNetCore.Mvc.Testing;
using FluentAssertions;

namespace Enterprise.YarpGateway.IntegrationTests;

/// <summary>
/// Smoke tests verifying the gateway application starts up correctly.
/// Phase 1 baseline: build succeeds and health endpoints respond.
/// Full routing, authentication and resilience tests added in Phases 2–4.
/// </summary>
public sealed class GatewayStartupTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public GatewayStartupTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            // Override configuration for testing: use development signing key profile.
            builder.UseSetting("Gateway:Authentication:UseDevelopmentSigningKey", "true");
            builder.UseSetting(
                "Gateway:Authentication:DevelopmentSigningKey",
                "integration-test-signing-key-32chars!");
            builder.UseSetting("Gateway:Authentication:Audience", "enterprise-gateway");
            builder.UseSetting("ASPNETCORE_ENVIRONMENT", "Development");
        });
    }

    [Fact]
    public async Task HealthLive_Returns200()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/health/live");

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
    }

    [Fact]
    public async Task HealthReady_Returns200()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/health/ready");

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
    }

    [Fact]
    public async Task UnmatchedRoute_Returns404_WithoutProxying()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/nonexistent");

        // Requirement 1: unmatched routes return gateway-owned not-found, not proxied.
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.NotFound);
    }
}
