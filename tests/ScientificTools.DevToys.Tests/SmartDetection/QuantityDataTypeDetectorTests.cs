using DevToys.Api;
using ScientificTools.SmartDetection;

namespace ScientificTools.Tests.SmartDetection;

/// <summary>Tests of the clipboard detector.</summary>
public sealed class QuantityDataTypeDetectorTests
{
    private readonly QuantityDataTypeDetector _detector = new();

    /// <summary>A number followed by a known unit is detected.</summary>
    /// <param name="text">Clipboard text.</param>
    [Theory]
    [InlineData("1.5 GiB")]
    [InlineData("100 km/h")]
    [InlineData("-40 °F")]
    [InlineData("  512Mo  ")]
    [InlineData("1 Gbps")]
    public async Task TryDetectDataAsync_Quantity_IsDetected(string text)
    {
        DataDetectionResult result = await _detector.TryDetectDataAsync(
            text,
            new DataDetectionResult(Success: true, Data: text),
            CancellationToken.None);

        Assert.True(result.Success);
        Assert.Equal(text.Trim(), result.Data);
    }

    /// <summary>Bare numbers, plain text and unknown units are ignored.</summary>
    /// <param name="text">Clipboard text.</param>
    [Theory]
    [InlineData("42")]
    [InlineData("hello world")]
    [InlineData("12 parsecs")]
    [InlineData("")]
    public async Task TryDetectDataAsync_NotAQuantity_IsIgnored(string text)
    {
        DataDetectionResult result = await _detector.TryDetectDataAsync(
            text,
            new DataDetectionResult(Success: true, Data: text),
            CancellationToken.None);

        Assert.False(result.Success);
    }

    /// <summary>Long texts are ignored, even if they start with a quantity.</summary>
    [Fact]
    public void IsQuantity_LongText_IsIgnored()
    {
        Assert.False(_detector.IsQuantity("1.5 GiB " + new string('x', 100)));
    }
}
