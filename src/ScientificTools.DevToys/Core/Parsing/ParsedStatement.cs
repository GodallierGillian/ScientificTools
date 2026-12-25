using ScientificTools.Models;
using ScientificTools.Models.Calculation;

namespace ScientificTools.Core.Parsing;

/// <summary>
/// A parsed statement: an expression, optionally assigned to a variable or bound to a function name.
/// </summary>
/// <param name="Kind">The kind of statement.</param>
/// <param name="Expression">The right-hand side expression; for an equation, the left-hand side minus the right-hand side.</param>
/// <param name="TargetName">The assigned variable or the defined function name; <see langword="null"/> for plain expressions.</param>
/// <param name="ParameterName">The parameter of a function definition; <see langword="null"/> otherwise.</param>
internal sealed record ParsedStatement(
    StatementKind Kind,
    ExpressionNode Expression,
    string? TargetName = null,
    string? ParameterName = null);
