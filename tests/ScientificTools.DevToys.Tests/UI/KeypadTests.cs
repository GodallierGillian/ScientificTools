using ScientificTools.Core;
using ScientificTools.Core.Evaluation;
using ScientificTools.Core.Parsing;
using ScientificTools.Models;
using ScientificTools.Models.Calculation;
using ScientificTools.UI.Keypad;
using ScientificTools.UI.ScientificCalculator;
using ScientificTools.Utils;

namespace ScientificTools.Tests.UI;

public class KeypadTests
{
    // By name: the enumeration is internal, test methods are public.
    public static TheoryData<string> Styles => [.. Enum.GetNames<KeypadStyle>()];

    private static IEnumerable<KeypadKey> KeysOf(string style)
    {
        KeypadLayout layout = KeypadLayouts.Get(Enum.Parse<KeypadStyle>(style));
        return layout.PadRows.Concat(layout.Rows).SelectMany(row => row);
    }

    private static IEnumerable<KeyAction> ActionsOf(string style)
        => KeysOf(style)
            .SelectMany(key => new[] { key.Main, key.Shift })
            .OfType<KeyAction>()
            .SelectMany(action => action.Menu ?? [action]);

    [Theory]
    [MemberData(nameof(Styles))]
    public void Keys_InsertWhatTheParserUnderstands(string style)
    {
        foreach (string text in ActionsOf(style).Select(a => a.Insert).OfType<string>())
        {
            if (text is "0x" or "0b" or "0o" or ".")
            {
                continue; // Completed by the digits.
            }

            IReadOnlyList<Token> tokens = Lexer.Tokenize(text);
            foreach (Token name in tokens.Where(t => t.Type == TokenType.Identifier && t.Text != "x"))
            {
                Assert.True(MathFunctions.IsReservedName(name.Text), $"Unknown name '{name.Text}'.");
            }
        }
    }

    [Theory]
    [MemberData(nameof(Styles))]
    public void Commands_AreImplementedByTheScript(string style)
    {
        string script = WebAssets.Load("keypad.js");
        foreach (string command in ActionsOf(style).Select(a => a.Command).OfType<string>())
        {
            Assert.True(
                script.Contains($"case '{command}'", StringComparison.Ordinal) || script.Contains($"    {command}: ", StringComparison.Ordinal),
                $"Unknown command '{command}'.");
        }
    }

    [Theory]
    [MemberData(nameof(Styles))]
    public void EveryKeypad_HasTheEssentialKeys(string style)
    {
        string[] inserted = ActionsOf(style).Select(a => a.Insert).OfType<string>().ToArray();
        string[] commands = ActionsOf(style).Select(a => a.Command).OfType<string>().ToArray();

        Assert.Empty(new[] { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9", ".", "(", ")", " + ", " - ", " * ", " / ", "pi", "ans", "asin(", "sqrt(" }.Except(inserted));
        Assert.Empty(new[] { "evaluate", "clear", "shift", "exponent" }.Except(commands));
    }

    [Theory]
    [InlineData(nameof(KeypadStyle.ShiftAlpha))]
    [InlineData(nameof(KeypadStyle.SecondAlpha))]
    public void Letters_AreUniqueAndAssignable(string style)
    {
        string[] letters = KeysOf(style).Select(k => k.Letter).OfType<string>().ToArray();

        Assert.Equal(letters.Length, letters.Distinct().Count());
        Assert.True(letters.Length >= 26);
        Assert.DoesNotContain(letters, MathFunctions.IsReservedName);
    }

    [Fact]
    public void Html_FollowsTheAngleUnitTheThemeAndTheLanguage()
    {
        using (new CultureScope("en-US"))
        {
            string standard = KeypadHtmlBuilder.Build(KeypadLayouts.Get(KeypadStyle.Standard), KeypadTarget.Calculator, AngleUnit.Degrees, darkTheme: true);
            Assert.Contains("class=\"standard dark\" data-target=\"calculator\" data-angle=\"degrees\"", standard, StringComparison.Ordinal);
            Assert.DoesNotContain("__", standard, StringComparison.Ordinal);
            Assert.Contains(">enter<", KeypadHtmlBuilder.Build(KeypadLayouts.Get(KeypadStyle.SecondAlpha), KeypadTarget.Calculator, AngleUnit.Radians, darkTheme: false), StringComparison.Ordinal);
        }

        using (new CultureScope("fr-FR"))
        {
            Assert.Contains(">entrer<", KeypadHtmlBuilder.Build(KeypadLayouts.Get(KeypadStyle.SecondAlpha), KeypadTarget.Calculator, AngleUnit.Radians, darkTheme: false), StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("sin(90", "sin(90)")]
    [InlineData("2 * (3 + sqrt(4", "2 * (3 + sqrt(4))")]
    [InlineData("(1 + 2)", "(1 + 2)")]
    [InlineData("1)", "1)")]
    [InlineData("", "")]
    public void CloseParentheses_CompletesTheExpression(string typed, string expected)
        => Assert.Equal(expected, Parentheses.Close(typed));

    [Theory]
    [InlineData(0.75, "3/4")]
    [InlineData(-2.5, "-5/2")]
    [InlineData(1.0 / 3 + 1.0 / 7, "10/21")]
    [InlineData(0.0001, "1/10000")]
    [InlineData(5, null)]
    [InlineData(Math.PI, null)]
    [InlineData(1e-300, null)]
    [InlineData(double.NaN, null)]
    [InlineData(double.PositiveInfinity, null)]
    public void Fraction_IsExactOrMissing(double value, string? expected)
        => Assert.Equal(expected, FractionFormatter.TryFormat(value));

    [Theory]
    [InlineData("2 +", true)]
    [InlineData("sin()", true)]
    [InlineData("max(1, )", true)]
    [InlineData("2 * (3 + )", true)]
    [InlineData("2 $ 3", false)]
    [InlineData("sin(90)", false)]
    public void IsUnfinished_IgnoresTheAddedParentheses(string typed, bool expected)
        => Assert.Equal(expected, Parentheses.IsUnfinished(typed));

    [Theory]
    [InlineData("3²", 9)]
    [InlineData("2³ + 1", 9)]
    [InlineData("(1 + 2)²", 9)]
    [InlineData("-3²", -9)]
    public void Superscripts_ArePowers(string text, double expected)
        => Assert.Equal(expected, new CalculatorService().Evaluate(text, commit: false).Value);

    [Fact]
    public void GraphKeypad_InsertsWhatTheParserUnderstands()
    {
        KeyAction[] actions = KeypadLayouts.GetGraph(["f", "g"]).Rows.SelectMany(row => row)
            .SelectMany(key => new[] { key.Main, key.Shift }).OfType<KeyAction>()
            .SelectMany(action => action.Menu ?? [action]).ToArray();
        string[] inserted = actions.Select(a => a.Insert).OfType<string>().ToArray();

        Assert.Empty(new[] { "x", "y", " = ", "f(x)", "g(x)", "^2", "(", ")" }.Except(inserted));
        Assert.All(inserted.Where(text => text != "."), text => Lexer.Tokenize(text));

        string script = WebAssets.Load("keypad.js");
        Assert.All(actions.Select(a => a.Command).OfType<string>(), command => Assert.Contains($"case '{command}'", script, StringComparison.Ordinal));
        Assert.Contains("data-target=\"graph\"", KeypadHtmlBuilder.Build(KeypadLayouts.GetGraph(["f"]), KeypadTarget.Graph, AngleUnit.Radians, darkTheme: true), StringComparison.Ordinal);
    }

    /// <summary>The extension must not use the trademarks of calculator makers, neither in its texts nor in its pages.</summary>
    [Theory]
    [MemberData(nameof(Styles))]
    public void Keypads_ContainNoTrademark(string style)
    {
        string page = KeypadHtmlBuilder.Build(KeypadLayouts.Get(Enum.Parse<KeypadStyle>(style)), KeypadTarget.Calculator, AngleUnit.Radians, darkTheme: true);

        Assert.All(new[] { "casio", "texas", "instruments" }, name => Assert.DoesNotContain(name, page, StringComparison.OrdinalIgnoreCase));
    }
}
