using System.Globalization;
using System.Text.RegularExpressions;
using ScientificTools.Core.Graphing;
using ScientificTools.Core.Graphing.Rendering;
using ScientificTools.Resources;

namespace ScientificTools.Tests.Core.Graphing;

public class PlotColorsTests
{
    [Fact]
    public void Choices_AreDistinctHexColors()
    {
        Assert.All(PlotColors.Choices, c => Assert.Matches(new Regex("^#[0-9a-f]{6}$"), c.Hex));
        Assert.Equal(PlotColors.Choices.Count, PlotColors.Choices.Select(c => c.Hex).Distinct().Count());
        Assert.Equal(PlotColors.Choices.Count, PlotColors.Choices.Select(c => c.Key).Distinct().Count());
    }

    [Fact]
    public void Palette_HasOneDefaultColorPerCurve()
        => Assert.Equal(PlotColors.DefaultNames.Count, PlotColors.Palette.Count);

    [Theory]
    [InlineData("en")]
    [InlineData("fr")]
    public void Choices_HaveLocalizedNames(string culture)
    {
        CultureInfo info = CultureInfo.GetCultureInfo(culture);
        Assert.All(PlotColors.Choices, c => Assert.False(string.IsNullOrEmpty(Strings.ResourceManager.GetString("Color" + c.Key, info))));
    }

    [Theory]
    [InlineData("#2F7ED8", "#2f7ed8")]
    [InlineData("2f7ed8", "#2f7ed8")]
    [InlineData("  #abc ", "#aabbcc")]
    [InlineData("f00", "#ff0000")]
    public void TryNormalizeHex_Color_ReturnsLowerCaseRrggbb(string text, string expected)
    {
        Assert.True(PlotColors.TryNormalizeHex(text, out string? hex));
        Assert.Equal(expected, hex);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("#12345")]
    [InlineData("#1234567")]
    [InlineData("#gggggg")]
    [InlineData("red")]
    [InlineData("#fff\" onload=\"x")]
    public void TryNormalizeHex_NotAColor_ReturnsFalse(string? text)
    {
        Assert.False(PlotColors.TryNormalizeHex(text, out string? hex));
        Assert.Null(hex);
    }

    [Fact]
    public void ToHex_ClampsAndRoundsComponents()
        => Assert.Equal("#ff0080", PlotColors.ToHex(300, -5, 127.6));

    [Fact]
    public void ToRgb_IsTheInverseOfToHex()
        => Assert.Equal((47, 126, 216), PlotColors.ToRgb(PlotColors.ToHex(47, 126, 216)));
}
