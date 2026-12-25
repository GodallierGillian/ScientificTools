using ScientificTools.Core.Evaluation;

namespace ScientificTools.Tests.Core.Evaluation;

public class NumberFormatterTests
{
    [Theory]
    [InlineData(0.0, "0")]
    [InlineData(1.5, "1.5")]
    [InlineData(1.5e20, "1.5e+20")]
    [InlineData(1e-7, "1e-7")]
    [InlineData(double.NaN, "NaN")]
    [InlineData(double.PositiveInfinity, "∞")]
    [InlineData(double.NegativeInfinity, "-∞")]
    public void Format_ReturnsInvariantText(double value, string expected)
        => Assert.Equal(expected, NumberFormatter.Format(value));

    [Fact]
    public void Format_NegativeZero_HidesSign()
        => Assert.Equal("0", NumberFormatter.Format(-0.0));

    [Fact]
    public void Format_RoundsFloatingPointNoise()
        => Assert.Equal("0.3", NumberFormatter.Format(0.1 + 0.2));

    [Fact]
    public void BaseConversions_FormatIntegers()
    {
        Assert.Equal("0xFF", NumberFormatter.ToHexadecimal(255));
        Assert.Equal("0b0001_0000", NumberFormatter.ToBinary(16));
        Assert.Equal("0o17", NumberFormatter.ToOctal(15));
    }
}
