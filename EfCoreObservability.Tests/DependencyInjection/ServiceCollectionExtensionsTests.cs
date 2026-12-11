using EfCore.Observability.Abstractions;
using EfCore.Observability.Configuration;
using EfCore.Observability.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EfCore.Observability.Tests.DependencyInjection;

public sealed class ServiceCollectionExtensionsTests
{
    private static IConfiguration BuildConfiguration(Dictionary<string, string?>? values = null)
    {
        var dict = values ?? new Dictionary<string, string?>
        {
            ["EfCoreObservability:Enabled"] = "true",
            ["EfCoreObservability:SlowQueryThresholdMs"] = "1000",
            ["EfCoreObservability:CriticalQueryThresholdMs"] = "5000"
        };

        return new ConfigurationBuilder()
            .AddInMemoryCollection(dict)
            .Build();
    }

    [Fact]
    public void AddEfCoreObservability_RegistersOptions()
    {
        var services = new ServiceCollection();
        services.AddEfCoreObservability(BuildConfiguration());

        var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<EfCoreObservabilityOptions>>();

        Assert.NotNull(options.Value);
        Assert.True(options.Value.Enabled);
    }

    [Fact]
    public void AddEfCoreObservability_RegistersIDbErrorClassifier()
    {
        var services = new ServiceCollection();
        services.AddEfCoreObservability(BuildConfiguration());

        var provider = services.BuildServiceProvider();
        var classifier = provider.GetRequiredService<IDbErrorClassifier>();

        Assert.NotNull(classifier);
    }

    [Fact]
    public void AddEfCoreObservability_RegistersIDatabaseMetrics()
    {
        var services = new ServiceCollection();
        services.AddEfCoreObservability(BuildConfiguration());

        var provider = services.BuildServiceProvider();
        var metrics = provider.GetRequiredService<IDatabaseMetrics>();

        Assert.NotNull(metrics);
    }

    [Fact]
    public void AddEfCoreObservability_RegistersIDatabaseTracing()
    {
        var services = new ServiceCollection();
        services.AddEfCoreObservability(BuildConfiguration());

        var provider = services.BuildServiceProvider();
        var tracing = provider.GetRequiredService<IDatabaseTracing>();

        Assert.NotNull(tracing);
    }

    [Fact]
    public void AddEfCoreObservability_RegistersIDatabaseTelemetryLogger()
    {
        var services = new ServiceCollection();
        services.AddEfCoreObservability(BuildConfiguration());

        var provider = services.BuildServiceProvider();
        var logger = provider.GetRequiredService<IDatabaseTelemetryLogger>();

        Assert.NotNull(logger);
    }

    [Fact]
    public void AddEfCoreObservability_IDbErrorClassifier_IsSingleton()
    {
        var services = new ServiceCollection();
        services.AddEfCoreObservability(BuildConfiguration());

        var provider = services.BuildServiceProvider();
        var a = provider.GetRequiredService<IDbErrorClassifier>();
        var b = provider.GetRequiredService<IDbErrorClassifier>();

        Assert.Same(a, b);
    }

    [Fact]
    public void AddEfCoreObservability_IDatabaseMetrics_IsSingleton()
    {
        var services = new ServiceCollection();
        services.AddEfCoreObservability(BuildConfiguration());

        var provider = services.BuildServiceProvider();
        var a = provider.GetRequiredService<IDatabaseMetrics>();
        var b = provider.GetRequiredService<IDatabaseMetrics>();

        Assert.Same(a, b);
    }

    [Fact]
    public void AddEfCoreObservability_NullServices_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => ((IServiceCollection)null!).AddEfCoreObservability(BuildConfiguration()));
    }

    [Fact]
    public void AddEfCoreObservability_NullConfiguration_ThrowsArgumentNullException()
    {
        var services = new ServiceCollection();
        Assert.Throws<ArgumentNullException>(
            () => services.AddEfCoreObservability(null!));
    }

    [Fact]
    public void AddEfCoreObservability_OptionValuesBindFromConfiguration()
    {
        var config = BuildConfiguration(new Dictionary<string, string?>
        {
            ["EfCoreObservability:Enabled"] = "false",
            ["EfCoreObservability:SlowQueryThresholdMs"] = "2000",
            ["EfCoreObservability:CriticalQueryThresholdMs"] = "8000",
            ["EfCoreObservability:EnableTracing"] = "false"
        });

        var services = new ServiceCollection();
        services.AddEfCoreObservability(config);

        var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<EfCoreObservabilityOptions>>().Value;

        Assert.False(options.Enabled);
        Assert.Equal(2000, options.SlowQueryThresholdMs);
        Assert.Equal(8000, options.CriticalQueryThresholdMs);
        Assert.False(options.EnableTracing);
    }

    [Fact]
    public void AddEfCoreObservability_CalledTwice_DoesNotDuplicateSingletons()
    {
        var services = new ServiceCollection();
        services.AddEfCoreObservability(BuildConfiguration());
        services.AddEfCoreObservability(BuildConfiguration()); // second call uses TryAddSingleton

        var provider = services.BuildServiceProvider();

        // TryAddSingleton means only one registration for the null implementations
        var metrics = provider.GetServices<IDatabaseMetrics>();
        Assert.Single(metrics);
    }
}
