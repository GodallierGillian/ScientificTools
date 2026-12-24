namespace ScientificTools.Models.Units;

/// <summary>
/// A number that is held exactly as a <see cref="decimal"/> (28-29 significant digits) whenever possible,
/// and falls back to a <see cref="double"/> when it is out of the decimal range (about ±7.9 × 10²⁸,
/// or a non-zero magnitude below 10⁻²⁸).
/// <para>
/// The decimal representation keeps data storage conversions exact (1 GiB = 1 073 741 824 B,
/// 1 MiB = 1.048576 MB) where a double would introduce binary rounding noise.
/// </para>
/// </summary>
public readonly record struct NumericValue
{
    private readonly decimal _decimal;
    private readonly double _double;

    private NumericValue(decimal decimalValue, double doubleValue, bool isExact)
    {
        _decimal = decimalValue;
        _double = doubleValue;
        IsExact = isExact;
    }

    /// <summary>True when the value is held as an exact <see cref="decimal"/>.</summary>
    public bool IsExact { get; }

    /// <summary>The exact value. Only valid when <see cref="IsExact"/> is true.</summary>
    /// <exception cref="InvalidOperationException">The value is only available as a double.</exception>
    public decimal Decimal => IsExact
        ? _decimal
        : throw new InvalidOperationException("The value is out of the decimal range.");

    /// <summary>The value as a double (approximate when the value is exact).</summary>
    public double Double => IsExact ? (double)_decimal : _double;

    /// <summary>True when the value is zero.</summary>
    public bool IsZero => IsExact ? _decimal == 0m : _double == 0d;

    /// <summary>Creates an exact value.</summary>
    /// <param name="value">The decimal value.</param>
    /// <returns>The numeric value.</returns>
    public static NumericValue FromDecimal(decimal value) => new(value, 0d, isExact: true);

    /// <summary>Creates an approximate value.</summary>
    /// <param name="value">A finite double.</param>
    /// <returns>The numeric value.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The value is NaN or infinite.</exception>
    public static NumericValue FromDouble(double value)
    {
        if (!double.IsFinite(value))
            throw new ArgumentOutOfRangeException(nameof(value), value, "The value must be finite.");

        return new NumericValue(0m, value, isExact: false);
    }

    /// <summary>Returns a readable representation, for debugging purposes.</summary>
    /// <returns>The value, followed by "(approx.)" when it is not exact.</returns>
    public override string ToString()
        => IsExact
            ? _decimal.ToString(System.Globalization.CultureInfo.InvariantCulture)
            : _double.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + " (approx.)";
}
