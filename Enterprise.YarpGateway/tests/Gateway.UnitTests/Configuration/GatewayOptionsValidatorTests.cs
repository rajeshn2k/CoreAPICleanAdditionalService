using Enterprise.YarpGateway.Configuration;
using Microsoft.Extensions.Hosting;

namespace Enterprise.YarpGateway.UnitTests.Configuration;

/// <summary>
/// Unit tests for <see cref="GatewayOptionsValidator"/>.
/// Requirement 10: startup validation rejects invalid configuration.
/// Security: development signing key must be blocked outside Development.
/// </summary>
public sealed class GatewayOptionsValidatorTests
{
    // ── Helpers ───────────────────────────────────────────────────────────────

    private static GatewayOptionsValidator CreateValidator(string environmentName)
    {
        var env = new Mock<IHostEnvironment>();
        env.Setup(e => e.EnvironmentName).Returns(environmentName);
        // IsDevelopment() is an extension method on IHostEnvironment that checks EnvironmentName.
        // We replicate the check in the validator using IsDevelopment() — Moq can't directly
        // mock extension methods, so we use the real extension method via a concrete env stub.
        return new GatewayOptionsValidator(new FakeHostEnvironment(environmentName));
    }

    private static GatewayOptions BuildOptions(
        bool useDev = false,
        string? devKey = null,
        string? authority = "https://login.example.com",
        string? audience = "enterprise-gateway",
        int permitLimit = 100,
        int windowSeconds = 60,
        int queueLimit = 0,
        string correlationHeader = "X-Correlation-ID",
        int maxLength = 128,
        string userIdClaim = "sub",
        string rolesClaim = "roles") =>
        new()
        {
            Authentication = new AuthenticationOptions
            {
                UseDevelopmentSigningKey = useDev,
                DevelopmentSigningKey = devKey,
                Authority = authority,
                Audience = audience,
            },
            RateLimiting = new RateLimitingOptions
            {
                PermitLimit = permitLimit,
                WindowSeconds = windowSeconds,
                QueueLimit = queueLimit,
            },
            Correlation = new CorrelationOptions
            {
                HeaderName = correlationHeader,
                MaxLength = maxLength,
            },
            IdentityPropagation = new IdentityPropagationOptions
            {
                UserIdClaimType = userIdClaim,
                RolesClaimType = rolesClaim,
            },
        };

    // ── Security: dev signing key blocked in production ───────────────────────

    [Fact]
    public void Validate_DevSigningKey_InProduction_ReturnsFailure()
    {
        var validator = CreateValidator("Production");
        var options = BuildOptions(
            useDev: true,
            authority: "https://login.example.com",
            audience: "enterprise-gateway");

        var result = validator.Validate(null, options);

        result.Failed.Should().BeTrue();
        result.FailureMessage.Should().Contain("UseDevelopmentSigningKey");
    }

    [Fact]
    public void Validate_DevSigningKey_InDevelopment_Succeeds()
    {
        var validator = CreateValidator("Development");
        var options = BuildOptions(
            useDev: true,
            devKey: "some-32-char-dev-key-for-testing!",
            authority: null,
            audience: "enterprise-gateway");

        var result = validator.Validate(null, options);

        result.Failed.Should().BeFalse();
    }

    // ── Production authority required ─────────────────────────────────────────

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Validate_MissingAuthority_InProduction_ReturnsFailure(string? authority)
    {
        var validator = CreateValidator("Production");
        var options = BuildOptions(useDev: false, authority: authority);

        var result = validator.Validate(null, options);

        result.Failed.Should().BeTrue();
        result.FailureMessage.Should().Contain("Authority");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Validate_MissingAudience_InProduction_ReturnsFailure(string? audience)
    {
        var validator = CreateValidator("Production");
        var options = BuildOptions(useDev: false, audience: audience);

        var result = validator.Validate(null, options);

        result.Failed.Should().BeTrue();
        result.FailureMessage.Should().Contain("Audience");
    }

    // ── Rate-limit bounds ─────────────────────────────────────────────────────

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_InvalidPermitLimit_ReturnsFailure(int permitLimit)
    {
        var validator = CreateValidator("Production");
        var options = BuildOptions(permitLimit: permitLimit);

        var result = validator.Validate(null, options);

        result.Failed.Should().BeTrue();
        result.FailureMessage.Should().Contain("PermitLimit");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Validate_InvalidWindowSeconds_ReturnsFailure(int windowSeconds)
    {
        var validator = CreateValidator("Production");
        var options = BuildOptions(windowSeconds: windowSeconds);

        var result = validator.Validate(null, options);

        result.Failed.Should().BeTrue();
        result.FailureMessage.Should().Contain("WindowSeconds");
    }

    // ── Correlation options ───────────────────────────────────────────────────

    [Fact]
    public void Validate_EmptyCorrelationHeaderName_ReturnsFailure()
    {
        var validator = CreateValidator("Production");
        var options = BuildOptions(correlationHeader: "");

        var result = validator.Validate(null, options);

        result.Failed.Should().BeTrue();
        result.FailureMessage.Should().Contain("HeaderName");
    }

    // ── Happy path ────────────────────────────────────────────────────────────

    [Fact]
    public void Validate_ValidProductionOptions_Succeeds()
    {
        var validator = CreateValidator("Production");
        var options = BuildOptions();

        var result = validator.Validate(null, options);

        result.Failed.Should().BeFalse();
    }

    // ── Minimal stub — avoids Moq mocking extension methods ──────────────────

    private sealed class FakeHostEnvironment : IHostEnvironment
    {
        public FakeHostEnvironment(string name) => EnvironmentName = name;
        public string EnvironmentName { get; set; }
        public string ApplicationName { get; set; } = "TestApp";
        public string ContentRootPath { get; set; } = "/";
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; }
            = new Microsoft.Extensions.FileProviders.NullFileProvider();
    }
}
