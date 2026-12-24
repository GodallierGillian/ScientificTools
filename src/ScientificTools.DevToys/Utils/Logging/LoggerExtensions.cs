using Microsoft.Extensions.Logging;

namespace ScientificTools.Utils.Logging;

/// <summary>
/// High-performance, strongly typed logging helpers around <see cref="ILogger"/>.
/// </summary>
internal static partial class LoggerExtensions
{
    /// <summary>
    /// Logs an expression that could not be evaluated.
    /// </summary>
    [LoggerMessage(EventId = 1, Level = LogLevel.Debug, Message = "Expression evaluation failed: {Reason}")]
    public static partial void LogEvaluationFailed(this ILogger logger, string reason);

    /// <summary>
    /// Logs a graph export that succeeded.
    /// </summary>
    [LoggerMessage(EventId = 2, Level = LogLevel.Information, Message = "Graph exported as {Format} ({ByteCount} bytes)")]
    public static partial void LogGraphExported(this ILogger logger, string format, long byteCount);

    /// <summary>
    /// Logs a graph export that failed.
    /// </summary>
    [LoggerMessage(EventId = 3, Level = LogLevel.Error, Message = "Graph export as {Format} failed")]
    public static partial void LogGraphExportFailed(this ILogger logger, Exception exception, string format);

    /// <summary>
    /// Logs an unexpected error.
    /// </summary>
    [LoggerMessage(EventId = 4, Level = LogLevel.Error, Message = "Unexpected error in {Operation}")]
    public static partial void LogUnexpectedError(this ILogger logger, Exception exception, string operation);

    /// <summary>
    /// Logs the duration of a costly operation.
    /// </summary>
    [LoggerMessage(EventId = 5, Level = LogLevel.Debug, Message = "{Operation} took {ElapsedMilliseconds} ms")]
    public static partial void LogDuration(this ILogger logger, string operation, long elapsedMilliseconds);
}
