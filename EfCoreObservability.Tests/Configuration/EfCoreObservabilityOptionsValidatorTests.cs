using EfCore.Observability.Configuration;
using Microsoft.Extensions.Options;

namespace EfCore.Observability.Tests.Configuration;

public sealed class EfCoreObservabilityOptionsValidatorTests
{
    private readonly EfCoreObservabilityOptionsValidator _validator = new();

    [Fact]
    public void Validate_DefaultOptions_ReturnsSuccess()
    {
        var options = new EfCoreObservabilityOptions();
        var result = _validator.Validate(null, options);
        Assert.True(result.Succeeded);
    }

    [Fact]
    public void Validate_CriticalThresholdLessThanSlowThreshold_ReturnsFail()
    {
        var options = new EfCoreObservabilityOptions
        {
            SlowQueryThresholdMs = 5000,
            CriticalQueryThresholdMs = 1000  // less than slow
        };

        var result = _validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures!, f => f.Contains("CriticalQueryThresholdMs"));
    }

    [Fact]
    public void Validate_CriticalThresholdEqualToSlowThreshold_ReturnsFail()
    {
        var options = new EfCoreObservabilityOptions
        {
            SlowQueryThresholdMs = 1000,
            CriticalQueryThresholdMs = 1000
        };

        var result = _validator.Validate(null, options);

        Assert.True(result.Failed);
    }

    [Fact]
    public void Validate_CaptureParameterValuesTrue_ReturnsFail()
    {
        var options = new EfCoreObservabilityOptions
        {
            CaptureParameterValues = true
        };

        var result = _validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures!, f => f.Contains("CaptureParameterValues"));
    }

    [Fact]
    public void Validate_EmptyHistogramBoundaries_ReturnsFail()
    {
        var options = new EfCoreObservabilityOptions
        {
            HistogramBoundariesMs = []
        };

        var result = _validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures!, f => f.Contains("HistogramBoundariesMs"));
    }

    [Fact]
    public void Validate_DetailedTimingWithoutMetrics_ReturnsFail()
    {
        var options = new EfCoreObservabilityOptions
        {
            EnableMaterializationMetrics = false,
            EnableDetailedMaterializationTiming = true
        };

        var result = _validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures!,
            f => f.Contains("EnableDetailedMaterializationTiming"));
    }

    [Fact]
    public void Validate_DetailedTimingWithMetricsEnabled_ReturnsSuccess()
    {
        var options = new EfCoreObservabilityOptions
        {
            EnableMaterializationMetrics = true,
            EnableDetailedMaterializationTiming = true
        };

        var result = _validator.Validate(null, options);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void Validate_SlowQueryThresholdZero_ReturnsFail()
    {
        var options = new EfCoreObservabilityOptions
        {
            SlowQueryThresholdMs = 0
        };

        var result = _validator.Validate(null, options);

        Assert.True(result.Failed);
    }

    [Fact]
    public void Validate_MaxFingerprintLength_BelowMinimum_ReturnsFail()
    {
        var options = new EfCoreObservabilityOptions
        {
            MaxQueryFingerprintLengthChars = 5 // below min of 10
        };

        var result = _validator.Validate(null, options);

        Assert.True(result.Failed);
    }

    [Fact]
    public void SectionName_IsExpectedValue()
    {
        Assert.Equal("EfCoreObservability", EfCoreObservabilityOptions.SectionName);
    }
}
