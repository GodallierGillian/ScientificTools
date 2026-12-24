namespace ScientificTools.Core.Parsing;

/// <summary>
/// A lexical token.
/// </summary>
/// <param name="Type">The kind of token.</param>
/// <param name="Text">The source text of the token.</param>
/// <param name="Position">The zero-based position of the token in the input.</param>
/// <param name="NumberValue">The value of a <see cref="TokenType.Number"/> token; 0 otherwise.</param>
internal readonly record struct Token(TokenType Type, string Text, int Position, double NumberValue = 0);
