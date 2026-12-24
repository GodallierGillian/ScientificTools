using System.Globalization;
using ScientificTools.Resources;

namespace ScientificTools.Utils.Exceptions;

/// <summary>
/// Turns exceptions into localized, user-friendly messages.
/// </summary>
internal static class ErrorMessageFormatter
{
    /// <summary>
    /// Returns the localized message of an exception, in the current UI culture.
    /// </summary>
    /// <param name="exception">The exception to describe.</param>
    public static string Format(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        if (exception is ExpressionException expression)
        {
            string? template = Strings.ResourceManager.GetString("Error_" + expression.Code, CultureInfo.CurrentUICulture);
            if (template is not null)
            {
                // {0}: detail (token, name...), {1}: one-based position.
                return string.Format(CultureInfo.CurrentCulture, template, expression.Detail ?? string.Empty, expression.Position + 1);
            }
        }

        return string.Format(CultureInfo.CurrentCulture, Strings.Error_Unexpected, exception.Message);
    }
}
