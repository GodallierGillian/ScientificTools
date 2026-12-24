using System.Globalization;
using ScientificTools.Utils.Exceptions;

namespace ScientificTools.Core.Parsing;

/// <summary>
/// Splits an expression into tokens.
/// </summary>
internal static class Lexer
{
    /// <summary>
    /// Tokenizes the given input. The returned list always ends with a <see cref="TokenType.End"/> token.
    /// </summary>
    /// <param name="input">The expression to tokenize.</param>
    /// <exception cref="ExpressionException">An unknown character or a malformed number is found.</exception>
    public static IReadOnlyList<Token> Tokenize(string input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var tokens = new List<Token>();
        int i = 0;
        while (i < input.Length)
        {
            char c = input[i];

            if (char.IsWhiteSpace(c))
            {
                i++;
                continue;
            }

            if (char.IsAsciiDigit(c) || (c == '.' && i + 1 < input.Length && char.IsAsciiDigit(input[i + 1])))
            {
                tokens.Add(ReadNumber(input, ref i));
                continue;
            }

            if (IsIdentifierStart(c))
            {
                int start = i;
                while (i < input.Length && IsIdentifierPart(input[i]))
                {
                    i++;
                }

                tokens.Add(new Token(TokenType.Identifier, input[start..i], start));
                continue;
            }

            // The square key of French keyboards, and its cube.
            if (c is '²' or '³')
            {
                tokens.Add(new Token(TokenType.Caret, "^", i));
                tokens.Add(new Token(TokenType.Number, c.ToString(), i, c == '²' ? 2 : 3));
                i++;
                continue;
            }

            tokens.Add(ReadOperator(input, ref i));
        }

        tokens.Add(new Token(TokenType.End, string.Empty, input.Length));
        return tokens;
    }

    /// <summary>
    /// Gets whether the character can start an identifier (letters, '_', and Greek letters such as π or φ).
    /// </summary>
    private static bool IsIdentifierStart(char c) => char.IsLetter(c) || c == '_';

    /// <summary>
    /// Gets whether the character can continue an identifier.
    /// </summary>
    private static bool IsIdentifierPart(char c) => char.IsLetterOrDigit(c) || c == '_';

    /// <summary>
    /// Reads an operator or punctuation token.
    /// </summary>
    private static Token ReadOperator(string input, ref int i)
    {
        int start = i;
        char c = input[i];
        char next = i + 1 < input.Length ? input[i + 1] : '\0';

        (TokenType type, int length) = c switch
        {
            '+' => (TokenType.Plus, 1),
            '-' or '−' => (TokenType.Minus, 1),
            '*' when next == '*' => (TokenType.Caret, 2),
            '*' or '×' or '·' => (TokenType.Star, 1),
            '/' or '÷' => (TokenType.Slash, 1),
            '%' => (TokenType.Percent, 1),
            '^' => (TokenType.Caret, 1),
            '!' => (TokenType.Bang, 1),
            '(' => (TokenType.LeftParen, 1),
            ')' => (TokenType.RightParen, 1),
            ',' or ';' => (TokenType.Comma, 1),
            '&' => (TokenType.Ampersand, 1),
            '|' => (TokenType.Pipe, 1),
            '~' => (TokenType.Tilde, 1),
            '<' when next == '<' => (TokenType.ShiftLeft, 2),
            '>' when next == '>' => (TokenType.ShiftRight, 2),
            '=' => (TokenType.Equals, 1),
            _ => throw new ExpressionException(ExpressionErrorCode.UnexpectedCharacter, start, c.ToString()),
        };

        i += length;
        return new Token(type, input.Substring(start, length), start);
    }

    /// <summary>
    /// Reads a numeric literal: <c>42</c>, <c>3.14</c>, <c>.5</c>, <c>1e-3</c>, <c>1_000</c>,
    /// <c>0xFF</c>, <c>0b1010</c> or <c>0o17</c>.
    /// </summary>
    private static Token ReadNumber(string input, ref int i)
    {
        int start = i;

        // Prefixed integer literals (hexadecimal, binary, octal).
        if (input[i] == '0' && i + 1 < input.Length && "xXbBoO".Contains(input[i + 1]))
        {
            int radix = char.ToLowerInvariant(input[i + 1]) switch { 'x' => 16, 'b' => 2, _ => 8 };
            i += 2;
            int digitsStart = i;
            while (i < input.Length && (char.IsAsciiLetterOrDigit(input[i]) || input[i] == '_'))
            {
                i++;
            }

            string digits = input[digitsStart..i].Replace("_", string.Empty, StringComparison.Ordinal);
            if (digits.Length == 0 || !TryParseRadix(digits, radix, out double radixValue))
            {
                throw new ExpressionException(ExpressionErrorCode.InvalidNumber, start, input[start..i]);
            }

            return new Token(TokenType.Number, input[start..i], start, radixValue);
        }

        // Decimal literal: digits, optional fraction, optional exponent.
        while (i < input.Length && (char.IsAsciiDigit(input[i]) || input[i] == '_'))
        {
            i++;
        }

        if (i < input.Length && input[i] == '.')
        {
            i++;
            while (i < input.Length && (char.IsAsciiDigit(input[i]) || input[i] == '_'))
            {
                i++;
            }
        }

        // The exponent is only consumed when followed by digits, so that "2e" means 2 * e.
        if (i < input.Length && (input[i] == 'e' || input[i] == 'E'))
        {
            int j = i + 1;
            if (j < input.Length && (input[j] == '+' || input[j] == '-'))
            {
                j++;
            }

            if (j < input.Length && char.IsAsciiDigit(input[j]))
            {
                i = j;
                while (i < input.Length && char.IsAsciiDigit(input[i]))
                {
                    i++;
                }
            }
        }

        string text = input[start..i];
        string cleaned = text.Replace("_", string.Empty, StringComparison.Ordinal);
        if (cleaned.EndsWith('.') && cleaned.Count(ch => ch == '.') == 1)
        {
            cleaned += "0";
        }

        if (!double.TryParse(cleaned, NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
        {
            throw new ExpressionException(ExpressionErrorCode.InvalidNumber, start, text);
        }

        return new Token(TokenType.Number, text, start, value);
    }

    /// <summary>
    /// Parses an unsigned integer written in base 2, 8 or 16 (up to 64 bits).
    /// </summary>
    private static bool TryParseRadix(string digits, int radix, out double value)
    {
        value = 0;
        ulong result = 0;
        foreach (char ch in digits)
        {
            int digit = ch switch
            {
                >= '0' and <= '9' => ch - '0',
                >= 'a' and <= 'f' => ch - 'a' + 10,
                >= 'A' and <= 'F' => ch - 'A' + 10,
                _ => int.MaxValue,
            };

            if (digit >= radix)
            {
                return false;
            }

            if (result > (ulong.MaxValue - (ulong)digit) / (ulong)radix)
            {
                return false; // More than 64 bits.
            }

            result = (result * (ulong)radix) + (ulong)digit;
        }

        value = result;
        return true;
    }
}
