using ScientificTools.Models;
using ScientificTools.Models.Calculation;

namespace ScientificTools.Core.Evaluation;

/// <summary>
/// Settings used to compile an expression.
/// </summary>
/// <param name="AngleUnit">The unit of trigonometric functions.</param>
/// <param name="Variables">The user variables (including <c>ans</c>), by name.</param>
/// <param name="ParameterName">The name of the free variable (e.g. <c>x</c> for plotted functions), or <see langword="null"/>.</param>
/// <param name="Strict">
/// When <see langword="true"/>, invalid bitwise operands throw an exception (calculator);
/// otherwise they produce NaN (plotter, where an exception per sample would be too costly).
/// </param>
/// <param name="SecondParameterName">The name of the second free variable (<c>y</c> in equations), or <see langword="null"/>.</param>
internal sealed record EvaluationContext(
    AngleUnit AngleUnit,
    IReadOnlyDictionary<string, double> Variables,
    string? ParameterName = null,
    bool Strict = true,
    string? SecondParameterName = null);
