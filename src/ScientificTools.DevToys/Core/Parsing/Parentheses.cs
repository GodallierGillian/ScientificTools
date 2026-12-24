using ScientificTools.Utils.Exceptions;

namespace ScientificTools.Core.Parsing;

/// <summary>
/// Tolerance for expressions being typed, whose parentheses are not all closed or filled yet.
/// </summary>
internal static class Parentheses
{
    /// <summary>
    /// Adds the closing parentheses missing at the end of an expression: <c>sin(90</c> gives <c>sin(90)</c>.
    /// </summary>
    /// <param name="text">The typed expression.</param>
    public static string Close(string text)
    {
        int open = 0;
        foreach (char c in text)
        {
            open += c switch { '(' => 1, ')' => -1, _ => 0 };
        }

        return open > 0 ? text + new string(')', open) : text;
    }

    /// <summary>
    /// Gets whether an invalid expression only lacks its end, ignoring the closing parentheses added automatically:
    /// <c>2 +</c>, <c>sin()</c> or <c>max(1, )</c>.
    /// </summary>
    /// <param name="text">The typed expression.</param>
    public static bool IsUnfinished(string text)
    {
        try
        {
            Parser.ParseStatement(text.TrimEnd(' ', ')'));
            return false;
        }
        catch (ExpressionException ex)
        {
            return ex.Code == ExpressionErrorCode.UnexpectedEnd;
        }
    }
}
