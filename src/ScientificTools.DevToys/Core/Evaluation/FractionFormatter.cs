using System.Globalization;

namespace ScientificTools.Core.Evaluation;

/// <summary>
/// Writes a decimal result as a fraction, like the F↔D key of Casio calculators and the ►Frac command of Texas Instruments.
/// </summary>
internal static class FractionFormatter
{
    private const long MaxDenominator = 10_000;
    private const double MaxValue = 1e9;
    private const double RelativeTolerance = 1e-13;

    /// <summary>
    /// Finds the fraction equal to a value, up to the floating point noise.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>For instance <c>-3/4</c>, or <see langword="null"/> for an integer or when no simple fraction matches (e.g. π).</returns>
    public static string? TryFormat(double value)
    {
        double target = Math.Abs(value);
        if (!double.IsFinite(value) || target > MaxValue || target == Math.Floor(target))
        {
            return null;
        }

        // Convergents of the continued fraction: the best approximations with a growing denominator.
        (long previousNumerator, long numerator) = (0, 1);
        (long previousDenominator, long denominator) = (1, 0);
        double rest = target;
        while (true)
        {
            double integerPart = Math.Floor(rest);
            if (integerPart > MaxValue)
            {
                return null;
            }

            (previousNumerator, numerator) = (numerator, ((long)integerPart * numerator) + previousNumerator);
            (previousDenominator, denominator) = (denominator, ((long)integerPart * denominator) + previousDenominator);
            if (denominator > MaxDenominator)
            {
                return null;
            }

            if (Math.Abs(((double)numerator / denominator) - target) <= target * RelativeTolerance)
            {
                return numerator == 0
                    ? null
                    : string.Create(CultureInfo.InvariantCulture, $"{(value < 0 ? "-" : string.Empty)}{numerator}/{denominator}");
            }

            rest = 1 / (rest - integerPart);
        }
    }
}
