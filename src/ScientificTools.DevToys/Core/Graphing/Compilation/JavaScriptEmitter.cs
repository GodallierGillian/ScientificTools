using System.Globalization;
using System.Text;
using ScientificTools.Core.Evaluation;
using ScientificTools.Core.Parsing;
using ScientificTools.Utils.Exceptions;

namespace ScientificTools.Core.Graphing.Compilation;

/// <summary>
/// Translates an expression tree into a JavaScript expression of <c>x</c> (and <c>y</c> for equations), evaluated by the interactive plotter.
/// </summary>
/// <remarks>
/// The output only contains numeric literals, the identifiers <c>x</c> and <c>y</c>, arithmetic operators and calls to the
/// runtime object <c>R</c> defined in <c>Assets/Web/plotter.js</c>: user text is never copied into the script.
/// Variables and constants are replaced by their numeric value.
/// </remarks>
internal static class JavaScriptEmitter
{
    /// <summary>
    /// Emits the JavaScript code of an expression.
    /// </summary>
    /// <param name="node">The expression tree.</param>
    /// <param name="parameterName">The free variable of the expression, mapped to <c>x</c>.</param>
    /// <param name="variables">The user variables, inlined as constants.</param>
    /// <param name="secondParameterName">The second free variable, mapped to <c>y</c>, for equations.</param>
    /// <exception cref="ExpressionException">A name is unknown.</exception>
    public static string Emit(
        ExpressionNode node,
        string parameterName,
        IReadOnlyDictionary<string, double> variables,
        string? secondParameterName = null)
    {
        ArgumentNullException.ThrowIfNull(node);
        var builder = new StringBuilder();
        EmitNode(builder, node, parameterName, variables, secondParameterName);
        return builder.ToString();
    }

    /// <summary>
    /// Formats a number as a JavaScript literal (round-trip precision).
    /// </summary>
    /// <param name="value">The value to format.</param>
    public static string FormatNumber(double value)
    {
        if (double.IsNaN(value))
        {
            return "NaN";
        }

        if (double.IsInfinity(value))
        {
            return value > 0 ? "Infinity" : "(-Infinity)";
        }

        string text = value.ToString("R", CultureInfo.InvariantCulture);
        return value < 0 ? $"({text})" : text;
    }

    /// <summary>
    /// Recursively emits a node, fully parenthesized so that JavaScript precedence never matters.
    /// </summary>
    private static void EmitNode(StringBuilder builder, ExpressionNode node, string parameterName, IReadOnlyDictionary<string, double> variables, string? secondParameterName)
    {
        switch (node)
        {
            case NumberNode number:
                builder.Append(FormatNumber(number.Value));
                break;

            case VariableNode variable:
                if (string.Equals(variable.Name, parameterName, StringComparison.Ordinal))
                {
                    builder.Append('x');
                }
                else if (secondParameterName is not null && string.Equals(variable.Name, secondParameterName, StringComparison.Ordinal))
                {
                    builder.Append('y');
                }
                else if (MathFunctions.Constants.TryGetValue(variable.Name, out double constant)
                         || variables.TryGetValue(variable.Name, out constant))
                {
                    builder.Append(FormatNumber(constant));
                }
                else
                {
                    throw new ExpressionException(ExpressionErrorCode.UnknownVariable, variable.Position, variable.Name);
                }

                break;

            case UnaryNode unary:
                builder.Append(unary.Operator switch
                {
                    UnaryOperator.Negate => "(-",
                    UnaryOperator.Factorial => "R.fact(",
                    UnaryOperator.BitwiseNot => "R.bnot(",
                    _ => throw new ArgumentOutOfRangeException(nameof(node)),
                });
                EmitNode(builder, unary.Operand, parameterName, variables, secondParameterName);
                builder.Append(')');
                break;

            case BinaryNode binary:
                EmitBinary(builder, binary, parameterName, variables, secondParameterName);
                break;

            case FunctionCallNode call:
                if (!MathFunctions.Functions.ContainsKey(call.Name))
                {
                    throw new ExpressionException(ExpressionErrorCode.UnknownFunction, call.Position, call.Name);
                }

                builder.Append("R.f.").Append(call.Name).Append('(');
                for (int i = 0; i < call.Arguments.Count; i++)
                {
                    if (i > 0)
                    {
                        builder.Append(", ");
                    }

                    EmitNode(builder, call.Arguments[i], parameterName, variables, secondParameterName);
                }

                builder.Append(')');
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(node), node.GetType().Name, null);
        }
    }

    /// <summary>
    /// Emits a binary operation, either as an infix JavaScript operator or as a runtime call.
    /// </summary>
    private static void EmitBinary(StringBuilder builder, BinaryNode binary, string parameterName, IReadOnlyDictionary<string, double> variables, string? secondParameterName)
    {
        string? infix = binary.Operator switch
        {
            BinaryOperator.Add => " + ",
            BinaryOperator.Subtract => " - ",
            BinaryOperator.Multiply => " * ",
            BinaryOperator.Divide => " / ",
            BinaryOperator.Modulo => " % ",
            _ => null,
        };

        if (infix is not null)
        {
            builder.Append('(');
            EmitNode(builder, binary.Left, parameterName, variables, secondParameterName);
            builder.Append(infix);
            EmitNode(builder, binary.Right, parameterName, variables, secondParameterName);
            builder.Append(')');
            return;
        }

        string function = binary.Operator switch
        {
            BinaryOperator.Power => "Math.pow",
            BinaryOperator.BitwiseAnd => "R.band",
            BinaryOperator.BitwiseOr => "R.bor",
            BinaryOperator.BitwiseXor => "R.bxor",
            BinaryOperator.ShiftLeft => "R.shl",
            BinaryOperator.ShiftRight => "R.shr",
            _ => throw new ArgumentOutOfRangeException(nameof(binary), binary.Operator, null),
        };

        builder.Append(function).Append('(');
        EmitNode(builder, binary.Left, parameterName, variables, secondParameterName);
        builder.Append(", ");
        EmitNode(builder, binary.Right, parameterName, variables, secondParameterName);
        builder.Append(')');
    }
}
