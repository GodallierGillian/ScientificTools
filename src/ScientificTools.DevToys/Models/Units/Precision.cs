namespace ScientificTools.Models.Units;

/// <summary>
/// Number of decimal places used to display a converted value, or "exact" (not rounded).
/// </summary>
/// <param name="Decimals">Number of decimal places, or null for an exact (not rounded) display.</param>
public readonly record struct Precision(int? Decimals)
{
    /// <summary>Integer code used to persist the "exact" choice in the settings.</summary>
    public const int ExactCode = -1;

    /// <summary>Exact display: every significant digit is shown.</summary>
    public static Precision Exact => new(null);

    /// <summary>True when the value is displayed without rounding.</summary>
    public bool IsExact => Decimals is null;

    /// <summary>The integer code persisted in the settings: the number of decimals, or <see cref="ExactCode"/>.</summary>
    public int Code => Decimals ?? ExactCode;

    /// <summary>Creates a precision rounding to a number of decimal places.</summary>
    /// <param name="decimals">Number of decimal places (0 or more).</param>
    /// <returns>The precision.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="decimals"/> is negative.</exception>
    public static Precision Of(int decimals)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(decimals);
        return new Precision(decimals);
    }

    /// <summary>Converts a persisted code back to a precision (any negative code means "exact").</summary>
    /// <param name="code">Number of decimals, or a negative number for "exact".</param>
    /// <returns>The precision.</returns>
    public static Precision FromCode(int code) => code < 0 ? Exact : Of(code);
}
