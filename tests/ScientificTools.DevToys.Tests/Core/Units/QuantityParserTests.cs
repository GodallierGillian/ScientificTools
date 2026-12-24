using ScientificTools.Core.Units;
using ScientificTools.Models.Units;

namespace ScientificTools.Tests.Core.Units;

/// <summary>Tests of the number parser (notations, separators, scientific notation, hexadecimal…).</summary>
public sealed class QuantityParserTests
{
    /// <summary>Every supported notation is parsed to the expected exact value.</summary>
    /// <param name="text">Text typed by the user.</param>
    /// <param name="expected">Expected value, in invariant notation.</param>
    [Theory]
    [InlineData("42", "42")]
    [InlineData("1.5", "1.5")]
    [InlineData("1,5", "1.5")]
    [InlineData(".5", "0.5")]
    [InlineData(",5", "0.5")]
    [InlineData("1.5e6", "1500000")]
    [InlineData("1,5E6", "1500000")]
    [InlineData("2e-3", "0.002")]
    [InlineData("1 048 576", "1048576")]
    [InlineData("1\u202F048\u202F576", "1048576")]
    [InlineData("1_048_576", "1048576")]
    [InlineData("1'048'576", "1048576")]
    [InlineData("1,048,576", "1048576")]
    [InlineData("1.048.576", "1048576")]
    [InlineData("1,048,576.25", "1048576.25")]
    [InlineData("1.048.576,25", "1048576.25")]
    [InlineData("-40", "-40")]
    [InlineData("+3", "3")]
    [InlineData("\u221240", "-40")]
    [InlineData("0x400", "1024")]
    [InlineData("0X1_0000", "65536")]
    [InlineData("0b1010", "10")]
    [InlineData("-0x10", "-16")]
    [InlineData("  7  ", "7")]
    public void TryParseNumber_ValidNotations_ReturnsExactValue(string text, string expected)
    {
        bool ok = QuantityParser.TryParseNumber(text, out NumericValue value);

        Assert.True(ok);
        Assert.True(value.IsExact);
        Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), value.Decimal);
    }

    /// <summary>Texts that are not numbers are rejected.</summary>
    /// <param name="text">Invalid text.</param>
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("1.2.3,4,5")]
    [InlineData("1e")]
    [InlineData("0x")]
    [InlineData("0xZZ")]
    [InlineData("0b102")]
    [InlineData("--1")]
    [InlineData("1-")]
    public void TryParseNumber_InvalidText_ReturnsFalse(string text)
    {
        Assert.False(QuantityParser.TryParseNumber(text, out _));
    }

    /// <summary>A number beyond the decimal range is kept as an approximate double.</summary>
    [Fact]
    public void TryParseNumber_HugeNumber_FallsBackToDouble()
    {
        bool ok = QuantityParser.TryParseNumber("1e30", out NumericValue value);

        Assert.True(ok);
        Assert.False(value.IsExact);
        Assert.Equal(1e30, value.Double);
    }

    /// <summary>A tiny non-zero number is not silently rounded to zero.</summary>
    [Fact]
    public void TryParseNumber_TinyNumber_IsNotRoundedToZero()
    {
        bool ok = QuantityParser.TryParseNumber("1e-30", out NumericValue value);

        Assert.True(ok);
        Assert.False(value.IsZero);
        Assert.Equal(1e-30, value.Double);
    }

    /// <summary>A quantity is split into its number and unit parts, with or without a space.</summary>
    /// <param name="text">Quantity typed by the user.</param>
    /// <param name="number">Expected number part.</param>
    /// <param name="unit">Expected unit part.</param>
    [Theory]
    [InlineData("1.5 GiB", "1.5", "GiB")]
    [InlineData("1.5GiB", "1.5", "GiB")]
    [InlineData("100 km/h", "100", "km/h")]
    [InlineData("1 048 576 B", "1 048 576", "B")]
    [InlineData("-40 °F", "-40", "°F")]
    [InlineData("1.5e6 b", "1.5e6", "b")]
    [InlineData("0x400 B", "0x400", "B")]
    [InlineData("0B", "0", "B")]
    [InlineData("3 fl oz", "3", "fl oz")]
    [InlineData("42", "42", "")]
    public void TrySplit_Quantity_SplitsNumberAndUnit(string text, string number, string unit)
    {
        bool ok = QuantityParser.TrySplit(text, out string numberText, out string unitText);

        Assert.True(ok);
        Assert.Equal(number, numberText);
        Assert.Equal(unit, unitText);
    }

    /// <summary>A text that does not start with a number cannot be split.</summary>
    [Fact]
    public void TrySplit_NoLeadingNumber_ReturnsFalse()
    {
        Assert.False(QuantityParser.TrySplit("GiB 1.5", out _, out _));
    }
}
