using System.Globalization;
using ScientificTools.Core.Units;
using ScientificTools.Models.Units;

namespace ScientificTools.Tests.Core.Units;

/// <summary>Tests of the display and clipboard formats.</summary>
public sealed class ValueFormatterTests
{
    private static readonly CultureInfo English = new("en-US");
    private static readonly CultureInfo French = new("fr-FR");

    /// <summary>The display groups digits and never shows trailing zeros.</summary>
    /// <param name="value">Value to format (invariant).</param>
    /// <param name="decimals">Number of decimals, -1 for exact.</param>
    /// <param name="expected">Expected text (en-US).</param>
    [Theory]
    [InlineData("1073741824", -1, "1,073,741,824")]
    [InlineData("1.048576", -1, "1.048576")]
    [InlineData("1.048576", 2, "1.05")]
    [InlineData("1.5", 6, "1.5")]
    [InlineData("1024", 6, "1,024")]
    [InlineData("2.5", 0, "3")]
    [InlineData("-40", 2, "-40")]
    [InlineData("0", 2, "0")]
    [InlineData("0.2777777777777777777777777778", 4, "0.2778")]
    [InlineData("0.2777777777777777777777777778", -1, "0.2777777777777777777777777778")]
    public void FormatForDisplay_English(string value, int decimals, string expected)
    {
        string text = ValueFormatter.FormatForDisplay(Dec(value), Precision.FromCode(decimals), English);

        Assert.Equal(expected, text);
    }

    /// <summary>The French display uses a comma and a (narrow) non-breaking space to group digits.</summary>
    [Fact]
    public void FormatForDisplay_French_UsesFrenchSeparators()
    {
        string text = ValueFormatter.FormatForDisplay(Dec("1073741824.5"), Precision.Exact, French);

        Assert.Equal("1" + French.NumberFormat.NumberGroupSeparator + "073" + French.NumberFormat.NumberGroupSeparator
            + "741" + French.NumberFormat.NumberGroupSeparator + "824,5", text);
    }

    /// <summary>A non-zero value that would be rounded to 0 is shown in scientific notation.</summary>
    [Fact]
    public void FormatForDisplay_TinyValue_UsesScientificNotation()
    {
        string text = ValueFormatter.FormatForDisplay(Dec("0.000000000001"), Precision.Of(6), English);

        Assert.Equal("1E-12", text);
    }

    /// <summary>Approximate values out of the positional range are shown in scientific notation.</summary>
    [Fact]
    public void FormatForDisplay_HugeApproximateValue_UsesScientificNotation()
    {
        string text = ValueFormatter.FormatForDisplay(NumericValue.FromDouble(8e35), Precision.Of(2), English);

        Assert.Equal("8E+35", text);
    }

    /// <summary>The copied value is invariant and not grouped, whatever the culture.</summary>
    [Fact]
    public void FormatForCopy_IsInvariantAndNotGrouped()
    {
        using var scope = new CultureScope("fr-FR");

        Assert.Equal("1048576", ValueFormatter.FormatForCopy(Dec("1048576"), Precision.Exact));
        Assert.Equal("1.5", ValueFormatter.FormatForCopy(Dec("1.5"), Precision.Of(2)));
    }

    /// <summary>The copied value can carry the unit symbol.</summary>
    [Fact]
    public void FormatForCopy_WithSymbol_AppendsSymbol()
    {
        Assert.Equal("1 MiB", ValueFormatter.FormatForCopy(Dec("1"), Precision.Exact, "MiB"));
    }

    /// <summary>Parses an invariant decimal into an exact numeric value.</summary>
    private static NumericValue Dec(string value)
        => NumericValue.FromDecimal(decimal.Parse(value, CultureInfo.InvariantCulture));
}
