using ScientificTools.SmartDetection;

namespace ScientificTools.Tests.SmartDetection;

public class MathExpressionDetectionTests
{
    [Theory]
    [InlineData("1 + 2")]
    [InlineData("2 * sin(pi / 4)")]
    [InlineData("  sqrt(16)  ")]
    [InlineData("5!")]
    [InlineData("0xFF & 0x0F")]
    [InlineData("1 << 4")]
    [InlineData("2^10")]
    [InlineData("-3 * 4")]
    public void TryDetect_MathExpression_ReturnsTrimmedExpression(string text)
    {
        bool detected = MathExpressionDetection.TryDetect(text, out string? expression);

        Assert.True(detected);
        Assert.Equal(text.Trim(), expression);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("42")]
    [InlineData("-5")]
    [InlineData("0xFF")]
    [InlineData("pi")]
    [InlineData("hello")]
    [InlineData("hello world")]
    [InlineData("foo + bar")]
    [InlineData("2026-12-18")]
    [InlineData("18/12/2026")]
    [InlineData("06-12-34-56-78")]
    [InlineData("1 +")]
    [InlineData("1 + 2\n3 + 4")]
    [InlineData("f(x) = x^2")]
    [InlineData("https://example.com/a-b")]
    public void TryDetect_NotAnExpression_ReturnsFalse(string? text)
    {
        bool detected = MathExpressionDetection.TryDetect(text, out string? expression);

        Assert.False(detected);
        Assert.Null(expression);
    }

    [Fact]
    public void TryDetect_TooLong_ReturnsFalse()
    {
        string text = string.Join(" + ", Enumerable.Repeat("1", 200));

        Assert.False(MathExpressionDetection.TryDetect(text, out _));
    }
}
