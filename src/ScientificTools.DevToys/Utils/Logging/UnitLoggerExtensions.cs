using Microsoft.Extensions.Logging;
using ScientificTools.Models.Units;

namespace ScientificTools.Utils.Logging;

/// <summary>
/// Strongly typed wrappers around <see cref="ILogger"/>.
/// <para>
/// As recommended by DevToys, the messages never contain what the user typed (it may be personal data):
/// only the kind of event and technical details (category, unit identifiers) are logged.
/// </para>
/// </summary>
internal static class UnitLoggerExtensions
{
    private static readonly Action<ILogger, Exception?> InvalidInput =
        LoggerMessage.Define(
            LogLevel.Information,
            new EventId(11, nameof(LogInvalidInput)),
            "The input could not be parsed as a number.");

    private static readonly Action<ILogger, Exception?> UnknownUnit =
        LoggerMessage.Define(
            LogLevel.Information,
            new EventId(12, nameof(LogUnknownUnit)),
            "The input refers to an unknown or ambiguous unit.");

    private static readonly Action<ILogger, UnitCategory, string, Exception?> CategoryConverted =
        LoggerMessage.Define<UnitCategory, string>(
            LogLevel.Debug,
            new EventId(13, nameof(LogConversion)),
            "Conversion in category {Category} from unit {UnitId}.");

    /// <summary>Logs that the user input is not a valid number.</summary>
    /// <param name="logger">Target logger.</param>
    public static void LogInvalidInput(this ILogger logger)
        => InvalidInput(logger, null);

    /// <summary>Logs that the user input refers to a unit that cannot be resolved.</summary>
    /// <param name="logger">Target logger.</param>
    public static void LogUnknownUnit(this ILogger logger)
        => UnknownUnit(logger, null);

    /// <summary>Logs (debug level) that a conversion was computed.</summary>
    /// <param name="logger">Target logger.</param>
    /// <param name="category">Category of the conversion.</param>
    /// <param name="unitId">Identifier of the source unit (never the value).</param>
    public static void LogConversion(this ILogger logger, UnitCategory category, string unitId)
        => CategoryConverted(logger, category, unitId, null);
}
