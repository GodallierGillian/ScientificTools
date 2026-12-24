namespace ScientificTools.Core.Parsing;

/// <summary>
/// Kinds of lexical tokens recognized in an expression.
/// </summary>
internal enum TokenType
{
    /// <summary>A numeric literal (decimal, hexadecimal, binary or octal).</summary>
    Number,

    /// <summary>A name: variable, constant, function or keyword (<c>xor</c>).</summary>
    Identifier,

    /// <summary><c>+</c></summary>
    Plus,

    /// <summary><c>-</c></summary>
    Minus,

    /// <summary><c>*</c> or <c>×</c></summary>
    Star,

    /// <summary><c>/</c> or <c>÷</c></summary>
    Slash,

    /// <summary><c>%</c> (modulo)</summary>
    Percent,

    /// <summary><c>^</c> or <c>**</c> (power)</summary>
    Caret,

    /// <summary><c>!</c> (factorial)</summary>
    Bang,

    /// <summary><c>(</c></summary>
    LeftParen,

    /// <summary><c>)</c></summary>
    RightParen,

    /// <summary><c>,</c> or <c>;</c> (argument separator)</summary>
    Comma,

    /// <summary><c>&amp;</c> (bitwise and)</summary>
    Ampersand,

    /// <summary><c>|</c> (bitwise or)</summary>
    Pipe,

    /// <summary><c>~</c> (bitwise not)</summary>
    Tilde,

    /// <summary><c>&lt;&lt;</c></summary>
    ShiftLeft,

    /// <summary><c>&gt;&gt;</c></summary>
    ShiftRight,

    /// <summary><c>=</c> (assignment / definition)</summary>
    Equals,

    /// <summary>End of input.</summary>
    End,
}
