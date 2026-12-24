using ScientificTools.Models.Units;

namespace ScientificTools.Data.Interfaces;

/// <summary>
/// Read access to the unit catalog: categories, units and their conversion factors.
/// The contract lets the business logic be tested with a custom catalog.
/// </summary>
public interface IUnitRepository
{
    /// <summary>Returns the categories, in display order.</summary>
    /// <returns>Every category that contains at least one unit.</returns>
    IReadOnlyList<UnitCategory> GetCategories();

    /// <summary>Returns the units of a category, in display order.</summary>
    /// <param name="category">Category to list.</param>
    /// <returns>The units of the category (empty if the category is unknown).</returns>
    IReadOnlyList<UnitDefinition> GetUnits(UnitCategory category);

    /// <summary>Returns every unit of every category.</summary>
    /// <returns>All the units, grouped by category in display order.</returns>
    IReadOnlyList<UnitDefinition> GetAllUnits();

    /// <summary>Returns the unit selected by default as the source unit of a category.</summary>
    /// <param name="category">Category.</param>
    /// <returns>The default source unit.</returns>
    UnitDefinition GetDefaultUnit(UnitCategory category);

    /// <summary>Finds a unit by its identifier (case-insensitive).</summary>
    /// <param name="id">Identifier, e.g. "Mebibyte".</param>
    /// <returns>The unit, or null if no unit has this identifier.</returns>
    UnitDefinition? FindById(string? id);
}
