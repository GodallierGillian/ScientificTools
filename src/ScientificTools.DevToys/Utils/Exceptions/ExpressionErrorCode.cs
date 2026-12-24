namespace ScientificTools.Utils.Exceptions;

/// <summary>
/// Identifies why an expression could not be parsed or evaluated.
/// Each code maps to a localized message named <c>Error_&lt;Code&gt;</c> in the resources.
/// </summary>
internal enum ExpressionErrorCode
{
    /// <summary>The expression is empty.</summary>
    EmptyExpression,

    /// <summary>A character is not part of the grammar.</summary>
    UnexpectedCharacter,

    /// <summary>A token appears where it is not allowed.</summary>
    UnexpectedToken,

    /// <summary>The expression ends prematurely.</summary>
    UnexpectedEnd,

    /// <summary>A '(' has no matching ')'.</summary>
    MissingClosingParenthesis,

    /// <summary>A numeric literal is malformed.</summary>
    InvalidNumber,

    /// <summary>A variable is not defined.</summary>
    UnknownVariable,

    /// <summary>A function is not defined.</summary>
    UnknownFunction,

    /// <summary>A function received the wrong number of arguments.</summary>
    WrongArgumentCount,

    /// <summary>A constant, function or keyword name cannot be assigned.</summary>
    ReservedName,

    /// <summary>Bitwise operators only accept 64-bit integers.</summary>
    BitwiseRequiresIntegers,

    /// <summary>A shift count is outside [0, 63].</summary>
    InvalidShiftCount,

    /// <summary>Function definitions are only accepted by the plotter.</summary>
    FunctionDefinitionNotAllowed,

    /// <summary>Equations are only accepted by the plotter.</summary>
    EquationNotAllowed,

    /// <summary>A curve is defined in terms of itself.</summary>
    CircularDefinition,

    /// <summary>A curve calls too many nested functions.</summary>
    DefinitionTooLarge,
}
