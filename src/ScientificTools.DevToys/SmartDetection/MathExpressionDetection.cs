using System.Text.RegularExpressions;
using ScientificTools.Core;
using ScientificTools.Core.Parsing;
using ScientificTools.Utils.Constants;

namespace ScientificTools.SmartDetection;

/// <summary>
/// Decides whether a text, typically taken from the clipboard, is a math expression worth opening in the calculator.
/// </summary>
/// <remarks>
/// The detection is deliberately conservative, since a false positive steals the clipboard from other tools:
/// the text must fit on one line, contain an operator or a function call (a lone number is not an expression),
/// not look like a date or a phone number, and evaluate without error in a fresh session.
/// </remarks>
internal static partial class MathExpressionDetection
{
    /// <summary>
    /// Tries to detect a math expression.
    /// </summary>
    /// <param name="text">The candidate text.</param>
    /// <param name="expression">The trimmed expression when the detection succeeds; otherwise <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if <paramref name="text"/> is a math expression.</returns>
    public static bool TryDetect(string? text, out string? expression)
    {
        expression = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        string candidate = text.Trim();
        if (candidate.Length > AppConstants.MaxDetectedExpressionLength
            || candidate.Contains('\n')
            || candidate.Contains('\r')
            || DateOrPhoneNumberRegex().IsMatch(candidate))
        {
            return false;
        }

        try
        {
            IReadOnlyList<Token> tokens = Lexer.Tokenize(candidate);
            if (!HasOperation(tokens))
            {
                return false;
            }

            // A fresh session: no user variable, so plain words and unknown names fail to evaluate.
            new CalculatorService().Evaluate(candidate, commit: false);
        }
        catch (Exception)
        {
            // Detection must never throw: any lexing, parsing or evaluation error means "not an expression".
            return false;
        }

        expression = candidate;
        return true;
    }

    /// <summary>
    /// Tells whether the tokens contain an actual operation: a binary or postfix operator, a bitwise not,
    /// or a function call. A leading sign alone (<c>-5</c>) does not count.
    /// </summary>
    private static bool HasOperation(IReadOnlyList<Token> tokens)
    {
        for (int i = 0; i < tokens.Count; i++)
        {
            switch (tokens[i].Type)
            {
                case TokenType.Plus or TokenType.Minus when i > 0:
                case TokenType.Star or TokenType.Slash or TokenType.Percent or TokenType.Caret or TokenType.Bang:
                case TokenType.Ampersand or TokenType.Pipe or TokenType.Tilde:
                case TokenType.ShiftLeft or TokenType.ShiftRight:
                    return true;
                case TokenType.Identifier when i + 1 < tokens.Count && tokens[i + 1].Type == TokenType.LeftParen:
                    return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Matches texts such as <c>2026-12-18</c>, <c>18/12/2026</c> or <c>06-12-34-56-78</c>:
    /// groups of digits joined by at least two identical separators.
    /// </summary>
    [GeneratedRegex(@"^\d+(?<sep>[-/.])\d+(\k<sep>\d+)+$")]
    private static partial Regex DateOrPhoneNumberRegex();
}
