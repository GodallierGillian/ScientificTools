using ScientificTools.Core.Parsing;
using ScientificTools.Utils.Exceptions;

namespace ScientificTools.Core.Evaluation;

/// <summary>
/// Compiles an expression tree into a fast delegate.
/// Names and argument counts are validated once, at compile time.
/// </summary>
internal static class ExpressionCompiler
{
    /// <summary>
    /// Compiles an expression into a function of its free variable.
    /// </summary>
    /// <param name="node">The expression tree.</param>
    /// <param name="context">The angle unit, variables and free variable name.</param>
    /// <returns>A delegate evaluating the expression for a given value of the free variable.</returns>
    /// <exception cref="ExpressionException">A variable or function is unknown, or an argument count is wrong.</exception>
    public static Func<double, double> Compile(ExpressionNode node, EvaluationContext context)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentNullException.ThrowIfNull(context);
        Func<double, double, double> function = CompileNode(node, context);
        return x => function(x, 0);
    }

    /// <summary>
    /// Compiles an expression into a function of its two free variables.
    /// </summary>
    /// <param name="node">The expression tree.</param>
    /// <param name="context">The angle unit, variables and names of both free variables.</param>
    /// <returns>A delegate evaluating the expression for given values of the free variables.</returns>
    /// <exception cref="ExpressionException">A variable or function is unknown, or an argument count is wrong.</exception>
    public static Func<double, double, double> CompileWithTwoVariables(ExpressionNode node, EvaluationContext context)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentNullException.ThrowIfNull(context);
        return CompileNode(node, context);
    }

    /// <summary>
    /// Evaluates an expression without free variable.
    /// </summary>
    /// <param name="node">The expression tree.</param>
    /// <param name="context">The angle unit and variables.</param>
    /// <exception cref="ExpressionException">The expression cannot be evaluated.</exception>
    public static double Evaluate(ExpressionNode node, EvaluationContext context)
        => Compile(node, context)(0);

    /// <summary>
    /// Recursively compiles a node.
    /// </summary>
    private static Func<double, double, double> CompileNode(ExpressionNode node, EvaluationContext context)
    {
        switch (node)
        {
            case NumberNode number:
            {
                double value = number.Value;
                return (_, _) => value;
            }

            case VariableNode variable:
                return CompileVariable(variable, context);

            case UnaryNode unary:
                return CompileUnary(unary, context);

            case BinaryNode binary:
                return CompileBinary(binary, context);

            case FunctionCallNode call:
                return CompileCall(call, context);

            default:
                throw new ArgumentOutOfRangeException(nameof(node), node.GetType().Name, null);
        }
    }

    /// <summary>
    /// Resolves a name: free variable first, then built-in constants, then user variables.
    /// </summary>
    private static Func<double, double, double> CompileVariable(VariableNode variable, EvaluationContext context)
    {
        if (context.ParameterName is not null && string.Equals(variable.Name, context.ParameterName, StringComparison.Ordinal))
        {
            return (x, _) => x;
        }

        if (context.SecondParameterName is not null && string.Equals(variable.Name, context.SecondParameterName, StringComparison.Ordinal))
        {
            return (_, y) => y;
        }

        if (MathFunctions.Constants.TryGetValue(variable.Name, out double constant)
            || context.Variables.TryGetValue(variable.Name, out constant))
        {
            return (_, _) => constant;
        }

        if (MathFunctions.Functions.ContainsKey(variable.Name))
        {
            // "sin" without parentheses.
            throw new ExpressionException(ExpressionErrorCode.UnexpectedEnd, variable.Position + variable.Name.Length);
        }

        throw new ExpressionException(ExpressionErrorCode.UnknownVariable, variable.Position, variable.Name);
    }

    /// <summary>
    /// Compiles a unary operation.
    /// </summary>
    private static Func<double, double, double> CompileUnary(UnaryNode unary, EvaluationContext context)
    {
        Func<double, double, double> operand = CompileNode(unary.Operand, context);
        bool strict = context.Strict;
        return unary.Operator switch
        {
            UnaryOperator.Negate => (x, y) => -operand(x, y),
            UnaryOperator.Factorial => (x, y) => MathFunctions.Factorial(operand(x, y)),
            UnaryOperator.BitwiseNot => (x, y) =>
            {
                long? value = MathFunctions.ToInt64(operand(x, y), strict);
                return value is null ? double.NaN : ~value.Value;
            },
            _ => throw new ArgumentOutOfRangeException(nameof(unary), unary.Operator, null),
        };
    }

    /// <summary>
    /// Compiles a binary operation.
    /// </summary>
    private static Func<double, double, double> CompileBinary(BinaryNode binary, EvaluationContext context)
    {
        Func<double, double, double> left = CompileNode(binary.Left, context);
        Func<double, double, double> right = CompileNode(binary.Right, context);
        bool strict = context.Strict;
        BinaryOperator op = binary.Operator;

        return op switch
        {
            BinaryOperator.Add => (x, y) => left(x, y) + right(x, y),
            BinaryOperator.Subtract => (x, y) => left(x, y) - right(x, y),
            BinaryOperator.Multiply => (x, y) => left(x, y) * right(x, y),
            BinaryOperator.Divide => (x, y) => left(x, y) / right(x, y),
            BinaryOperator.Modulo => (x, y) => left(x, y) % right(x, y),
            BinaryOperator.Power => (x, y) => Math.Pow(left(x, y), right(x, y)),
            BinaryOperator.BitwiseAnd
                or BinaryOperator.BitwiseOr
                or BinaryOperator.BitwiseXor
                or BinaryOperator.ShiftLeft
                or BinaryOperator.ShiftRight => (x, y) => MathFunctions.Bitwise(op, left(x, y), right(x, y), strict),
            _ => throw new ArgumentOutOfRangeException(nameof(binary), op, null),
        };
    }

    /// <summary>
    /// Compiles a call to a built-in function, checking its arity.
    /// </summary>
    private static Func<double, double, double> CompileCall(FunctionCallNode call, EvaluationContext context)
    {
        if (!MathFunctions.Functions.TryGetValue(call.Name, out BuiltInFunction? function))
        {
            throw new ExpressionException(ExpressionErrorCode.UnknownFunction, call.Position, call.Name);
        }

        int count = call.Arguments.Count;
        if (count < function.MinArguments || count > function.MaxArguments)
        {
            throw new ExpressionException(ExpressionErrorCode.WrongArgumentCount, call.Position, call.Name);
        }

        Func<double, double, double>[] arguments = call.Arguments.Select(a => CompileNode(a, context)).ToArray();
        Func<double[], Models.Calculation.AngleUnit, double> invoke = function.Invoke;
        Models.Calculation.AngleUnit unit = context.AngleUnit;

        if (arguments.Length == 1)
        {
            Func<double, double, double> single = arguments[0];
            return (x, y) => invoke([single(x, y)], unit);
        }

        return (x, y) =>
        {
            double[] values = new double[arguments.Length];
            for (int i = 0; i < values.Length; i++)
            {
                values[i] = arguments[i](x, y);
            }

            return invoke(values, unit);
        };
    }
}
