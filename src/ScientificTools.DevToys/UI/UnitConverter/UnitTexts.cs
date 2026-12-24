using System.Globalization;
using ScientificTools.Models.Units;
using ScientificTools.Resources;

namespace ScientificTools.UI.UnitConverter;

/// <summary>
/// Localized texts of the catalog: category names, column titles, unit names and symbols.
/// <para>
/// The keys are built from the identifiers of the catalog (<c>Unit_{Id}</c>, <c>Category_{Category}</c>,
/// <c>Column_{Category}_{Column}</c>, <c>Symbol_{Id}</c>) and looked up dynamically in <c>Resources/Strings.resx</c>.
/// <c>Symbol_{Id}</c> only exists in the languages that write the symbol differently (French: "Mio" for "MiB").
/// </para>
/// </summary>
internal static class UnitTexts
{
    /// <summary>Returns the localized name of a category, e.g. "Data storage" / "Stockage informatique".</summary>
    /// <param name="category">Category.</param>
    /// <returns>The localized name (the enum name if the resource is missing).</returns>
    public static string CategoryName(UnitCategory category)
        => Lookup("Category_" + category) ?? category.ToString();

    /// <summary>Returns the localized title of a result column, e.g. "IEC standard — base 2 (1024ⁿ)".</summary>
    /// <param name="category">Category.</param>
    /// <param name="column">Column.</param>
    /// <returns>The localized title (empty if the resource is missing).</returns>
    public static string ColumnTitle(UnitCategory category, UnitColumn column)
        => Lookup($"Column_{category}_{column}") ?? string.Empty;

    /// <summary>Returns the localized name of a unit, e.g. "Mebibyte" / "Mébioctet".</summary>
    /// <param name="unit">Unit.</param>
    /// <returns>The localized name (the identifier if the resource is missing).</returns>
    public static string Name(UnitDefinition unit)
        => Lookup("Unit_" + unit.Id) ?? unit.Id;

    /// <summary>
    /// Returns the symbol of a unit in the current language: "Mio" in French, "MiB" otherwise.
    /// </summary>
    /// <param name="unit">Unit.</param>
    /// <returns>The localized symbol, or the international one.</returns>
    public static string Symbol(UnitDefinition unit)
        => Lookup("Symbol_" + unit.Id) ?? unit.Symbol;

    /// <summary>
    /// Returns the symbols to display under the unit name: the localized symbol, followed by the
    /// international one when they differ ("Mio · MiB").
    /// </summary>
    /// <param name="unit">Unit.</param>
    /// <returns>The symbol line.</returns>
    public static string SymbolLine(UnitDefinition unit)
    {
        string local = Symbol(unit);
        return local == unit.Symbol ? local : $"{local} · {unit.Symbol}";
    }

    /// <summary>Looks up a resource in the current UI language, without falling back to the key.</summary>
    /// <param name="key">Resource key.</param>
    /// <returns>The text, or null if the key does not exist.</returns>
    private static string? Lookup(string key)
        => Strings.ResourceManager.GetString(key, Strings.Culture ?? CultureInfo.CurrentUICulture);
}
