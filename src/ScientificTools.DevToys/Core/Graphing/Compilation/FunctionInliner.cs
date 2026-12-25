using ScientificTools.Core.Evaluation;
using ScientificTools.Core.Parsing;
using ScientificTools.Utils.Constants;
using ScientificTools.Utils.Exceptions;

namespace ScientificTools.Core.Graphing.Compilation;

/// <summary>
/// A function typed in one curve slot, callable from the other ones.
/// </summary>
/// <param name="ParameterName">The free variable of the function.</param>
/// <param name="Body">The expression of the function.</param>
internal sealed record PlotFunctionBody(string ParameterName, ExpressionNode Body);

/// <summary>
/// Replaces the calls to other curves by their expression: with <c>f(x) = x^2</c>, <c>f(x + 1) - 2</c> becomes
/// <c>(x + 1)^2 - 2</c>. The compilers then only have built-in functions to deal with.
/// </summary>
internal sealed class FunctionInliner
{
    private readonly IReadOnlyDictionary<string, PlotFunctionBody> _functions;
    private readonly Stack<string> _callStack = new();
    private int _nodeCount;

    private FunctionInliner(IReadOnlyDictionary<string, PlotFunctionBody> functions, string ownName)
    {
        _functions = functions;
        _callStack.Push(ownName);
    }

    /// <summary>
    /// Inlines every call to one of the given functions.
    /// </summary>
    /// <param name="node">The expression of a curve.</param>
    /// <param name="functions">The callable functions, by name.</param>
    /// <param name="ownName">The name of the curve, which cannot be defined in terms of itself.</param>
    /// <exception cref="ExpressionException">A definition is circular, too large, or called with the wrong number of arguments.</exception>
    public static ExpressionNode Inline(ExpressionNode node, IReadOnlyDictionary<string, PlotFunctionBody> functions, string ownName)
        => functions.Count == 0 ? node : new FunctionInliner(functions, ownName).Visit(node, parameterName: null, argument: null);

    /// <summary>
    /// Copies a node, replacing the parameter of the function being inlined by its argument.
    /// </summary>
    private ExpressionNode Visit(ExpressionNode node, string? parameterName, ExpressionNode? argument)
    {
        // Nested calls grow exponentially: f(x) = x + x, g(x) = f(f(x)), h(x) = g(g(g(x)))...
        if (++_nodeCount > AppConstants.MaxInlinedNodes)
        {
            throw new ExpressionException(ExpressionErrorCode.DefinitionTooLarge);
        }

        switch (node)
        {
            case VariableNode variable when argument is not null && string.Equals(variable.Name, parameterName, StringComparison.Ordinal):
                // Already inlined; visited again so that its size counts every time it is repeated.
                return Visit(argument, parameterName: null, argument: null);

            case UnaryNode unary:
                return unary with { Operand = Visit(unary.Operand, parameterName, argument) };

            case BinaryNode binary:
                return binary with
                {
                    Left = Visit(binary.Left, parameterName, argument),
                    Right = Visit(binary.Right, parameterName, argument),
                };

            case FunctionCallNode call:
                ExpressionNode[] arguments = call.Arguments.Select(a => Visit(a, parameterName, argument)).ToArray();
                return MathFunctions.Functions.ContainsKey(call.Name) || !_functions.TryGetValue(call.Name, out PlotFunctionBody? function)
                    ? call with { Arguments = arguments }
                    : InlineCall(call, function, arguments);

            default:
                return node;
        }
    }

    /// <summary>
    /// Returns the body of a called function, applied to its argument.
    /// </summary>
    private ExpressionNode InlineCall(FunctionCallNode call, PlotFunctionBody function, ExpressionNode[] arguments)
    {
        if (arguments.Length != 1)
        {
            throw new ExpressionException(ExpressionErrorCode.WrongArgumentCount, call.Position, call.Name);
        }

        if (_callStack.Contains(call.Name))
        {
            throw new ExpressionException(ExpressionErrorCode.CircularDefinition, call.Position, call.Name);
        }

        _callStack.Push(call.Name);
        ExpressionNode body = Visit(function.Body, function.ParameterName, arguments[0]);
        _callStack.Pop();
        return body;
    }
}
