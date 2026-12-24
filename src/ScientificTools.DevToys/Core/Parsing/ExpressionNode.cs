namespace ScientificTools.Core.Parsing;

/// <summary>
/// Base class of the abstract syntax tree of an expression.
/// </summary>
internal abstract record ExpressionNode;

/// <summary>
/// A numeric literal.
/// </summary>
/// <param name="Value">The value of the literal.</param>
internal sealed record NumberNode(double Value) : ExpressionNode;

/// <summary>
/// A reference to a variable or a constant.
/// </summary>
/// <param name="Name">The name of the variable.</param>
/// <param name="Position">The zero-based position in the source, for error reporting.</param>
internal sealed record VariableNode(string Name, int Position) : ExpressionNode;

/// <summary>
/// A unary (prefix or postfix) operation.
/// </summary>
/// <param name="Operator">The operator.</param>
/// <param name="Operand">The operand.</param>
internal sealed record UnaryNode(UnaryOperator Operator, ExpressionNode Operand) : ExpressionNode;

/// <summary>
/// A binary operation.
/// </summary>
/// <param name="Operator">The operator.</param>
/// <param name="Left">The left operand.</param>
/// <param name="Right">The right operand.</param>
internal sealed record BinaryNode(BinaryOperator Operator, ExpressionNode Left, ExpressionNode Right) : ExpressionNode;

/// <summary>
/// A call to a built-in function.
/// </summary>
/// <param name="Name">The function name.</param>
/// <param name="Arguments">The arguments.</param>
/// <param name="Position">The zero-based position in the source, for error reporting.</param>
internal sealed record FunctionCallNode(string Name, IReadOnlyList<ExpressionNode> Arguments, int Position) : ExpressionNode;

/// <summary>
/// Unary operators.
/// </summary>
internal enum UnaryOperator
{
    /// <summary>Arithmetic negation (<c>-x</c>).</summary>
    Negate,

    /// <summary>Bitwise complement (<c>~x</c>).</summary>
    BitwiseNot,

    /// <summary>Factorial (<c>x!</c>).</summary>
    Factorial,
}

/// <summary>
/// Binary operators.
/// </summary>
internal enum BinaryOperator
{
    /// <summary><c>+</c></summary>
    Add,

    /// <summary><c>-</c></summary>
    Subtract,

    /// <summary><c>*</c></summary>
    Multiply,

    /// <summary><c>/</c></summary>
    Divide,

    /// <summary><c>%</c> (remainder, sign of the dividend)</summary>
    Modulo,

    /// <summary><c>^</c></summary>
    Power,

    /// <summary><c>&amp;</c></summary>
    BitwiseAnd,

    /// <summary><c>|</c></summary>
    BitwiseOr,

    /// <summary><c>xor</c></summary>
    BitwiseXor,

    /// <summary><c>&lt;&lt;</c></summary>
    ShiftLeft,

    /// <summary><c>&gt;&gt;</c> (arithmetic)</summary>
    ShiftRight,
}
