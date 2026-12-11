using System.ComponentModel.DataAnnotations;

namespace EfCore.Observability.Configuration;

/// <summary>
/// Configuration options for the EF Core Observability framework.
/// Bind from appsettings.json under the section "EfCoreObservability".
/// </summary>
public sealed class EfCoreObservabilityOptions
{
    /// <summary>Section name used in appsettings.json.</summary>
    public const string SectionName = "EfCoreObservability";

    // -------------------------------------------------------------------------
    // Master switch
    // -------------------------------------------------------------------------

    /// <summary>
    /// When false, all interceptors are registered but immediately return
    /// without recording any telemetry. Default: true.
    /// </summary>
    public bool Enabled { get; set; } = true;

    // -------------------------------------------------------------------------
    // Per-interceptor switches
    // -------------------------------------------------------------------------

    /// <summary>Enable command execution metrics and slow-query detection. Default: true.</summary>
    public bool EnableCommandMetrics { get; set; } = true;

    /// <summary>Enable connection opening metrics. Default: true.</summary>
    public bool EnableConnectionMetrics { get; set; } = true;

    /// <summary>Enable transaction lifecycle metrics. Default: true.</summary>
    public bool EnableTransactionMetrics { get; set; } = true;

    /// <summary>Enable SaveChanges duration and entity state metrics. Default: true.</summary>
    public bool EnableSaveChangesMetrics { get; set; } = true;

    /// <summary>
    /// Enable entity materialization count metrics.
    /// Has overhead proportional to query result size. Default: false.
    /// </summary>
    public bool EnableMaterializationMetrics { get; set; } = false;

    /// <summary>
    /// Enable per-entity materialization duration measurement.
    /// Only applies when <see cref="EnableMaterializationMetrics"/> is also true.
    /// Has allocation overhead per materialized entity. Default: false.
    /// </summary>
    public bool EnableDetailedMaterializationTiming { get; set; } = false;

    /// <summary>
    /// Enable IQueryExpressionInterceptor diagnostics (fires on query plan cache miss).
    /// Default: false.
    /// </summary>
    public bool EnableQueryExpressionDiagnostics { get; set; } = false;

    /// <summary>Enable IIdentityResolutionInterceptor diagnostics. Default: false.</summary>
    public bool EnableIdentityResolutionDiagnostics { get; set; } = false;

    // -------------------------------------------------------------------------
    // Telemetry pipeline switches
    // -------------------------------------------------------------------------

    /// <summary>
    /// Enable distributed tracing via ActivitySource.
    /// Set to false when AddEntityFrameworkCoreInstrumentation() is also registered
    /// on the OpenTelemetry SDK to avoid duplicate spans. Default: true.
    /// </summary>
    public bool EnableTracing { get; set; } = true;

    /// <summary>Enable structured logging for notable events (slow queries, failures). Default: true.</summary>
    public bool EnableStructuredLogging { get; set; } = true;

    // -------------------------------------------------------------------------
    // Slow query thresholds
    // -------------------------------------------------------------------------

    /// <summary>
    /// Commands whose execution exceeds this duration produce a Warning log and
    /// increment the slow-command counter. Default: 1000 ms.
    /// </summary>
    [Range(1, int.MaxValue, ErrorMessage = "SlowQueryThresholdMs must be at least 1 ms.")]
    public int SlowQueryThresholdMs { get; set; } = 1000;

    /// <summary>
    /// Commands whose execution exceeds this duration produce a Critical log.
    /// Must be greater than <see cref="SlowQueryThresholdMs"/>. Default: 5000 ms.
    /// </summary>
    [Range(1, int.MaxValue, ErrorMessage = "CriticalQueryThresholdMs must be at least 1 ms.")]
    public int CriticalQueryThresholdMs { get; set; } = 5000;

    // -------------------------------------------------------------------------
    // Security
    // -------------------------------------------------------------------------

    /// <summary>
    /// When true, the normalised SQL text is captured for fingerprinting.
    /// Never captures parameter values regardless of this setting. Default: false.
    /// </summary>
    public bool CaptureSqlText { get; set; } = false;

    /// <summary>
    /// Must always be false. Parameter values must never appear in telemetry.
    /// This option exists to validate that the host has not accidentally enabled it.
    /// Default: false.
    /// </summary>
    public bool CaptureParameterValues { get; set; } = false;

    // -------------------------------------------------------------------------
    // Query fingerprinting
    // -------------------------------------------------------------------------

    /// <summary>
    /// Enable query fingerprint computation for slow-query aggregation.
    /// Only meaningful when <see cref="CaptureSqlText"/> is also true. Default: false.
    /// </summary>
    public bool EnableQueryFingerprints { get; set; } = false;

    /// <summary>
    /// Maximum length of a query fingerprint string before truncation.
    /// Prevents unbounded label length. Default: 200 characters.
    /// </summary>
    [Range(10, 2000, ErrorMessage = "MaxQueryFingerprintLengthChars must be between 10 and 2000.")]
    public int MaxQueryFingerprintLengthChars { get; set; } = 200;

    // -------------------------------------------------------------------------
    // Histogram boundaries
    // -------------------------------------------------------------------------

    /// <summary>
    /// Explicit bucket boundaries (in milliseconds) for all duration histograms.
    /// Must contain at least one value. Default matches OpenTelemetry database semantic conventions.
    /// </summary>
    public double[] HistogramBoundariesMs { get; set; } =
    [
        1, 5, 10, 25, 50, 100, 250, 500,
        1000, 2500, 5000, 10000, 30000
    ];
}
