namespace ScientificTools.UI.ScientificCalculator.Keypad;

/// <summary>
/// What a key does: insert a text, run a command of <c>Assets/Web/keypad.js</c> or open a menu.
/// </summary>
/// <param name="Label">The text displayed on the key, above it for a secondary action, or in the menu.</param>
/// <param name="Insert">The text inserted at the caret, or <see langword="null"/>.</param>
/// <param name="Command">The command to run, or <see langword="null"/>.</param>
/// <param name="IsBinary">Whether the text continues the previous result when the expression is empty: <c>+</c> gives <c>ans + </c>.</param>
/// <param name="Menu">The choices of a menu key, or <see langword="null"/>.</param>
internal sealed record KeyAction(
    string Label,
    string? Insert = null,
    string? Command = null,
    bool IsBinary = false,
    IReadOnlyList<KeyAction>? Menu = null);

/// <summary>
/// A key of the keypad.
/// </summary>
/// <param name="Main">The normal action.</param>
/// <param name="Look">The CSS class giving the color of the key.</param>
/// <param name="Shift">The action after the SHIFT, 2nd or Inv key, if any.</param>
/// <param name="Letter">The variable inserted after the ALPHA key, if any.</param>
/// <param name="Name">The accessible name, when the label is a symbol.</param>
internal sealed record KeypadKey(KeyAction Main, string Look, KeyAction? Shift = null, string? Letter = null, string? Name = null);

/// <summary>
/// A keypad: rows of keys, each row filling the whole width. <see langword="null"/> stands for an empty place.
/// </summary>
/// <param name="CssClass">The CSS class of the calculator body.</param>
/// <param name="Brand">The name written on the body, or <see langword="null"/>.</param>
/// <param name="Rows">The rows, from top to bottom.</param>
/// <param name="PadRows">
/// The rows sharing their right end with the directional pad (empty when there is none). They come before <paramref name="Rows"/>.
/// </param>
internal sealed record KeypadLayout(
    string CssClass,
    string? Brand,
    IReadOnlyList<IReadOnlyList<KeypadKey>> Rows,
    IReadOnlyList<IReadOnlyList<KeypadKey>> PadRows);
