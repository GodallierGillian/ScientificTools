namespace ScientificTools.Models.Calculation;

/// <summary>
/// Kind of statement typed by the user.
/// </summary>
internal enum StatementKind
{
    /// <summary>A plain expression, e.g. <c>2 * sin(pi / 4)</c>.</summary>
    Expression,

    /// <summary>A variable assignment, e.g. <c>rate = 0.05</c>.</summary>
    VariableAssignment,

    /// <summary>A single-parameter function definition, e.g. <c>f(x) = x^2</c>.</summary>
    FunctionDefinition,

    /// <summary>An equation between two expressions, e.g. <c>x^2 + y^2 = 1</c>.</summary>
    Equation,
}
