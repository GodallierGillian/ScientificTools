using System.ComponentModel.Composition;
using DevToys.Api;
using ScientificTools.Core.Units;
using ScientificTools.Models.Units;
using ScientificTools.Utils.Constants;

namespace ScientificTools.SmartDetection;

/// <summary>
/// DevToys smart detection: when the clipboard contains a quantity such as "1.5 GiB", "100 km/h" or "-40 °F",
/// DevToys suggests the "Unit converter" tool, which opens with the right category and unit.
/// Strict mode: a bare number or a text with an unknown unit is ignored, to avoid false positives.
/// </summary>
[Export(typeof(IDataTypeDetector))]
[DataTypeName(UnitConstants.DataTypes.Quantity, baseName: PredefinedCommonDataTypeNames.Text)]
internal sealed class QuantityDataTypeDetector : IDataTypeDetector
{
    private readonly UnitConversionService _service;

    /// <summary>Creates the detector on top of the built-in unit catalog.</summary>
    public QuantityDataTypeDetector()
        : this(new UnitConversionService())
    {
    }

    /// <summary>Creates the detector with a given conversion service (used by tests).</summary>
    /// <param name="service">Conversion service used to parse the text.</param>
    internal QuantityDataTypeDetector(UnitConversionService service)
    {
        _service = service;
    }

    /// <summary>Checks whether the text found by the base "text" detector is a quantity with a known unit.</summary>
    /// <param name="data">Raw clipboard data.</param>
    /// <param name="resultFromBaseDetector">Result of the text detector (the clipboard as a string).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A successful result carrying the trimmed text if it is a quantity.</returns>
    public ValueTask<DataDetectionResult> TryDetectDataAsync(
        object data,
        DataDetectionResult? resultFromBaseDetector,
        CancellationToken cancellationToken)
    {
        if (resultFromBaseDetector?.Data is string text && IsQuantity(text))
            return ValueTask.FromResult(new DataDetectionResult(Success: true, Data: text.Trim()));

        return ValueTask.FromResult(DataDetectionResult.Unsuccessful);
    }

    /// <summary>True when the whole text is a number followed by a known unit.</summary>
    /// <param name="text">Clipboard text.</param>
    /// <returns>True for "1.5 GiB", false for "42", "hello" or "1.5 foo".</returns>
    internal bool IsQuantity(string? text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > UnitConstants.Limits.MaxDetectionLength)
            return false;

        return _service.TryParse(text, preferredCategory: null, out ParsedQuantity? quantity)
            && quantity?.Unit is not null;
    }
}
