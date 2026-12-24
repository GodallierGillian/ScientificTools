using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;
using ScientificTools.Models.Units;
using ScientificTools.Utils.Constants;

namespace ScientificTools.Core.Units;

/// <summary>
/// Parses the numbers typed by the user. Pure logic, without any DevToys dependency.
/// <para>Accepted notations:</para>
/// <list type="bullet">
///   <item>integers and decimals with a dot or a comma: <c>1.5</c>, <c>1,5</c>;</item>
///   <item>scientific notation: <c>1.5e6</c>, <c>2E-3</c>;</item>
///   <item>digit grouping with spaces, underscores, apostrophes or repeated separators:
///         <c>1 048 576</c>, <c>1_048_576</c>, <c>1'048'576</c>, <c>1,048,576.5</c>, <c>1.048.576,5</c>;</item>
///   <item>hexadecimal and binary integers: <c>0x400</c>, <c>0b1010</c>;</item>
///   <item>a sign: <c>-40</c>, <c>+3</c>, <c>−40</c> (Unicode minus).</item>
/// </list>
/// </summary>
public static partial class QuantityParser
{
    /// <summary>Characters ignored inside a number because they are used to group digits.</summary>
    private static readonly char[] GroupingCharacters = [' ', '_', '\'', '\u00A0', '\u202F', '\u2009'];

    /// <summary>
    /// Splits a quantity into its number (group "num") and its unit (group "unit", possibly empty).
    /// The hexadecimal and binary forms must be written without spaces.
    /// </summary>
    [GeneratedRegex(
        @"^\s*(?<num>[+\-\u2212]?(?:0[xX][0-9a-fA-F_]+|0[bB][01_]+|(?:\d[\d\s_',.\u00A0\u202F\u2009]*|[.,]\d[\d\s_'\u00A0\u202F\u2009]*)(?:[eE][+\-\u2212]?\d+)?))(?<unit>.*?)\s*$",
        RegexOptions.CultureInvariant | RegexOptions.Singleline)]
    private static partial Regex QuantityRegex();

    /// <summary>Canonical form of a decimal number once separators have been normalized.</summary>
    [GeneratedRegex(@"^[+\-]?(?:\d+\.?\d*|\.\d+)(?:[eE][+\-]?\d+)?$", RegexOptions.CultureInvariant)]
    private static partial Regex CanonicalNumberRegex();

    /// <summary>
    /// Splits a text such as "1.5 GiB" into its number part ("1.5") and its unit part ("GiB").
    /// </summary>
    /// <param name="text">Text typed by the user.</param>
    /// <param name="numberText">The number part, trimmed.</param>
    /// <param name="unitText">The unit part, trimmed (empty when the text is a bare number).</param>
    /// <returns>True when the text starts with something that looks like a number.</returns>
    public static bool TrySplit(string? text, out string numberText, out string unitText)
    {
        numberText = string.Empty;
        unitText = string.Empty;

        if (string.IsNullOrWhiteSpace(text) || text.Length > UnitConstants.Limits.MaxInputLength)
            return false;

        Match match = QuantityRegex().Match(text);
        if (!match.Success)
            return false;

        numberText = match.Groups["num"].Value.Trim();
        unitText = match.Groups["unit"].Value.Trim();
        return true;
    }

    /// <summary>
    /// Parses a number written in any of the notations described in <see cref="QuantityParser"/>.
    /// </summary>
    /// <param name="text">Number to parse (without unit).</param>
    /// <param name="value">The parsed value: exact (decimal) when possible, approximate (double) otherwise.</param>
    /// <returns>True if the text is a valid number.</returns>
    public static bool TryParseNumber(string? text, out NumericValue value)
    {
        value = default;
        if (string.IsNullOrWhiteSpace(text) || text.Length > UnitConstants.Limits.MaxInputLength)
            return false;

        string compact = RemoveGrouping(text.Trim()).Replace('\u2212', '-');
        if (compact.Length == 0)
            return false;

        bool negative = compact[0] == '-';
        string unsigned = compact[0] is '-' or '+' ? compact[1..] : compact;

        if (unsigned.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            return TryParseInteger(unsigned[2..], fromBase: 16, negative, out value);

        if (unsigned.StartsWith("0b", StringComparison.OrdinalIgnoreCase))
            return TryParseInteger(unsigned[2..], fromBase: 2, negative, out value);

        string? canonical = NormalizeSeparators(compact);
        if (canonical is null || !CanonicalNumberRegex().IsMatch(canonical))
            return false;

        return TryParseCanonical(canonical, out value);
    }

    /// <summary>Removes every digit grouping character (spaces, underscores, apostrophes…).</summary>
    /// <param name="text">Text to clean.</param>
    /// <returns>The text without grouping characters.</returns>
    private static string RemoveGrouping(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (char ch in text)
        {
            if (Array.IndexOf(GroupingCharacters, ch) < 0)
                sb.Append(ch);
        }

        return sb.ToString();
    }

    /// <summary>
    /// Converts the dot / comma separators of the mantissa to the invariant form (a single dot as decimal separator).
    /// <list type="bullet">
    ///   <item>both "." and "," present: the last one is the decimal separator, the other one groups digits;</item>
    ///   <item>a single kind repeated ("1,000,000", "1.000.000"): it groups digits;</item>
    ///   <item>a single occurrence ("1,5" or "1.5"): it is the decimal separator.</item>
    /// </list>
    /// </summary>
    /// <param name="text">Number without grouping characters.</param>
    /// <returns>The normalized number, or null if the separators are inconsistent.</returns>
    private static string? NormalizeSeparators(string text)
    {
        int exponentIndex = text.IndexOfAny(['e', 'E']);
        string mantissa = exponentIndex >= 0 ? text[..exponentIndex] : text;
        string exponent = exponentIndex >= 0 ? text[exponentIndex..] : string.Empty;

        int dots = mantissa.Count(ch => ch == '.');
        int commas = mantissa.Count(ch => ch == ',');

        char? decimalSeparator;
        if (dots > 0 && commas > 0)
        {
            decimalSeparator = mantissa.LastIndexOf('.') > mantissa.LastIndexOf(',') ? '.' : ',';
            int decimalCount = decimalSeparator == '.' ? dots : commas;
            if (decimalCount > 1)
                return null; // e.g. "1.000,000.5": no consistent interpretation.
        }
        else if (dots + commas == 1)
        {
            decimalSeparator = dots == 1 ? '.' : ',';
        }
        else
        {
            decimalSeparator = null; // No separator, or a repeated grouping separator.
        }

        var sb = new StringBuilder(mantissa.Length);
        foreach (char ch in mantissa)
        {
            if (ch is '.' or ',')
            {
                if (ch == decimalSeparator)
                    sb.Append('.');

                // Any other separator only groups digits: dropped.
            }
            else
            {
                sb.Append(ch);
            }
        }

        return sb.Append(exponent.Replace('\u2212', '-')).ToString();
    }

    /// <summary>Parses an invariant decimal number, exactly when it fits in a <see cref="decimal"/>.</summary>
    /// <param name="canonical">Number in invariant notation, e.g. "-1.5e6".</param>
    /// <param name="value">The parsed value.</param>
    /// <returns>True if the number could be parsed.</returns>
    private static bool TryParseCanonical(string canonical, out NumericValue value)
    {
        value = default;
        bool parsedAsDouble = double.TryParse(canonical, NumberStyles.Float, CultureInfo.InvariantCulture, out double asDouble)
                              && double.IsFinite(asDouble);

        if (decimal.TryParse(canonical, NumberStyles.Float, CultureInfo.InvariantCulture, out decimal asDecimal))
        {
            // A tiny non-zero number (e.g. 1e-30) silently becomes 0 as a decimal: keep it as a double instead.
            bool underflow = asDecimal == 0m && parsedAsDouble && asDouble != 0d;
            if (!underflow)
            {
                value = NumericValue.FromDecimal(asDecimal == 0m ? 0m : asDecimal);
                return true;
            }
        }

        if (!parsedAsDouble)
            return false;

        value = NumericValue.FromDouble(asDouble);
        return true;
    }

    /// <summary>Parses a hexadecimal or binary integer (digits only, without the 0x / 0b prefix).</summary>
    /// <param name="digits">Digits to parse.</param>
    /// <param name="fromBase">16 or 2.</param>
    /// <param name="negative">True if the number was preceded by a minus sign.</param>
    /// <param name="value">The parsed value.</param>
    /// <returns>True if every digit is valid for the base.</returns>
    private static bool TryParseInteger(string digits, int fromBase, bool negative, out NumericValue value)
    {
        value = default;
        if (digits.Length == 0)
            return false;

        BigInteger result = BigInteger.Zero;
        foreach (char ch in digits)
        {
            int digit = HexDigitValue(ch);
            if (digit < 0 || digit >= fromBase)
                return false;

            result = (result * fromBase) + digit;
        }

        if (negative)
            result = -result;

        if (BigInteger.Abs(result) <= new BigInteger(decimal.MaxValue))
        {
            value = NumericValue.FromDecimal((decimal)result);
            return true;
        }

        double asDouble = (double)result;
        if (!double.IsFinite(asDouble))
            return false;

        value = NumericValue.FromDouble(asDouble);
        return true;
    }

    /// <summary>Returns the value of a hexadecimal digit, or -1 if the character is not one.</summary>
    /// <param name="ch">Character to evaluate.</param>
    /// <returns>0 to 15, or -1.</returns>
    private static int HexDigitValue(char ch) => ch switch
    {
        >= '0' and <= '9' => ch - '0',
        >= 'a' and <= 'f' => ch - 'a' + 10,
        >= 'A' and <= 'F' => ch - 'A' + 10,
        _ => -1,
    };
}
