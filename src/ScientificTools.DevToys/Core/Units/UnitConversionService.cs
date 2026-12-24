using System.Globalization;
using ScientificTools.Data;
using ScientificTools.Data.Interfaces;
using ScientificTools.Models.Units;
using ScientificTools.Resources;
using ScientificTools.Utils.Exceptions;

namespace ScientificTools.Core.Units;

/// <summary>
/// Business logic of the converter: resolves unit symbols, parses quantities and converts values.
/// <para>
/// Conversions are computed with <see cref="decimal"/> arithmetic, in a single division, so that
/// exact relations stay exact (1 GiB = 1 073 741 824 B, 1 kn = 1.852 km/h, 100 °C = 212 °F).
/// When a result does not fit in a decimal, the conversion transparently falls back to <see cref="double"/>.
/// </para>
/// </summary>
public sealed class UnitConversionService
{
    /// <summary>Creates the service on top of the built-in unit catalog.</summary>
    public UnitConversionService()
        : this(new InMemoryUnitRepository())
    {
    }

    /// <summary>Creates the service on top of a given unit catalog (used by tests).</summary>
    /// <param name="units">Unit catalog.</param>
    public UnitConversionService(IUnitRepository units)
    {
        ArgumentNullException.ThrowIfNull(units);
        Units = units;
    }

    /// <summary>The unit catalog used by the service.</summary>
    public IUnitRepository Units { get; }

    /// <summary>
    /// Finds the unit matching a symbol, an alias or an identifier.
    /// <list type="number">
    ///   <item>exact (case-sensitive) symbol or alias, in <paramref name="preferredCategory"/> first: "MB" ≠ "Mb", "b" ≠ "B";</item>
    ///   <item>unit identifier, case-insensitive: "mebibyte", "Celsius";</item>
    ///   <item>case-insensitive symbol or alias, only if it designates a single unit ("gib" → GiB).</item>
    /// </list>
    /// </summary>
    /// <param name="text">Unit as written by the user.</param>
    /// <param name="preferredCategory">Category searched first (the one displayed), if any.</param>
    /// <returns>The unit, or null if it is unknown or ambiguous.</returns>
    public UnitDefinition? ResolveUnit(string? text, UnitCategory? preferredCategory = null)
    {
        string normalized = NormalizeUnitText(text);
        if (normalized.Length == 0)
            return null;

        IReadOnlyList<UnitDefinition> all = Units.GetAllUnits();

        UnitDefinition? exact = PickPreferred(
            all.Where(u => u.AllSymbols.Any(s => string.Equals(s, normalized, StringComparison.Ordinal))).ToList(),
            preferredCategory,
            requireUnique: false);
        if (exact is not null)
            return exact;

        UnitDefinition? byId = Units.FindById(normalized);
        if (byId is not null)
            return byId;

        return PickPreferred(
            all.Where(u => u.AllSymbols.Any(s => string.Equals(s, normalized, StringComparison.OrdinalIgnoreCase))).ToList(),
            preferredCategory,
            requireUnique: true);
    }

    /// <summary>
    /// Parses a quantity typed by the user: a number, optionally followed by a unit ("1.5 GiB", "100km/h").
    /// </summary>
    /// <param name="text">Text typed by the user.</param>
    /// <param name="preferredCategory">Category used to resolve ambiguous unit symbols, if any.</param>
    /// <returns>The parsed quantity (<see cref="ParsedQuantity.Unit"/> is null for a bare number).</returns>
    /// <exception cref="InvalidQuantityException">The text does not start with a valid number.</exception>
    /// <exception cref="UnknownUnitException">The text ends with an unknown or ambiguous unit.</exception>
    public ParsedQuantity Parse(string? text, UnitCategory? preferredCategory = null)
    {
        if (!QuantityParser.TrySplit(text, out string numberText, out string unitText)
            || !QuantityParser.TryParseNumber(numberText, out NumericValue value))
        {
            throw new InvalidQuantityException(text, Strings.ErrorInvalidNumber);
        }

        if (unitText.Length == 0)
            return new ParsedQuantity(value, numberText, Unit: null);

        UnitDefinition unit = ResolveUnit(unitText, preferredCategory)
            ?? throw new UnknownUnitException(unitText, Format(Strings.ErrorUnknownUnit, unitText));

        return new ParsedQuantity(value, numberText, unit);
    }

    /// <summary>Parses a quantity without throwing (see <see cref="Parse"/>).</summary>
    /// <param name="text">Text typed by the user.</param>
    /// <param name="preferredCategory">Category used to resolve ambiguous unit symbols, if any.</param>
    /// <param name="quantity">The parsed quantity, or null.</param>
    /// <returns>True if the text is a number optionally followed by a known unit.</returns>
    public bool TryParse(string? text, UnitCategory? preferredCategory, out ParsedQuantity? quantity)
    {
        try
        {
            quantity = Parse(text, preferredCategory);
            return true;
        }
        catch (ExtensionException)
        {
            quantity = null;
            return false;
        }
    }

    /// <summary>Converts a value from one unit to another unit of the same category.</summary>
    /// <param name="value">Value expressed in <paramref name="from"/>.</param>
    /// <param name="from">Source unit.</param>
    /// <param name="to">Target unit.</param>
    /// <returns>The value expressed in <paramref name="to"/>: exact when it fits in a decimal.</returns>
    /// <exception cref="IncompatibleUnitsException">The units do not belong to the same category.</exception>
    public NumericValue Convert(NumericValue value, UnitDefinition from, UnitDefinition to)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);

        if (from.Category != to.Category)
        {
            throw new IncompatibleUnitsException(
                from,
                to,
                Format(Strings.ErrorIncompatibleUnits, from.Symbol, to.Symbol));
        }

        if (from.Id == to.Id)
            return value;

        if (value.IsExact && TryConvertExactly(value.Decimal, from, to, out decimal exact))
            return NumericValue.FromDecimal(exact);

        return ConvertApproximately(value.Double, from, to);
    }

    /// <summary>Converts a value into every unit of its category, in display order.</summary>
    /// <param name="value">Value expressed in <paramref name="from"/>.</param>
    /// <param name="from">Source unit.</param>
    /// <returns>One result per unit of the category (including the source unit itself).</returns>
    public IReadOnlyList<ConversionResult> ConvertAll(NumericValue value, UnitDefinition from)
    {
        ArgumentNullException.ThrowIfNull(from);
        return Units
            .GetUnits(from.Category)
            .Select(to => new ConversionResult(to, Convert(value, from, to)))
            .ToArray();
    }

    // ---------------------------------------------------------------- Helpers

    /// <summary>
    /// Exact conversion: ((v + offsetFrom) × numFrom × denTo) / (denFrom × numTo) − offsetTo.
    /// Multiplying before dividing keeps fractions such as 1000 / 3600 exact whenever the result is finite.
    /// </summary>
    /// <param name="value">Value in the source unit.</param>
    /// <param name="from">Source unit.</param>
    /// <param name="to">Target unit.</param>
    /// <param name="result">The converted value.</param>
    /// <returns>False if an intermediate result overflows the decimal range.</returns>
    private static bool TryConvertExactly(decimal value, UnitDefinition from, UnitDefinition to, out decimal result)
    {
        try
        {
            decimal numerator = (value + from.Offset) * from.Numerator * to.Denominator;
            decimal denominator = from.Denominator * to.Numerator;
            result = (numerator / denominator) - to.Offset;

            // A non-zero result smaller than 10^-28 would be rounded to 0: use the double path instead.
            if (result == 0m && numerator != 0m && !to.IsAffine)
                return false;

            return true;
        }
        catch (OverflowException)
        {
            result = 0m;
            return false;
        }
    }

    /// <summary>Approximate conversion with doubles, used when the exact one overflows.</summary>
    /// <param name="value">Value in the source unit.</param>
    /// <param name="from">Source unit.</param>
    /// <param name="to">Target unit.</param>
    /// <returns>The converted (approximate) value, clamped to the double range.</returns>
    private static NumericValue ConvertApproximately(double value, UnitDefinition from, UnitDefinition to)
    {
        double inBase = (value + (double)from.Offset) * (double)from.Numerator / (double)from.Denominator;
        double result = (inBase * (double)to.Denominator / (double)to.Numerator) - (double)to.Offset;

        if (!double.IsFinite(result))
            result = result > 0 || double.IsNaN(result) ? double.MaxValue : double.MinValue;

        return NumericValue.FromDouble(result);
    }

    /// <summary>
    /// Picks a unit among candidates: the one of the preferred category first, then a global one.
    /// </summary>
    /// <param name="candidates">Matching units.</param>
    /// <param name="preferredCategory">Category searched first.</param>
    /// <param name="requireUnique">True to reject ambiguous matches (more than one candidate in the scope).</param>
    /// <returns>The chosen unit, or null.</returns>
    private static UnitDefinition? PickPreferred(
        IReadOnlyList<UnitDefinition> candidates,
        UnitCategory? preferredCategory,
        bool requireUnique)
    {
        if (candidates.Count == 0)
            return null;

        if (preferredCategory is UnitCategory category)
        {
            List<UnitDefinition> inCategory = candidates.Where(u => u.Category == category).ToList();
            if (inCategory.Count == 1 || (inCategory.Count > 1 && !requireUnique))
                return inCategory[0];

            if (inCategory.Count > 1)
                return null; // Ambiguous inside the displayed category.
        }

        if (candidates.Count == 1 || !requireUnique)
            return candidates[0];

        return null;
    }

    /// <summary>Trims a unit and harmonizes its spacing ("° C" → "°C", "fl  oz" → "fl oz").</summary>
    /// <param name="text">Unit as written by the user.</param>
    /// <returns>The normalized unit text (empty if none).</returns>
    private static string NormalizeUnitText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        string collapsed = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return collapsed.Replace("° ", "°", StringComparison.Ordinal);
    }

    /// <summary>Formats a localized message with the current culture.</summary>
    /// <param name="format">Composite format.</param>
    /// <param name="args">Arguments.</param>
    /// <returns>The formatted message.</returns>
    private static string Format(string format, params object[] args) => string.Format(CultureInfo.CurrentCulture, format, args);
}
