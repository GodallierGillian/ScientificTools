using System.Globalization;
using ScientificTools.Core.Units;
using ScientificTools.Models.Units;
using ScientificTools.Utils.Exceptions;

namespace ScientificTools.Tests.Core.Units;

/// <summary>Tests of the conversions, unit resolution and quantity parsing.</summary>
public sealed class UnitConversionServiceTests
{
    private readonly UnitConversionService _service = new();

    /// <summary>Conversions with an exact expected result (the decimal arithmetic must not lose any digit).</summary>
    /// <param name="value">Value in the source unit.</param>
    /// <param name="from">Source unit symbol.</param>
    /// <param name="to">Target unit symbol.</param>
    /// <param name="expected">Expected exact value.</param>
    [Theory]
    // Data storage: SI vs IEC.
    [InlineData("1", "GiB", "B", "1073741824")]
    [InlineData("1", "MiB", "B", "1048576")]
    [InlineData("1", "MiB", "MB", "1.048576")]
    [InlineData("1", "GiB", "GB", "1.073741824")]
    [InlineData("1", "TB", "GiB", "931.3225746154785156250")]
    [InlineData("1", "B", "b", "8")]
    [InlineData("1", "PiB", "KiB", "1099511627776")]
    [InlineData("1", "KB", "B", "1000")]
    // Data transfer rate.
    [InlineData("100", "Mbit/s", "MB/s", "12.5")]
    [InlineData("1", "Gbit/s", "MiB/s", "119.20928955078125")]
    // Mass.
    [InlineData("1", "lb", "kg", "0.45359237")]
    [InlineData("1", "oz", "g", "28.349523125")]
    [InlineData("2.5", "t", "kg", "2500")]
    // Volume.
    [InlineData("1", "gal", "l", "3.785411784")]
    [InlineData("1", "m³", "l", "1000")]
    [InlineData("1", "pt", "ml", "473.176473")]
    // Speed (fractions 1000/3600 and 1852/3600 stay exact).
    [InlineData("1", "kn", "km/h", "1.852")]
    [InlineData("36", "km/h", "m/s", "10")]
    [InlineData("1", "mph", "km/h", "1.609344")]
    // Length.
    [InlineData("1", "mi", "m", "1609.344")]
    [InlineData("1", "in", "cm", "2.54")]
    // Temperature (affine).
    [InlineData("100", "°C", "°F", "212")]
    [InlineData("-40", "°C", "°F", "-40")]
    [InlineData("0", "K", "°C", "-273.15")]
    [InlineData("32", "°F", "K", "273.15")]
    [InlineData("273.15", "K", "°C", "0")]
    // Time.
    [InlineData("1", "wk", "h", "168")]
    [InlineData("1500", "ms", "s", "1.5")]
    public void Convert_KnownRelations_IsExact(string value, string from, string to, string expected)
    {
        NumericValue result = _service.Convert(Exact(value), Unit(from), Unit(to));

        Assert.True(result.IsExact);
        Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), result.Decimal);
    }

    /// <summary>Repeating fractions are computed with the full decimal precision.</summary>
    [Fact]
    public void Convert_RepeatingFraction_KeepsTwentyEightDigits()
    {
        NumericValue result = _service.Convert(Exact("1"), Unit("km/h"), Unit("m/s"));

        Assert.Equal(0.2777777777777777777777777778m, result.Decimal);
    }

    /// <summary>A conversion and its inverse give back the original value.</summary>
    [Fact]
    public void Convert_RoundTrip_ReturnsOriginalValue()
    {
        NumericValue there = _service.Convert(Exact("123.456"), Unit("GiB"), Unit("MB"));
        NumericValue back = _service.Convert(there, Unit("MB"), Unit("GiB"));

        Assert.Equal(123.456m, back.Decimal);
    }

    /// <summary>A result beyond the decimal range falls back to an approximate double.</summary>
    [Fact]
    public void Convert_Overflow_FallsBackToDouble()
    {
        NumericValue result = _service.Convert(Exact("1e20"), Unit("PiB"), Unit("b"));

        Assert.False(result.IsExact);
        Assert.Equal(1e20 * 9007199254740992d, result.Double, 1e20);
    }

    /// <summary>A result too small for a decimal is kept as a non-zero double.</summary>
    [Fact]
    public void Convert_Underflow_IsNotZero()
    {
        NumericValue result = _service.Convert(Exact("1e-20"), Unit("b"), Unit("PB"));

        Assert.False(result.IsZero);
        Assert.Equal(1.25e-36, result.Double, 1e-40);
    }

    /// <summary>Units of different categories cannot be converted.</summary>
    [Fact]
    public void Convert_DifferentCategories_Throws()
    {
        Assert.Throws<IncompatibleUnitsException>(() => _service.Convert(Exact("1"), Unit("kg"), Unit("MiB")));
    }

    /// <summary>ConvertAll returns one result per unit of the category, the source included.</summary>
    [Fact]
    public void ConvertAll_ReturnsEveryUnitOfTheCategory()
    {
        UnitDefinition source = Unit("MiB");

        IReadOnlyList<ConversionResult> results = _service.ConvertAll(Exact("1"), source);

        Assert.Equal(_service.Units.GetUnits(UnitCategory.DataStorage).Count, results.Count);
        Assert.Equal(1m, results.Single(r => r.Unit.Id == "Mebibyte").Value.Decimal);
        Assert.Equal(8388608m, results.Single(r => r.Unit.Id == "Bit").Value.Decimal);
    }

    /// <summary>Unit resolution is case-sensitive first: "b" is a bit, "B" a byte, "Mbps" ≠ "MBps".</summary>
    /// <param name="text">Unit text.</param>
    /// <param name="expectedId">Expected unit identifier.</param>
    [Theory]
    [InlineData("b", "Bit")]
    [InlineData("B", "Byte")]
    [InlineData("Mbps", "MegabitPerSecond")]
    [InlineData("MBps", "MegabytePerSecond")]
    [InlineData("Mio", "Mebibyte")]
    [InlineData("Ko", "Kilobyte")]
    [InlineData("gib", "Gibibyte")]
    [InlineData("mebibyte", "Mebibyte")]
    [InlineData("° C", "Celsius")]
    [InlineData("fl   oz", "FluidOunceUs")]
    [InlineData("nm", "Nanometre")]
    [InlineData("NM", "NauticalMile")]
    [InlineData("µm", "Micrometre")]
    public void ResolveUnit_KnownSpellings_ReturnsUnit(string text, string expectedId)
    {
        Assert.Equal(expectedId, _service.ResolveUnit(text)?.Id);
    }

    /// <summary>Unknown units and ambiguous case-insensitive spellings are not resolved.</summary>
    /// <param name="text">Unit text.</param>
    [Theory]
    [InlineData("foo")]
    [InlineData("mbps")] // Mbps or MBps?
    [InlineData("Nm")] // nm or NM?
    [InlineData("")]
    public void ResolveUnit_UnknownOrAmbiguous_ReturnsNull(string text)
    {
        Assert.Null(_service.ResolveUnit(text));
    }

    /// <summary>Parse returns the number, the number text and the unit.</summary>
    [Fact]
    public void Parse_QuantityWithUnit_ReturnsAllParts()
    {
        ParsedQuantity quantity = _service.Parse("1,5 Gio");

        Assert.Equal(1.5m, quantity.Value.Decimal);
        Assert.Equal("1,5", quantity.NumberText);
        Assert.Equal("Gibibyte", quantity.Unit?.Id);
    }

    /// <summary>Parse of a bare number has no unit.</summary>
    [Fact]
    public void Parse_BareNumber_HasNoUnit()
    {
        Assert.Null(_service.Parse("1.5e6").Unit);
    }

    /// <summary>Parse reports invalid numbers and unknown units with distinct exceptions.</summary>
    [Fact]
    public void Parse_Errors_ThrowDedicatedExceptions()
    {
        Assert.Throws<InvalidQuantityException>(() => _service.Parse("abc"));
        UnknownUnitException ex = Assert.Throws<UnknownUnitException>(() => _service.Parse("12 parsecs"));
        Assert.Equal("parsecs", ex.UnitText);
    }

    /// <summary>Parses an invariant decimal into an exact numeric value.</summary>
    private static NumericValue Exact(string value)
    {
        Assert.True(QuantityParser.TryParseNumber(value, out NumericValue parsed));
        return parsed;
    }

    /// <summary>Resolves a unit that must exist.</summary>
    private UnitDefinition Unit(string symbol)
        => _service.ResolveUnit(symbol) ?? throw new InvalidOperationException($"Unknown unit {symbol}");
}
