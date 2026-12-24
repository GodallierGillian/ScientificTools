using ScientificTools.Models;
using ScientificTools.Resources;

namespace ScientificTools.UI.Keypad;

/// <summary>
/// The keypads, one per <see cref="KeypadStyle"/>. The handheld layouts follow common habits
/// (second functions, letters, position of the digits) without reproducing any existing product.
/// </summary>
internal static class KeypadLayouts
{
    /// <summary>
    /// Gets the keypad of a style, with the names of the keys in the current language.
    /// </summary>
    /// <param name="style">The layout.</param>
    public static KeypadLayout Get(KeypadStyle style) => style switch
    {
        KeypadStyle.ShiftAlpha => BuildShiftAlpha(),
        KeypadStyle.SecondAlpha => BuildSecondAlpha(),
        _ => BuildStandard(),
    };

    // ---------------------------------------------------------------- Shared actions

    private static readonly KeyAction Pi = Text("π", "pi");
    private static readonly KeyAction Answer = Text("Ans", "ans");
    private static readonly KeyAction SquareRoot = Text("√", "sqrt(");
    private static readonly KeyAction CubeRoot = Text("∛", "cbrt(");
    private static readonly KeyAction Square = Operator("x²", "^2");
    private static readonly KeyAction Inverse = Operator("x⁻¹", "^-1");
    private static readonly KeyAction TenPower = Text("10ˣ", "10^");
    private static readonly KeyAction EPower = Text("eˣ", "e^");
    private static readonly KeyAction ArcSine = Text("sin⁻¹", "asin(");
    private static readonly KeyAction ArcCosine = Text("cos⁻¹", "acos(");
    private static readonly KeyAction ArcTangent = Text("tan⁻¹", "atan(");
    private static readonly KeyAction Plus = Operator("+", " + ");
    private static readonly KeyAction Minus = Operator("−", " - ");
    private static readonly KeyAction Times = Operator("×", " * ");
    private static readonly KeyAction DividedBy = Operator("÷", " / ");
    private static readonly KeyAction Negative = Text("(−)", "-");
    private static readonly KeyAction Fraction = new("F↔D", Command: "fraction");

    private static readonly KeyAction[] ConstantItems = [Pi, Text("e", "e"), Text("φ", "phi"), Text("τ", "tau"), Answer];

    private static readonly KeyAction[] HyperbolicItems =
    [
        Text("sinh", "sinh("), Text("cosh", "cosh("), Text("tanh", "tanh("),
        Text("sinh⁻¹", "asinh("), Text("cosh⁻¹", "acosh("), Text("tanh⁻¹", "atanh("),
    ];

    private static readonly KeyAction[] NumberItems =
    [
        Operator("x!", "!"), Text("abs", "abs("), CubeRoot, Text("round", "round("), Text("floor", "floor("), Text("ceil", "ceil("),
        Text("min", "min("), Text("max", "max("), Text("gcd", "gcd("), Text("lcm", "lcm("), Operator("mod", " % "), Text("log₂", "log2("),
    ];

    private static readonly KeyAction[] BaseItems =
    [
        Text("Hex", "0x"), Text("Bin", "0b"), Text("Oct", "0o"), Operator("and", " & "), Operator("or", " | "), Operator("xor", " xor "),
        Text("not", "~"), Operator("«", " << "), Operator("»", " >> "),
    ];

    private static readonly KeyAction[] AngleItems =
    [
        new("DEG", Command: "degrees"), new("RAD", Command: "radians"), Text("→ deg", "deg("), Text("→ rad", "rad("),
    ];

    private static KeyAction Text(string label, string insert) => new(label, insert);

    private static KeyAction Operator(string label, string insert) => new(label, insert, IsBinary: true);

    private static KeypadKey Digit(char digit, KeyAction? shift = null, string? letter = null)
        => new(Text(digit.ToString(), digit.ToString()), "digit", shift, letter);

    private static KeypadKey Command(string label, string command, string look, string? name = null, KeyAction? shift = null, string? letter = null)
        => new(new KeyAction(label, Command: command), look, shift, letter, name);

    private static KeypadKey Menu(string label, IReadOnlyList<KeyAction> items, string look, KeyAction? shift = null, string? letter = null)
        => new(new KeyAction(label, Menu: items), look, shift, letter);

    // ---------------------------------------------------------------- Standard

    /// <summary>Builds the wide keypad.</summary>
    private static KeypadLayout BuildStandard() => new(
        "standard",
        [
            [
                Command("Deg", "degrees", "function angle-degrees", Strings.AngleUnitDegrees),
                Command("Rad", "radians", "function angle-radians", Strings.AngleUnitRadians),
                new(Operator("x!", "!"), "function"),
                new(Text("(", "("), "function"),
                new(Text(")", ")"), "function"),
                // A percentage, as on every desk calculator; the remainder is in the programmer keys.
                new(Operator("%", "/100"), "function"),
                Command("AC", "clear", "function", Strings.ClearButton),
            ],
            [
                Command("Inv", "shift", "function shift-key", Strings.KeypadShiftName),
                new(Text("sin", "sin("), "function", ArcSine),
                new(Text("ln", "ln("), "function", EPower),
                Digit('7'), Digit('8'), Digit('9'),
                new(DividedBy, "function"),
            ],
            [
                new(Pi, "function"),
                new(Text("cos", "cos("), "function", ArcCosine),
                new(Text("log", "log("), "function", TenPower),
                Digit('4'), Digit('5'), Digit('6'),
                new(Times, "function"),
            ],
            [
                new(Text("e", "e"), "function"),
                new(Text("tan", "tan("), "function", ArcTangent),
                new(SquareRoot, "function", Square),
                Digit('1'), Digit('2'), Digit('3'),
                new(Minus, "function"),
            ],
            [
                new(Answer, "function"),
                Command("EXP", "exponent", "function", Strings.KeypadExponentName),
                new(Operator("xʸ", "^"), "function", Operator("ʸ√x", "^(1/")),
                Digit('0'),
                new(Text(".", "."), "digit"),
                Command("=", "evaluate", "equal", Strings.EvaluateButton),
                new(Plus, "function"),
            ],
        ],
        PadRows: []);

    // ---------------------------------------------------------------- SHIFT and ALPHA

    /// <summary>Builds the handheld keypad with SHIFT and ALPHA keys.</summary>
    private static KeypadLayout BuildShiftAlpha() => new(
        "handheld shift-layout",
        PadRows:
        [
            [
                Command("SHIFT", "shift", "shift-key"),
                Menu("MATH", NumberItems, "control"),
                Menu("CONST", ConstantItems, "control"),
                Menu("BASE", BaseItems, "control", new KeyAction("ANGLE", Menu: AngleItems)),
            ],
            [
                Command("ALPHA", "alpha", "alpha-key"),
                new(Square, "control", SquareRoot),
                new(Operator("^", "^"), "control", Operator("^(1/", "^(1/")),
                Command("EXIT", "exit", "control"),
            ],
        ],
        Rows:
        [
            [
                new(Text("x", "x"), "control", Letter: "A"),
                new(Text("log", "log("), "control", TenPower, "B"),
                new(Text("ln", "ln("), "control", EPower, "C"),
                new(Text("sin", "sin("), "control", ArcSine, "D"),
                new(Text("cos", "cos("), "control", ArcCosine, "E"),
                new(Text("tan", "tan("), "control", ArcTangent, "F"),
            ],
            [
                Menu("hyp", HyperbolicItems, "control", letter: "G"),
                new(Fraction, "control", Letter: "H"),
                new(Text("(", "("), "control", CubeRoot, "I"),
                new(Text(")", ")"), "control", Inverse, "J"),
                new(Text(",", ", "), "control", Letter: "K"),
                Command("→", "store", "control", Strings.KeypadStoreName, letter: "L"),
            ],
            [
                Digit('7', letter: "M"), Digit('8', letter: "N"), Digit('9', letter: "O"),
                Command("DEL", "delete", "delete", Strings.BackspaceButton),
                Command("AC", "clear", "delete", Strings.ClearButton),
            ],
            [
                Digit('4', letter: "P"), Digit('5', letter: "Q"), Digit('6', letter: "R"),
                new(Times, "digit", Letter: "S"),
                new(DividedBy, "digit", Letter: "T"),
            ],
            [
                Digit('1', letter: "U"), Digit('2', letter: "V"), Digit('3', letter: "W"),
                new(Plus, "digit", Letter: "X"),
                new(Minus, "digit", Letter: "Y"),
            ],
            [
                Digit('0', letter: "Z"),
                new(Text(".", "."), "digit", Text("=", " = ")),
                Command("×10ˣ", "exponent", "digit", Strings.KeypadExponentName, Pi),
                new(Negative, "digit", Answer),
                Command("EXE", "evaluate", "equal", Strings.EvaluateButton),
            ],
        ]);

    // ---------------------------------------------------------------- 2nd and alpha

    /// <summary>Builds the handheld keypad with 2nd and alpha keys, whose names are translated.</summary>
    private static KeypadLayout BuildSecondAlpha() => new(
        "handheld second-layout",
        PadRows:
        [
            [
                Command(Strings.KeypadSecondKey, "shift", "shift-key"),
                Menu("mode", AngleItems, "control"),
                Command(Strings.KeypadDeleteKey, "delete", "control", Strings.BackspaceButton),
            ],
            [
                Command("alpha", "alpha", "alpha-key"),
                new(Text("x", "x"), "control"),
                Menu("hyp", HyperbolicItems, "control"),
            ],
        ],
        Rows:
        [
            [
                Menu("math", NumberItems, "control", Fraction, "A"),
                Menu("angle", AngleItems, "control", letter: "B"),
                Menu("base", BaseItems, "control", letter: "C"),
                Menu("const", ConstantItems, "control"),
                Command(Strings.KeypadClearKey, "clear", "control", Strings.ClearButton),
            ],
            [
                new(Inverse, "control", Letter: "D"),
                new(Text("sin", "sin("), "control", ArcSine, "E"),
                new(Text("cos", "cos("), "control", ArcCosine, "F"),
                new(Text("tan", "tan("), "control", ArcTangent, "G"),
                new(Operator("^", "^"), "control", Pi, "H"),
            ],
            [
                new(Square, "control", SquareRoot, "I"),
                new(Text(",", ", "), "control", new KeyAction("EXP", Command: "exponent"), "J"),
                new(Text("(", "("), "control", Letter: "K"),
                new(Text(")", ")"), "control", Letter: "L"),
                new(DividedBy, "operator", Text("e", "e"), "M"),
            ],
            [
                new(Text("log", "log("), "control", TenPower, "N"),
                Digit('7', letter: "O"), Digit('8', letter: "P"), Digit('9', letter: "Q"),
                new(Times, "operator", Letter: "R"),
            ],
            [
                new(Text("ln", "ln("), "control", EPower, "S"),
                Digit('4', letter: "T"), Digit('5', letter: "U"), Digit('6', letter: "V"),
                new(Minus, "operator", Letter: "W"),
            ],
            [
                Command("→ a", "store", "control", Strings.KeypadStoreName, letter: "X"),
                Digit('1', letter: "Y"), Digit('2', letter: "Z"), Digit('3', letter: "θ"),
                new(Plus, "operator"),
            ],
            [
                Command("quit", "exit", "control"),
                Digit('0'),
                new(Text(".", "."), "digit"),
                new(Negative, "digit", Text(Strings.KeypadAnswerKey, "ans")),
                Command(Strings.KeypadEnterKey, "evaluate", "equal", Strings.EvaluateButton, new KeyAction(Strings.KeypadEntryKey, Command: "previous")),
            ],
        ]);

    // ---------------------------------------------------------------- Graph

    /// <summary>
    /// Gets the keypad of the graphing calculator: x, y, = and the other curves come first.
    /// </summary>
    /// <param name="curveNames">The names of the curves, which can be called by another one.</param>
    public static KeypadLayout GetGraph(IEnumerable<string> curveNames) => new(
        "standard",
        [
            [
                new(Text("x", "x"), "digit"),
                new(Text("sin", "sin("), "function", ArcSine),
                new(SquareRoot, "function", CubeRoot),
                Digit('7'), Digit('8'), Digit('9'),
                new(DividedBy, "function"),
                new(Text("(", "("), "function"),
                Command("⌫", "delete", "function", Strings.BackspaceButton),
            ],
            [
                new(Text("y", "y"), "digit"),
                new(Text("cos", "cos("), "function", ArcCosine),
                new(Square, "function"),
                Digit('4'), Digit('5'), Digit('6'),
                new(Times, "function"),
                new(Text(")", ")"), "function"),
                Command("AC", "empty", "function", Strings.ClearButton),
            ],
            [
                new(Text("=", " = "), "digit"),
                new(Text("tan", "tan("), "function", ArcTangent),
                new(Operator("xʸ", "^"), "function"),
                Digit('1'), Digit('2'), Digit('3'),
                new(Minus, "function"),
                new(Text("ln", "ln("), "function", EPower),
                new(Text("log", "log("), "function", TenPower),
            ],
            [
                Menu("f(x)", [.. curveNames.Select(name => Text($"{name}(x)", $"{name}(x)")), new KeyAction("✕", Command: "exit")], "digit"),
                Command("Inv", "shift", "function shift-key", Strings.KeypadShiftName),
                new(Text("|x|", "abs("), "function"),
                Digit('0'),
                new(Text(".", "."), "digit"),
                new(Text(",", ", "), "digit"),
                new(Plus, "function"),
                new(Pi, "function"),
                new(Text("e", "e"), "function"),
            ],
        ],
        PadRows: []);
}
