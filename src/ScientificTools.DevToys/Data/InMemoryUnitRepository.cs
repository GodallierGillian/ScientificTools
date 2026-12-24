using ScientificTools.Data.Interfaces;
using ScientificTools.Models.Units;
using static ScientificTools.Models.Units.UnitColumn;

namespace ScientificTools.Data;

/// <summary>
/// <see cref="IUnitRepository"/> implementation backed by a built-in, read-only catalog.
/// Everything is compiled into the extension: the tool works 100 % offline.
/// <para>
/// Base units: bit (data storage), bit per second (transfer rate), gram (mass), millilitre (volume),
/// metre per second (speed), metre (length), kelvin (temperature) and second (time).
/// Every factor is an exact legal definition (e.g. 1 lb = 453.59237 g, 1 US gal = 3 785.411784 ml,
/// 1 mph = 0.44704 m/s, 1 kn = 1852 / 3600 m/s).
/// </para>
/// </summary>
public sealed class InMemoryUnitRepository : IUnitRepository
{
    private static readonly IReadOnlyList<UnitDefinition> Catalog =
    [
        .. DataStorageUnits(),
        .. DataTransferRateUnits(),
        .. MassUnits(),
        .. VolumeUnits(),
        .. SpeedUnits(),
        .. LengthUnits(),
        .. TemperatureUnits(),
        .. TimeUnits(),
    ];

    private static readonly IReadOnlyDictionary<UnitCategory, string> DefaultUnitIds = new Dictionary<UnitCategory, string>
    {
        [UnitCategory.DataStorage] = "Gibibyte",
        [UnitCategory.DataTransferRate] = "MegabitPerSecond",
        [UnitCategory.Mass] = "Kilogram",
        [UnitCategory.Volume] = "Litre",
        [UnitCategory.Speed] = "KilometrePerHour",
        [UnitCategory.Length] = "Metre",
        [UnitCategory.Temperature] = "Celsius",
        [UnitCategory.Time] = "Hour",
    };

    private static readonly IReadOnlyDictionary<UnitCategory, IReadOnlyList<UnitDefinition>> ByCategory =
        Catalog
            .GroupBy(unit => unit.Category)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<UnitDefinition>)group.ToArray());

    private static readonly IReadOnlyDictionary<string, UnitDefinition> ById =
        Catalog.ToDictionary(unit => unit.Id, StringComparer.OrdinalIgnoreCase);

    private static readonly IReadOnlyList<UnitCategory> Categories =
        Enum.GetValues<UnitCategory>().Where(ByCategory.ContainsKey).ToArray();

    /// <inheritdoc />
    public IReadOnlyList<UnitCategory> GetCategories() => Categories;

    /// <inheritdoc />
    public IReadOnlyList<UnitDefinition> GetUnits(UnitCategory category)
        => ByCategory.TryGetValue(category, out IReadOnlyList<UnitDefinition>? units) ? units : [];

    /// <inheritdoc />
    public IReadOnlyList<UnitDefinition> GetAllUnits() => Catalog;

    /// <inheritdoc />
    public UnitDefinition GetDefaultUnit(UnitCategory category)
        => DefaultUnitIds.TryGetValue(category, out string? id) && ById.TryGetValue(id, out UnitDefinition? unit)
            ? unit
            : GetUnits(category)[0];

    /// <inheritdoc />
    public UnitDefinition? FindById(string? id)
        => id is not null && ById.TryGetValue(id, out UnitDefinition? unit) ? unit : null;

    // ---------------------------------------------------------------- Catalog

    /// <summary>
    /// Data storage, base unit = bit. Left column: SI multiples (1000ⁿ), right column: IEC multiples (1024ⁿ).
    /// French symbols (o, Ko, Mio…) are accepted as aliases.
    /// </summary>
    private static IEnumerable<UnitDefinition> DataStorageUnits()
    {
        const UnitCategory c = UnitCategory.DataStorage;
        yield return Unit("Bit", c, Primary, "b", 1m, ["bit", "bits"]);
        yield return Unit("Byte", c, Primary, "B", 8m, ["o", "byte", "bytes", "octet", "octets"]);
        yield return Unit("Kilobyte", c, Primary, "KB", 8_000m, ["kB", "Ko", "ko"]);
        yield return Unit("Megabyte", c, Primary, "MB", 8_000_000m, ["Mo"]);
        yield return Unit("Gigabyte", c, Primary, "GB", 8_000_000_000m, ["Go"]);
        yield return Unit("Terabyte", c, Primary, "TB", 8_000_000_000_000m, ["To"]);
        yield return Unit("Petabyte", c, Primary, "PB", 8_000_000_000_000_000m, ["Po"]);
        yield return Unit("Kibibyte", c, Secondary, "KiB", 8_192m, ["Kio", "kiB", "kio"]);
        yield return Unit("Mebibyte", c, Secondary, "MiB", 8_388_608m, ["Mio"]);
        yield return Unit("Gibibyte", c, Secondary, "GiB", 8_589_934_592m, ["Gio"]);
        yield return Unit("Tebibyte", c, Secondary, "TiB", 8_796_093_022_208m, ["Tio"]);
        yield return Unit("Pebibyte", c, Secondary, "PiB", 9_007_199_254_740_992m, ["Pio"]);
    }

    /// <summary>
    /// Data transfer rate, base unit = bit per second. Same SI / IEC split as the data storage.
    /// </summary>
    private static IEnumerable<UnitDefinition> DataTransferRateUnits()
    {
        const UnitCategory c = UnitCategory.DataTransferRate;
        yield return Unit("BitPerSecond", c, Primary, "bit/s", 1m, ["bps", "b/s"]);
        yield return Unit("KilobitPerSecond", c, Primary, "kbit/s", 1_000m, ["kbps", "Kbps", "kb/s", "Kbit/s"]);
        yield return Unit("MegabitPerSecond", c, Primary, "Mbit/s", 1_000_000m, ["Mbps", "Mb/s"]);
        yield return Unit("GigabitPerSecond", c, Primary, "Gbit/s", 1_000_000_000m, ["Gbps", "Gb/s"]);
        yield return Unit("TerabitPerSecond", c, Primary, "Tbit/s", 1_000_000_000_000m, ["Tbps", "Tb/s"]);
        yield return Unit("BytePerSecond", c, Primary, "B/s", 8m, ["Bps", "o/s"]);
        yield return Unit("KilobytePerSecond", c, Primary, "kB/s", 8_000m, ["KB/s", "kBps", "KBps", "ko/s", "Ko/s"]);
        yield return Unit("MegabytePerSecond", c, Primary, "MB/s", 8_000_000m, ["MBps", "Mo/s"]);
        yield return Unit("GigabytePerSecond", c, Primary, "GB/s", 8_000_000_000m, ["GBps", "Go/s"]);
        yield return Unit("TerabytePerSecond", c, Primary, "TB/s", 8_000_000_000_000m, ["TBps", "To/s"]);
        yield return Unit("KibibitPerSecond", c, Secondary, "Kibit/s", 1_024m, ["Kibps"]);
        yield return Unit("MebibitPerSecond", c, Secondary, "Mibit/s", 1_048_576m, ["Mibps"]);
        yield return Unit("GibibitPerSecond", c, Secondary, "Gibit/s", 1_073_741_824m, ["Gibps"]);
        yield return Unit("KibibytePerSecond", c, Secondary, "KiB/s", 8_192m, ["Kio/s"]);
        yield return Unit("MebibytePerSecond", c, Secondary, "MiB/s", 8_388_608m, ["Mio/s"]);
        yield return Unit("GibibytePerSecond", c, Secondary, "GiB/s", 8_589_934_592m, ["Gio/s"]);
        yield return Unit("TebibytePerSecond", c, Secondary, "TiB/s", 8_796_093_022_208m, ["Tio/s"]);
    }

    /// <summary>Mass, base unit = gram.</summary>
    private static IEnumerable<UnitDefinition> MassUnits()
    {
        const UnitCategory c = UnitCategory.Mass;
        yield return Unit("Milligram", c, Primary, "mg", 0.001m, []);
        yield return Unit("Gram", c, Primary, "g", 1m, []);
        yield return Unit("Kilogram", c, Primary, "kg", 1_000m, []);
        yield return Unit("Tonne", c, Primary, "t", 1_000_000m, ["tonne", "tonnes"]);
        yield return Unit("Ounce", c, Secondary, "oz", 28.349523125m, []);
        yield return Unit("Pound", c, Secondary, "lb", 453.59237m, ["lbs"]);
        yield return Unit("Stone", c, Secondary, "st", 6_350.29318m, []);
    }

    /// <summary>Volume, base unit = millilitre. Pint and gallon are given in US and UK (imperial) flavors.</summary>
    private static IEnumerable<UnitDefinition> VolumeUnits()
    {
        const UnitCategory c = UnitCategory.Volume;
        yield return Unit("Millilitre", c, Primary, "ml", 1m, ["mL"]);
        yield return Unit("Centilitre", c, Primary, "cl", 10m, ["cL"]);
        yield return Unit("Decilitre", c, Primary, "dl", 100m, ["dL"]);
        yield return Unit("Litre", c, Primary, "l", 1_000m, ["L"]);
        yield return Unit("CubicMetre", c, Primary, "m³", 1_000_000m, ["m3"]);
        yield return Unit("FluidOunceUs", c, Secondary, "fl oz", 29.5735295625m, ["floz", "fl.oz", "fl oz US"]);
        yield return Unit("PintUs", c, Secondary, "pt", 473.176473m, ["pt US"]);
        yield return Unit("GallonUs", c, Secondary, "gal", 3_785.411784m, ["gal US"]);
        yield return Unit("PintUk", c, Secondary, "pt UK", 568.26125m, ["imp pt"]);
        yield return Unit("GallonUk", c, Secondary, "gal UK", 4_546.09m, ["imp gal"]);
    }

    /// <summary>Speed, base unit = metre per second.</summary>
    private static IEnumerable<UnitDefinition> SpeedUnits()
    {
        const UnitCategory c = UnitCategory.Speed;
        yield return Unit("MetrePerSecond", c, Primary, "m/s", 1m, ["mps"]);
        yield return Unit("KilometrePerHour", c, Primary, "km/h", 1_000m, ["kmh", "kph", "km/hr"], denominator: 3_600m);
        yield return Unit("MilePerHour", c, Secondary, "mph", 0.44704m, ["mi/h"]);
        yield return Unit("Knot", c, Secondary, "kn", 1_852m, ["kt", "knot", "knots", "nd"], denominator: 3_600m);
        yield return Unit("FootPerSecond", c, Secondary, "ft/s", 0.3048m, ["fps"]);
    }

    /// <summary>Length, base unit = metre.</summary>
    private static IEnumerable<UnitDefinition> LengthUnits()
    {
        const UnitCategory c = UnitCategory.Length;
        yield return Unit("Nanometre", c, Primary, "nm", 0.000000001m, []);
        yield return Unit("Micrometre", c, Primary, "µm", 0.000001m, ["um", "μm"]);
        yield return Unit("Millimetre", c, Primary, "mm", 0.001m, []);
        yield return Unit("Centimetre", c, Primary, "cm", 0.01m, []);
        yield return Unit("Metre", c, Primary, "m", 1m, []);
        yield return Unit("Kilometre", c, Primary, "km", 1_000m, []);
        yield return Unit("Inch", c, Secondary, "in", 0.0254m, ["inch", "inches"]);
        yield return Unit("Foot", c, Secondary, "ft", 0.3048m, ["feet", "foot"]);
        yield return Unit("Yard", c, Secondary, "yd", 0.9144m, []);
        yield return Unit("Mile", c, Secondary, "mi", 1_609.344m, []);
        yield return Unit("NauticalMile", c, Secondary, "nmi", 1_852m, ["NM"]);
    }

    /// <summary>
    /// Temperature, base unit = kelvin. K = (°C + 273.15) and K = (°F + 459.67) × 5 / 9.
    /// </summary>
    private static IEnumerable<UnitDefinition> TemperatureUnits()
    {
        const UnitCategory c = UnitCategory.Temperature;
        yield return Unit("Celsius", c, Primary, "°C", 1m, ["C", "degC", "℃"], offset: 273.15m);
        yield return Unit("Kelvin", c, Primary, "K", 1m, ["kelvin"]);
        yield return Unit("Fahrenheit", c, Secondary, "°F", 5m, ["F", "degF", "℉"], denominator: 9m, offset: 459.67m);
    }

    /// <summary>Duration, base unit = second.</summary>
    private static IEnumerable<UnitDefinition> TimeUnits()
    {
        const UnitCategory c = UnitCategory.Time;
        yield return Unit("Nanosecond", c, Primary, "ns", 0.000000001m, []);
        yield return Unit("Microsecond", c, Primary, "µs", 0.000001m, ["us", "μs"]);
        yield return Unit("Millisecond", c, Primary, "ms", 0.001m, []);
        yield return Unit("Second", c, Primary, "s", 1m, ["sec"]);
        yield return Unit("Minute", c, Secondary, "min", 60m, []);
        yield return Unit("Hour", c, Secondary, "h", 3_600m, ["hr"]);
        yield return Unit("Day", c, Secondary, "d", 86_400m, ["j", "day", "days"]);
        yield return Unit("Week", c, Secondary, "wk", 604_800m, ["sem", "week", "weeks"]);
    }

    /// <summary>Creates a unit definition (shortcut used by the catalog above).</summary>
    /// <param name="id">Stable identifier.</param>
    /// <param name="category">Category.</param>
    /// <param name="column">Display column.</param>
    /// <param name="symbol">International symbol.</param>
    /// <param name="numerator">Numerator of the factor to the base unit.</param>
    /// <param name="aliases">Other accepted spellings.</param>
    /// <param name="denominator">Denominator of the factor to the base unit.</param>
    /// <param name="offset">Offset added before applying the factor (temperatures).</param>
    /// <returns>The unit definition.</returns>
    private static UnitDefinition Unit(
        string id,
        UnitCategory category,
        UnitColumn column,
        string symbol,
        decimal numerator,
        string[] aliases,
        decimal denominator = 1m,
        decimal offset = 0m)
        => new(id, category, column, symbol, aliases, numerator, denominator, offset);
}
