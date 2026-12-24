using ScientificTools.Models.Units;

namespace ScientificTools.Utils.Exceptions;

/// <summary>Raised when a text cannot be interpreted as a number.</summary>
public sealed class InvalidQuantityException : ExtensionException
{
    /// <summary>Creates the exception for the given input.</summary>
    /// <param name="input">Text that could not be parsed.</param>
    /// <param name="message">Message intended for the user.</param>
    public InvalidQuantityException(string? input, string message)
        : base(message)
    {
        Input = input;
    }

    /// <summary>Text that could not be parsed.</summary>
    public string? Input { get; }
}

/// <summary>Raised when a unit symbol or name is unknown (or ambiguous).</summary>
public sealed class UnknownUnitException : ExtensionException
{
    /// <summary>Creates the exception for the given unit text.</summary>
    /// <param name="unitText">Unit as written by the user.</param>
    /// <param name="message">Message intended for the user.</param>
    public UnknownUnitException(string? unitText, string message)
        : base(message)
    {
        UnitText = unitText;
    }

    /// <summary>Unit as written by the user.</summary>
    public string? UnitText { get; }
}

/// <summary>Raised when converting between two units that do not belong to the same category (e.g. kg to MiB).</summary>
public sealed class IncompatibleUnitsException : ExtensionException
{
    /// <summary>Creates the exception for the given pair of units.</summary>
    /// <param name="from">Source unit.</param>
    /// <param name="to">Target unit.</param>
    /// <param name="message">Message intended for the user.</param>
    public IncompatibleUnitsException(UnitDefinition from, UnitDefinition to, string message)
        : base(message)
    {
        From = from;
        To = to;
    }

    /// <summary>Source unit.</summary>
    public UnitDefinition From { get; }

    /// <summary>Target unit.</summary>
    public UnitDefinition To { get; }
}
