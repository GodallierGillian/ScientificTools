using System.Globalization;
using ScientificTools.Data;
using ScientificTools.Models.Units;
using ScientificTools.Resources;
using ScientificTools.UI.UnitConverter;

namespace ScientificTools.Tests.UI;

/// <summary>Checks that every unit, category and column is translated in English and in French.</summary>
public sealed class UnitTextsTests
{
    private readonly InMemoryUnitRepository _repository = new();

    /// <summary>Every dynamic resource key built from the catalog exists in the language.</summary>
    /// <param name="cultureName">Culture to check.</param>
    [Theory]
    [InlineData("en")]
    [InlineData("fr")]
    public void EveryCatalogKey_IsTranslated(string cultureName)
    {
        var culture = new CultureInfo(cultureName);
        var missing = new List<string>();

        foreach (UnitCategory category in _repository.GetCategories())
        {
            Check("Category_" + category);
            foreach (UnitColumn column in Enum.GetValues<UnitColumn>())
                Check($"Column_{category}_{column}");
        }

        foreach (UnitDefinition unit in _repository.GetAllUnits())
            Check("Unit_" + unit.Id);

        Assert.Empty(missing);

        void Check(string key)
        {
            if (string.IsNullOrWhiteSpace(Strings.ResourceManager.GetString(key, culture)))
                missing.Add(key);
        }
    }

    /// <summary>The French language uses the French byte symbols, English keeps the international ones.</summary>
    [Fact]
    public void Symbol_IsLocalized()
    {
        UnitDefinition mebibyte = _repository.FindById("Mebibyte")!;

        using (new CultureScope("fr-FR"))
        {
            Assert.Equal("Mio", UnitTexts.Symbol(mebibyte));
            Assert.Equal("Mio · MiB", UnitTexts.SymbolLine(mebibyte));
            Assert.Equal("Mébioctet", UnitTexts.Name(mebibyte));
        }

        using (new CultureScope("en-US"))
        {
            Assert.Equal("MiB", UnitTexts.Symbol(mebibyte));
            Assert.Equal("MiB", UnitTexts.SymbolLine(mebibyte));
            Assert.Equal("Mebibyte", UnitTexts.Name(mebibyte));
        }
    }
}
