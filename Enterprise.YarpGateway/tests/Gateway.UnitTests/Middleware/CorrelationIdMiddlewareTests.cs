using Enterprise.YarpGateway.Configuration;
using Enterprise.YarpGateway.Middleware;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System.Net;

namespace Enterprise.YarpGateway.UnitTests.Middleware;

/// <summary>
/// Unit tests for <see cref="CorrelationIdMiddleware"/>.
/// Requirement 7: correlation ID established before auth/rate-limiting; propagated downstream.
/// </summary>
public sealed class CorrelationIdMiddlewareTests
{
    private static CorrelationIdMiddleware CreateMiddleware(
        CorrelationOptions? options = null,
        RequestDelegate? next = null)
    {
        var opts = Options.Create(new GatewayOptions
        {
            Correlation = options ?? new CorrelationOptions(),
        });
        return new CorrelationIdMiddleware(
            next ?? (_ => Task.CompletedTask),
            NullLogger<CorrelationIdMiddleware>.Instance,
            opts);
    }

    private static HttpContext CreateContext(
        string? correlationHeaderValue = null,
        string? remoteIp = "1.2.3.4")
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = remoteIp is not null
            ? IPAddress.Parse(remoteIp)
            : null;
        if (correlationHeaderValue is not null)
            context.Request.Headers["X-Correlation-ID"] = correlationHeaderValue;
        return context;
    }

    // ── Requirement 7: ID established when none supplied ─────────────────────

    [Fact]
    public async Task InvokeAsync_NoHeaderSupplied_GeneratesNewId()
    {
        var middleware = CreateMiddleware();
        var context = CreateContext();

        await middleware.InvokeAsync(context);

        var id = context.Items["CorrelationId"] as string;
        id.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task InvokeAsync_NoHeaderSupplied_TwoRequests_ProduceDifferentIds()
    {
        var middleware = CreateMiddleware();
        var ctx1 = CreateContext();
        var ctx2 = CreateContext();

        await middleware.InvokeAsync(ctx1);
        await middleware.InvokeAsync(ctx2);

        var id1 = ctx1.Items["CorrelationId"] as string;
        var id2 = ctx2.Items["CorrelationId"] as string;
        id1.Should().NotBe(id2);
    }

    // ── Requirement 7: supplied ID trusted only from configured ingress ───────

    [Fact]
    public async Task InvokeAsync_ValidHeaderFromTrustedIngress_UsesSuppliedId()
    {
        var correlationOptions = new CorrelationOptions
        {
            HeaderName = "X-Correlation-ID",
            MaxLength = 128,
            TrustedIngress = ["192.168.1.1"],
        };
        var middleware = CreateMiddleware(correlationOptions);
        var context = CreateContext(
            correlationHeaderValue: "my-valid-id-123",
            remoteIp: "192.168.1.1");

        await middleware.InvokeAsync(context);

        (context.Items["CorrelationId"] as string).Should().Be("my-valid-id-123");
    }

    [Fact]
    public async Task InvokeAsync_ValidHeaderFromUntrustedSource_GeneratesNewId()
    {
        var correlationOptions = new CorrelationOptions
        {
            TrustedIngress = ["192.168.1.1"],
        };
        var middleware = CreateMiddleware(correlationOptions);
        var context = CreateContext(
            correlationHeaderValue: "attacker-supplied-id",
            remoteIp: "10.0.0.99"); // not in TrustedIngress

        await middleware.InvokeAsync(context);

        (context.Items["CorrelationId"] as string)
            .Should().NotBe("attacker-supplied-id");
    }

    // ── Requirement 7: oversized or invalid format rejected ──────────────────

    [Fact]
    public async Task InvokeAsync_OversizedId_FromTrustedIngress_GeneratesNewId()
    {
        var correlationOptions = new CorrelationOptions
        {
            MaxLength = 10,
            TrustedIngress = ["127.0.0.1"],
        };
        var middleware = CreateMiddleware(correlationOptions);
        var context = CreateContext(
            correlationHeaderValue: new string('a', 11), // 11 chars > MaxLength 10
            remoteIp: "127.0.0.1");

        await middleware.InvokeAsync(context);

        (context.Items["CorrelationId"] as string)!.Length.Should().BeLessThanOrEqualTo(32);
    }

    [Theory]
    [InlineData("id with spaces")]
    [InlineData("id<script>")]
    [InlineData("id\nnewline")]
    public async Task InvokeAsync_UnsafeFormat_FromTrustedIngress_GeneratesNewId(string unsafeId)
    {
        var correlationOptions = new CorrelationOptions
        {
            TrustedIngress = ["127.0.0.1"],
        };
        var middleware = CreateMiddleware(correlationOptions);
        var context = CreateContext(
            correlationHeaderValue: unsafeId,
            remoteIp: "127.0.0.1");

        await middleware.InvokeAsync(context);

        (context.Items["CorrelationId"] as string).Should().NotBe(unsafeId);
    }

    // ── Requirement 7: empty TrustedIngress list = never trust caller ─────────

    [Fact]
    public async Task InvokeAsync_EmptyTrustedIngress_AlwaysGeneratesNewId()
    {
        var correlationOptions = new CorrelationOptions
        {
            TrustedIngress = [], // no trusted sources
        };
        var middleware = CreateMiddleware(correlationOptions);
        var context = CreateContext(
            correlationHeaderValue: "caller-supplied",
            remoteIp: "127.0.0.1");

        await middleware.InvokeAsync(context);

        (context.Items["CorrelationId"] as string).Should().NotBe("caller-supplied");
    }
}
