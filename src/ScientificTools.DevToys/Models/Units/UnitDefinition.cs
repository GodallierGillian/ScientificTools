namespace ScientificTools.Models.Units;

/// <summary>
/// Definition of a unit and of its relation to the base unit of its category.
/// <para>
/// A value <c>v</c> expressed in this unit equals <c>(v + Offset) × Numerator / Denominator</c> base units.
/// The factor is stored as a fraction of two decimals so that units such as km/h (1000 / 3600 m/s)
/// or °F (5 / 9 K) are converted without the rounding error of a pre-computed factor.
/// </para>
/// </summary>
/// <param name="Id">Stable identifier, also used to build resource keys ("Unit_" + Id). E.g. "Mebibyte".</param>
/// <param name="Category">Category of the unit.</param>
/// <param name="Column">Column of the result grid in which the unit is displayed.</param>
/// <param name="Symbol">International symbol, e.g. "MiB".</param>
/// <param name="Aliases">Other spellings accepted when parsing, e.g. "Mio".</param>
/// <param name="Numerator">Numerator of the factor to the base unit (strictly positive).</param>
/// <param name="Denominator">Denominator of the factor to the base unit (strictly positive).</param>
/// <param name="Offset">Offset added before applying the factor (temperatures only, 0 otherwise).</param>
public sealed record UnitDefinition(
    string Id,
    UnitCategory Category,
    UnitColumn Column,
    string Symbol,
    IReadOnlyList<string> Aliases,
    decimal Numerator,
    decimal Denominator,
    decimal Offset)
{
    /// <summary>The symbol followed by every alias.</summary>
    public IEnumerable<string> AllSymbols => Aliases.Prepend(Symbol);

    /// <summary>True when the conversion needs an offset (temperatures), i.e. is not a simple ratio.</summary>
    public bool IsAffine => Offset != 0m;
}
