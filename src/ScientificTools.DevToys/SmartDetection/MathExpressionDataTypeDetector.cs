using System.ComponentModel.Composition;
using DevToys.Api;
using ScientificTools.Utils.Constants;

namespace ScientificTools.SmartDetection;

/// <summary>
/// Smart detection: offers the calculator when the clipboard holds a math expression such as <c>2 * sin(pi / 4)</c>.
/// </summary>
[Export(typeof(IDataTypeDetector))]
[DataTypeName(AppConstants.MathExpressionDataTypeName, baseName: PredefinedCommonDataTypeNames.Text)]
internal sealed class MathExpressionDataTypeDetector : IDataTypeDetector
{
    /// <inheritdoc />
    public ValueTask<DataDetectionResult> TryDetectDataAsync(
        object data,
        DataDetectionResult? resultFromBaseDetector,
        CancellationToken cancellationToken)
    {
        string? text = resultFromBaseDetector?.Data as string ?? data as string;
        return ValueTask.FromResult(
            MathExpressionDetection.TryDetect(text, out string? expression)
                ? new DataDetectionResult(Success: true, Data: expression)
                : DataDetectionResult.Unsuccessful);
    }
}
