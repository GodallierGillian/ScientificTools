namespace ScientificTools.Utils.Exceptions;

/// <summary>
/// Base class of every business exception raised by the extension.
/// </summary>
public class ExtensionException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ExtensionException"/> class.
    /// </summary>
    /// <param name="message">Message describing the error.</param>
    public ExtensionException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ExtensionException"/> class.
    /// </summary>
    /// <param name="message">Message describing the error.</param>
    /// <param name="innerException">The exception that caused this one.</param>
    public ExtensionException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
