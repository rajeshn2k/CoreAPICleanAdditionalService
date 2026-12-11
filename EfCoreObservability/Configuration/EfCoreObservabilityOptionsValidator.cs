using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace EfCore.Observability.Configuration;

/// <summary>
/// Validates <see cref="EfCoreObservabilityOptions"/> at application startup.
/// Registered via <c>ValidateOnStart()</c> in the DI extension.
/// </summary>
public sealed class EfCoreObservabilityOptionsValidator : IValidateOptions<EfCoreObservabilityOptions>
{
    /// <inheritdoc/>
    public ValidateOptionsResult Validate(string? name, EfCoreObservabilityOptions options)
    {
        var failures = new List<string>();

        // DataAnnotations validation
        var context = new ValidationContext(options);
        var results = new List<ValidationResult>();
        if (!Validator.TryValidateObject(options, context, results, validateAllProperties: true))
        {
            foreach (var result in results)
                failures.Add(result.ErrorMessage ?? result.ToString());
        }

        // Cross-field validation
        if (options.CriticalQueryThresholdMs <= options.SlowQueryThresholdMs)
        {
            failures.Add(
                $"CriticalQueryThresholdMs ({options.CriticalQueryThresholdMs}) must be " +
                $"greater than SlowQueryThresholdMs ({options.SlowQueryThresholdMs}).");
        }

        if (options.CaptureParameterValues)
        {
            failures.Add(
                "CaptureParameterValues must be false. " +
                "SQL parameter values must never appear in any telemetry output (NFR-004).");
        }

        if (options.HistogramBoundariesMs is null || options.HistogramBoundariesMs.Length == 0)
        {
            failures.Add("HistogramBoundariesMs must contain at least one boundary value.");
        }

        if (options.EnableDetailedMaterializationTiming && !options.EnableMaterializationMetrics)
        {
            failures.Add(
                "EnableDetailedMaterializationTiming requires EnableMaterializationMetrics to be true.");
        }

        return failures.Count > 0
            ? ValidateOptionsResult.Fail(failures)
            : ValidateOptionsResult.Success;
    }
}
