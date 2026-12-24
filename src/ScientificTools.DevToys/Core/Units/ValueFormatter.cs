using System.Globalization;
using ScientificTools.Models.Units;

namespace ScientificTools.Core.Units;

/// <summary>
/// Turns converted values into text, for the screen (localized, digits grouped) or for the clipboard
/// (invariant, no grouping: ready to be pasted into code).
/// <para>Rules:</para>
/// <list type="bullet">
///   <item>trailing zeros are never displayed: 1 MiB = <c>1.048576</c> MB, 1 KiB = <c>1024</c> B;</item>
///   <item>with a fixed precision, a non-zero value that would be rounded to 0 is shown in scientific notation
///         (<c>1E-12</c>) instead of a misleading <c>0</c>;</item>
///   <item>values outside the decimal range are shown in scientific notation.</item>
/// </list>
/// </summary>
public static class ValueFormatter
{
    /// <summary>Highest number of decimal places a <see cref="decimal"/> can hold.</summary>
    private const int MaxDecimalScale = 28;

    /// <summary>Largest magnitude of an approximate value still displayed in positional notation.</summary>
    private const double MaxPositionalMagnitude = 1e21;

    /// <summary>Smallest magnitude of an approximate value still displayed in positional notation.</summary>
    private const double MinPositionalMagnitude = 1e-6;

    /// <summary>Formats a value for display, with the digit grouping of <paramref name="culture"/>.</summary>
    /// <param name="value">Value to format.</param>
    /// <param name="precision">Number of decimal places, or exact.</param>
    /// <param name="culture">Culture providing the decimal and group separators.</param>
    /// <returns>E.g. "1,073,741,824" (en) or "1 073 741 824" (fr).</returns>
    public static string FormatForDisplay(NumericValue value, Precision precision, CultureInfo culture)
        => Format(value, precision, culture, grouping: true);

    /// <summary>
    /// Formats a value for the clipboard: invariant culture (dot as decimal separator) and no digit grouping.
    /// </summary>
    /// <param name="value">Value to format.</param>
    /// <param name="precision">Number of decimal places, or exact.</param>
    /// <returns>E.g. "1073741824" or "1.048576".</returns>
    public static string FormatForCopy(NumericValue value, Precision precision)
        => Format(value, precision, CultureInfo.InvariantCulture, grouping: false);

    /// <summary>Formats a value for the clipboard, followed by a unit symbol (e.g. "1 MiB").</summary>
    /// <param name="value">Value to format.</param>
    /// <param name="precision">Number of decimal places, or exact.</param>
    /// <param name="symbol">Unit symbol to append.</param>
    /// <returns>The value, a space and the symbol.</returns>
    public static string FormatForCopy(NumericValue value, Precision precision, string symbol)
        => FormatForCopy(value, precision) + " " + symbol;

    /// <summary>Formats a value with the given culture and grouping option.</summary>
    /// <param name="value">Value to format.</param>
    /// <param name="precision">Number of decimal places, or exact.</param>
    /// <param name="culture">Culture providing the separators.</param>
    /// <param name="grouping">True to group the digits of the integer part.</param>
    /// <returns>The formatted value.</returns>
    private static string Format(NumericValue value, Precision precision, CultureInfo culture, bool grouping)
    {
        if (value.IsExact)
            return FormatDecimal(value.Decimal, precision, culture, grouping);

        double approx = value.Double;
        double magnitude = Math.Abs(approx);
        if (magnitude < MaxPositionalMagnitude && magnitude >= MinPositionalMagnitude)
            return FormatDecimal((decimal)approx, precision, culture, grouping);

        return FormatScientific(approx, precision, culture);
    }

    /// <summary>Formats a decimal in positional notation (scientific only when rounding would hide it).</summary>
    /// <param name="value">Value to format.</param>
    /// <param name="precision">Number of decimal places, or exact.</param>
    /// <param name="culture">Culture providing the separators.</param>
    /// <param name="grouping">True to group the digits of the integer part.</param>
    /// <returns>The formatted value.</returns>
    private static string FormatDecimal(decimal value, Precision precision, CultureInfo culture, bool grouping)
    {
        int decimals = Math.Min(precision.Decimals ?? MaxDecimalScale, MaxDecimalScale);
        decimal rounded = Math.Round(value, decimals, MidpointRounding.AwayFromZero);

        if (rounded == 0m)
        {
            if (value != 0m)
                return FormatScientific((double)value, precision, culture);

            rounded = 0m; // Drops the sign of a negative zero.
        }

        string integerPart = grouping ? "#,0" : "0";
        string pattern = decimals > 0 ? integerPart + "." + new string('#', decimals) : integerPart;
        return rounded.ToString(pattern, culture);
    }

    /// <summary>Formats a value in scientific notation, e.g. "1.25E-16" or "8E+35".</summary>
    /// <param name="value">Value to format.</param>
    /// <param name="precision">Number of decimal places of the mantissa (at most 15), or exact.</param>
    /// <param name="culture">Culture providing the decimal separator.</param>
    /// <returns>The formatted value.</returns>
    private static string FormatScientific(double value, Precision precision, CultureInfo culture)
    {
        int mantissaDecimals = Math.Clamp(precision.Decimals ?? 15, 1, 15);
        return value.ToString("0." + new string('#', mantissaDecimals) + "E+0", culture);
    }
}
