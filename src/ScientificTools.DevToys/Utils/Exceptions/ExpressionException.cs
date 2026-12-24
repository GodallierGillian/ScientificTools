namespace ScientificTools.Utils.Exceptions;

/// <summary>
/// Raised when an expression cannot be parsed or evaluated.
/// The UI turns <see cref="Code"/> and <see cref="Detail"/> into a localized message.
/// </summary>
internal sealed class ExpressionException : ExtensionException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ExpressionException"/> class.
    /// </summary>
    /// <param name="code">The reason of the failure.</param>
    /// <param name="position">The zero-based position in the input, or -1 when unknown.</param>
    /// <param name="detail">An optional detail (offending token, name...), inserted in the localized message.</param>
    public ExpressionException(ExpressionErrorCode code, int position = -1, string? detail = null)
        : base(BuildMessage(code, position, detail))
    {
        Code = code;
        Position = position;
        Detail = detail;
    }

    /// <summary>
    /// Gets the reason of the failure.
    /// </summary>
    public ExpressionErrorCode Code { get; }

    /// <summary>
    /// Gets the zero-based position of the error in the input, or -1 when unknown.
    /// </summary>
    public int Position { get; }

    /// <summary>
    /// Gets the optional detail of the error (offending token, name...).
    /// </summary>
    public string? Detail { get; }

    /// <summary>
    /// Builds the non-localized message used for logs and debugging.
    /// </summary>
    private static string BuildMessage(ExpressionErrorCode code, int position, string? detail)
    {
        string message = code.ToString();
        if (!string.IsNullOrEmpty(detail))
        {
            message += $" '{detail}'";
        }

        if (position >= 0)
        {
            message += $" at position {position + 1}";
        }

        return message;
    }
}
