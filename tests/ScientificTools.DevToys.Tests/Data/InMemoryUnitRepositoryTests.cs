using ScientificTools.Data;
using ScientificTools.Models.Units;

namespace ScientificTools.Tests.Data;

/// <summary>Consistency checks of the built-in unit catalog.</summary>
public sealed class InMemoryUnitRepositoryTests
{
    private readonly InMemoryUnitRepository _repository = new();

    /// <summary>Every category of the enum has units, and the data storage comes first (default category).</summary>
    [Fact]
    public void GetCategories_ContainsEveryCategory_DataStorageFirst()
    {
        IReadOnlyList<UnitCategory> categories = _repository.GetCategories();

        Assert.Equal(Enum.GetValues<UnitCategory>(), categories);
        Assert.Equal(UnitCategory.DataStorage, categories[0]);
    }

    /// <summary>The data storage units of the specification are split between the SI and IEC columns.</summary>
    [Fact]
    public void DataStorage_SplitsSiAndIecColumns()
    {
        IReadOnlyList<UnitDefinition> units = _repository.GetUnits(UnitCategory.DataStorage);

        Assert.Equal(
            ["b", "B", "KB", "MB", "GB", "TB", "PB"],
            units.Where(u => u.Column == UnitColumn.Primary).Select(u => u.Symbol));
        Assert.Equal(
            ["KiB", "MiB", "GiB", "TiB", "PiB"],
            units.Where(u => u.Column == UnitColumn.Secondary).Select(u => u.Symbol));
    }

    /// <summary>Identifiers are unique (they are used as resource keys and UI element ids).</summary>
    [Fact]
    public void Ids_AreUnique()
    {
        IReadOnlyList<UnitDefinition> all = _repository.GetAllUnits();

        Assert.Equal(all.Count, all.Select(u => u.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    /// <summary>
    /// A symbol or alias designates a single unit across the whole catalog (case-sensitive),
    /// otherwise typing it could select a unit of the wrong category.
    /// </summary>
    [Fact]
    public void SymbolsAndAliases_AreGloballyUnique()
    {
        List<string> duplicates = _repository.GetAllUnits()
            .SelectMany(u => u.AllSymbols)
            .GroupBy(s => s, StringComparer.Ordinal)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();

        Assert.Empty(duplicates);
    }

    /// <summary>Every factor is strictly positive and only temperatures use an offset.</summary>
    [Fact]
    public void Factors_ArePositive_OffsetsOnlyForTemperatures()
    {
        foreach (UnitDefinition unit in _repository.GetAllUnits())
        {
            Assert.True(unit.Numerator > 0m, unit.Id);
            Assert.True(unit.Denominator > 0m, unit.Id);
            if (unit.IsAffine)
                Assert.Equal(UnitCategory.Temperature, unit.Category);
        }
    }

    /// <summary>Each category uses both result columns and has a default unit of its own.</summary>
    [Fact]
    public void EveryCategory_HasTwoColumnsAndADefaultUnit()
    {
        foreach (UnitCategory category in _repository.GetCategories())
        {
            IReadOnlyList<UnitDefinition> units = _repository.GetUnits(category);
            Assert.Contains(units, u => u.Column == UnitColumn.Primary);
            Assert.Contains(units, u => u.Column == UnitColumn.Secondary);
            Assert.Equal(category, _repository.GetDefaultUnit(category).Category);
        }
    }

    /// <summary>Units can be found by identifier, case-insensitively.</summary>
    [Fact]
    public void FindById_IsCaseInsensitive()
    {
        Assert.Equal("MiB", _repository.FindById("mebibyte")?.Symbol);
        Assert.Null(_repository.FindById("unknown"));
        Assert.Null(_repository.FindById(null));
    }
}
