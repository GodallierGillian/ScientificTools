using System.Globalization;

namespace ScientificTools.Core.Evaluation;

/// <summary>
/// Formats numbers for display. Output always uses the invariant culture ('.' as decimal separator)
/// so that a copied result can be typed back into an expression.
/// </summary>
internal static class NumberFormatter
{
    /// <summary>
    /// Formats a result with up to 15 significant digits (hides floating point noise: 0.1 + 0.2 gives 0.3).
    /// </summary>
    /// <param name="value">The value to format.</param>
    public static string Format(double value) => Format(value, 15);

    /// <summary>
    /// Formats a value with the given number of significant digits.
    /// Very large or very small magnitudes use the scientific notation, e.g. <c>1.5e+20</c>.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <param name="significantDigits">The maximum number of significant digits (1 to 17).</param>
    public static string Format(double value, int significantDigits)
    {
        if (double.IsNaN(value))
        {
            return "NaN";
        }

        if (double.IsPositiveInfinity(value))
        {
            return "∞";
        }

        if (double.IsNegativeInfinity(value))
        {
            return "-∞";
        }

        if (value == 0)
        {
            return "0"; // Also hides "-0".
        }

        string text = value.ToString("G" + Math.Clamp(significantDigits, 1, 17), CultureInfo.InvariantCulture);
        int exponentIndex = text.IndexOf('E', StringComparison.Ordinal);
        if (exponentIndex < 0)
        {
            return text;
        }

        // "1.5E+20" -> "1.5e+20", "1E-07" -> "1e-7".
        string mantissa = text[..exponentIndex];
        int exponent = int.Parse(text[(exponentIndex + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        return string.Create(CultureInfo.InvariantCulture, $"{mantissa}e{(exponent >= 0 ? "+" : "-")}{Math.Abs(exponent)}");
    }

    /// <summary>
    /// Gets whether a value is an integer that fits a signed 64-bit integer, so it can be shown in other bases.
    /// </summary>
    /// <param name="value">The value to test.</param>
    public static bool IsDisplayableInteger(double value)
        => double.IsFinite(value) && value == Math.Floor(value) && Math.Abs(value) < 9.2233720368547758E18;

    /// <summary>
    /// Formats an integer as hexadecimal (two's complement for negative numbers), e.g. <c>0xFF</c>.
    /// </summary>
    /// <param name="value">An integer value (see <see cref="IsDisplayableInteger"/>).</param>
    public static string ToHexadecimal(double value)
        => "0x" + ((long)value).ToString("X", CultureInfo.InvariantCulture);

    /// <summary>
    /// Formats an integer as binary (two's complement for negative numbers), grouped by 4 bits, e.g. <c>0b1010_0101</c>.
    /// </summary>
    /// <param name="value">An integer value (see <see cref="IsDisplayableInteger"/>).</param>
    public static string ToBinary(double value)
    {
        string bits = Convert.ToString((long)value, 2);
        int padding = (4 - (bits.Length % 4)) % 4;
        bits = new string('0', padding) + bits;

        var groups = Enumerable.Range(0, bits.Length / 4).Select(i => bits.Substring(i * 4, 4));
        return "0b" + string.Join('_', groups);
    }

    /// <summary>
    /// Formats an integer as octal (two's complement for negative numbers), e.g. <c>0o17</c>.
    /// </summary>
    /// <param name="value">An integer value (see <see cref="IsDisplayableInteger"/>).</param>
    public static string ToOctal(double value) => "0o" + Convert.ToString((long)value, 8);
}
