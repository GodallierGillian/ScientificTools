using ScientificTools.Models;
using ScientificTools.Resources;

namespace ScientificTools.UI.ScientificCalculator.Keypad;

/// <summary>
/// The keypads, one per <see cref="KeypadStyle"/>. The keys sit where the users of each calculator expect them;
/// the ones without any use here (graph menus, programs) give their place to the functions of the extension.
/// </summary>
internal static class KeypadLayouts
{
    /// <summary>
    /// Gets the keypad of a style, with the names of the keys in the current language.
    /// </summary>
    /// <param name="style">The calculator to imitate.</param>
    public static KeypadLayout Get(KeypadStyle style) => style switch
    {
        KeypadStyle.Casio => BuildCasio(),
        KeypadStyle.TexasInstruments => BuildTexasInstruments(),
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

    /// <summary>Builds the keypad of the usual web calculators.</summary>
    private static KeypadLayout BuildStandard() => new(
        "standard",
        Brand: null,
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

    // ---------------------------------------------------------------- Casio

    /// <summary>Builds the keypad of the Casio Graph 35+ family.</summary>
    private static KeypadLayout BuildCasio() => new(
        "casio",
        "CASIO",
        PadRows:
        [
            [
                Command("SHIFT", "shift", "shift-key"),
                Menu("OPTN", NumberItems, "control"),
                Menu("VARS", ConstantItems, "control"),
                Menu("BASE", BaseItems, "control", new KeyAction("SET UP", Menu: AngleItems)),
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
                new(Text("X,θ,T", "x"), "control", Letter: "A"),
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

    // ---------------------------------------------------------------- Texas Instruments

    /// <summary>Builds the keypad of the TI-82 / TI-84 family, whose keys are translated in French.</summary>
    private static KeypadLayout BuildTexasInstruments() => new(
        "ti",
        "TEXAS INSTRUMENTS",
        PadRows:
        [
            [
                Command(Strings.TiSecondKey, "shift", "shift-key"),
                Menu("mode", AngleItems, "control"),
                Command(Strings.TiDeleteKey, "delete", "control", Strings.BackspaceButton),
            ],
            [
                Command("alpha", "alpha", "alpha-key"),
                new(Text("X,T,θ,n", "x"), "control"),
                Menu("hyp", HyperbolicItems, "control"),
            ],
        ],
        Rows:
        [
            [
                Menu("math", NumberItems, "control", new KeyAction("►Frac", Command: "fraction"), "A"),
                Menu("angle", AngleItems, "control", letter: "B"),
                Menu("base", BaseItems, "control", letter: "C"),
                Menu("var", ConstantItems, "control"),
                Command(Strings.TiClearKey, "clear", "control", Strings.ClearButton),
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
                new(Text(",", ", "), "control", new KeyAction("EE", Command: "exponent"), "J"),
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
                Command("sto→", "store", "control", Strings.KeypadStoreName, letter: "X"),
                Digit('1', letter: "Y"), Digit('2', letter: "Z"), Digit('3', letter: "θ"),
                new(Plus, "operator"),
            ],
            [
                Command("quit", "exit", "control"),
                Digit('0'),
                new(Text(".", "."), "digit"),
                new(Negative, "digit", Text(Strings.TiAnswerKey, "ans")),
                Command(Strings.TiEnterKey, "evaluate", "equal", Strings.EvaluateButton, new KeyAction(Strings.TiEntryKey, Command: "previous")),
            ],
        ]);
}
