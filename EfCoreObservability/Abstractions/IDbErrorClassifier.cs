namespace EfCore.Observability.Abstractions;

/// <summary>
/// Classifies a provider-specific database exception into a bounded
/// <see cref="DatabaseErrorType"/> value suitable for use as a metric tag.
/// </summary>
/// <remarks>
/// Implementations must be thread-safe and must not throw exceptions.
/// When classification is uncertain, return <see cref="DatabaseErrorType.Other"/>.
/// </remarks>
public interface IDbErrorClassifier
{
    /// <summary>
    /// Classifies the given exception into a <see cref="DatabaseErrorType"/>.
    /// </summary>
    /// <param name="exception">The exception thrown by the database provider. Must not be null.</param>
    /// <returns>A bounded error category for the exception.</returns>
    DatabaseErrorType Classify(Exception exception);
}
