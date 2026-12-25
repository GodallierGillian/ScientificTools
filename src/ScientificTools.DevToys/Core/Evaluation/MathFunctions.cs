using ScientificTools.Models;
using ScientificTools.Models.Calculation;
using ScientificTools.Utils.Constants;
using ScientificTools.Utils.Exceptions;

namespace ScientificTools.Core.Evaluation;

/// <summary>
/// A built-in function.
/// </summary>
/// <param name="Name">The function name, as typed by the user.</param>
/// <param name="MinArguments">The minimum number of arguments.</param>
/// <param name="MaxArguments">The maximum number of arguments (<see cref="int.MaxValue"/> for variadic functions).</param>
/// <param name="Invoke">The implementation, receiving the evaluated arguments and the current angle unit.</param>
internal sealed record BuiltInFunction(
    string Name,
    int MinArguments,
    int MaxArguments,
    Func<double[], AngleUnit, double> Invoke);

/// <summary>
/// Catalog of built-in constants and functions, plus numeric helpers shared by the evaluator.
/// </summary>
/// <remarks>
/// The JavaScript runtime of the plotter (<c>Assets/Web/plotter.js</c>) mirrors these functions:
/// keep both in sync when adding one.
/// </remarks>
internal static class MathFunctions
{
    /// <summary>Golden ratio φ = (1 + √5) / 2.</summary>
    public const double Phi = 1.6180339887498948482;

    /// <summary>
    /// Trigonometric results smaller than this are snapped to zero (so that sin(pi) displays 0).
    /// </summary>
    private const double TrigonometricZeroThreshold = 1e-15;

    private static readonly double[] LanczosCoefficients =
    [
        0.99999999999980993, 676.5203681218851, -1259.1392167224028, 771.32342877765313,
        -176.61502916214059, 12.507343278686905, -0.13857109526572012, 9.9843695780195716e-6,
        1.5056327351493116e-7,
    ];

    /// <summary>
    /// Gets the built-in constants, by name.
    /// </summary>
    public static IReadOnlyDictionary<string, double> Constants { get; } = new Dictionary<string, double>(StringComparer.Ordinal)
    {
        ["pi"] = Math.PI,
        ["π"] = Math.PI,
        ["e"] = Math.E,
        ["phi"] = Phi,
        ["φ"] = Phi,
        ["tau"] = Math.Tau,
        ["τ"] = Math.Tau,
        ["inf"] = double.PositiveInfinity,
        ["∞"] = double.PositiveInfinity,
    };

    /// <summary>
    /// Gets the built-in functions, by name.
    /// </summary>
    public static IReadOnlyDictionary<string, BuiltInFunction> Functions { get; } = BuildFunctions();

    /// <summary>
    /// Gets whether a name is reserved (constant, function, keyword or <c>ans</c>) and therefore cannot be assigned.
    /// </summary>
    /// <param name="name">The name to check.</param>
    public static bool IsReservedName(string name)
        => Constants.ContainsKey(name)
           || Functions.ContainsKey(name)
           || string.Equals(name, AppConstants.AnswerVariableName, StringComparison.Ordinal)
           || string.Equals(name, Parsing.Parser.XorKeyword, StringComparison.Ordinal);

    /// <summary>
    /// Computes n! for non-negative integers (exactly up to 170!), and Γ(n + 1) for other real numbers.
    /// </summary>
    /// <param name="n">The operand.</param>
    /// <returns>The factorial, +∞ on overflow, or NaN for negative integers.</returns>
    public static double Factorial(double n)
    {
        if (double.IsNaN(n))
        {
            return double.NaN;
        }

        if (n == Math.Floor(n))
        {
            if (n < 0)
            {
                return double.NaN;
            }

            if (n > 170)
            {
                return double.PositiveInfinity;
            }

            double result = 1;
            for (int i = 2; i <= (int)n; i++)
            {
                result *= i;
            }

            return result;
        }

        return Gamma(n + 1);
    }

    /// <summary>
    /// Computes the Gamma function with the Lanczos approximation (about 15 significant digits).
    /// </summary>
    /// <param name="x">The operand.</param>
    public static double Gamma(double x)
    {
        if (x < 0.5)
        {
            // Reflection formula: Γ(x) Γ(1 - x) = π / sin(πx).
            return Math.PI / (Math.Sin(Math.PI * x) * Gamma(1 - x));
        }

        x -= 1;
        double a = LanczosCoefficients[0];
        double t = x + 7.5;
        for (int i = 1; i < LanczosCoefficients.Length; i++)
        {
            a += LanczosCoefficients[i] / (x + i);
        }

        return Math.Sqrt(2 * Math.PI) * Math.Pow(t, x + 0.5) * Math.Exp(-t) * a;
    }

    /// <summary>
    /// Converts an operand of a bitwise operator to a 64-bit integer.
    /// </summary>
    /// <param name="value">The operand.</param>
    /// <param name="strict">When <see langword="true"/>, throws on non-integers; otherwise returns <see langword="null"/>.</param>
    /// <exception cref="ExpressionException">The value is not an integer and <paramref name="strict"/> is set.</exception>
    public static long? ToInt64(double value, bool strict)
    {
        // 2^63 is exactly representable; the valid range is [-2^63, 2^63).
        const double TwoPow63 = 9223372036854775808.0;
        if (double.IsFinite(value) && value == Math.Floor(value) && value >= -TwoPow63 && value < TwoPow63)
        {
            return (long)value;
        }

        // Unsigned 64-bit literals such as 0xFFFFFFFFFFFFFFFF wrap to their two's complement value.
        if (double.IsFinite(value) && value == Math.Floor(value) && value >= TwoPow63 && value < 2 * TwoPow63)
        {
            return unchecked((long)(ulong)value);
        }

        if (strict)
        {
            throw new ExpressionException(ExpressionErrorCode.BitwiseRequiresIntegers);
        }

        return null;
    }

    /// <summary>
    /// Applies a binary bitwise operator.
    /// </summary>
    /// <param name="op">The operator (and, or, xor, shifts).</param>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <param name="strict">When <see langword="true"/>, invalid operands throw; otherwise NaN is returned.</param>
    public static double Bitwise(Parsing.BinaryOperator op, double left, double right, bool strict)
    {
        long? a = ToInt64(left, strict);
        long? b = ToInt64(right, strict);
        if (a is null || b is null)
        {
            return double.NaN;
        }

        if (op is Parsing.BinaryOperator.ShiftLeft or Parsing.BinaryOperator.ShiftRight && (b < 0 || b > 63))
        {
            if (strict)
            {
                throw new ExpressionException(ExpressionErrorCode.InvalidShiftCount, -1, b.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }

            return double.NaN;
        }

        return op switch
        {
            Parsing.BinaryOperator.BitwiseAnd => a.Value & b.Value,
            Parsing.BinaryOperator.BitwiseOr => a.Value | b.Value,
            Parsing.BinaryOperator.BitwiseXor => a.Value ^ b.Value,
            Parsing.BinaryOperator.ShiftLeft => a.Value << (int)b.Value,
            Parsing.BinaryOperator.ShiftRight => a.Value >> (int)b.Value,
            _ => throw new ArgumentOutOfRangeException(nameof(op), op, null),
        };
    }

    /// <summary>
    /// Rounds half away from zero, to <paramref name="digits"/> decimal places (negative values round to tens, hundreds...).
    /// </summary>
    /// <param name="value">The value to round.</param>
    /// <param name="digits">The number of decimal places, between -15 and 15.</param>
    public static double Round(double value, double digits)
    {
        if (!double.IsFinite(value) || double.IsNaN(digits))
        {
            return value;
        }

        int d = (int)Math.Clamp(Math.Round(digits), -15, 15);
        double factor = Math.Pow(10, d);
        return Math.Round(value * factor, MidpointRounding.AwayFromZero) / factor;
    }

    /// <summary>
    /// Greatest common divisor of two integers (NaN for non-integers).
    /// </summary>
    public static double Gcd(double a, double b)
    {
        if (!IsInteger(a) || !IsInteger(b))
        {
            return double.NaN;
        }

        a = Math.Abs(a);
        b = Math.Abs(b);
        while (b != 0)
        {
            (a, b) = (b, a % b);
        }

        return a;
    }

    /// <summary>
    /// Least common multiple of two integers (NaN for non-integers).
    /// </summary>
    public static double Lcm(double a, double b)
    {
        double gcd = Gcd(a, b);
        if (double.IsNaN(gcd))
        {
            return double.NaN;
        }

        return gcd == 0 ? 0 : Math.Abs(a / gcd * b);
    }

    /// <summary>
    /// Gets whether a value is a finite integer.
    /// </summary>
    private static bool IsInteger(double value) => double.IsFinite(value) && value == Math.Floor(value);

    /// <summary>
    /// Converts an angle typed by the user to radians.
    /// </summary>
    private static double ToRadians(double angle, AngleUnit unit)
        => unit == AngleUnit.Degrees ? angle * Math.PI / 180 : angle;

    /// <summary>
    /// Converts an angle in radians to the unit selected by the user.
    /// </summary>
    private static double FromRadians(double angle, AngleUnit unit)
        => unit == AngleUnit.Degrees ? angle * 180 / Math.PI : angle;

    /// <summary>
    /// Applies a direct trigonometric function and removes floating point noise around zero
    /// (e.g. sin(pi) returns 0 instead of 1.22e-16), without affecting genuinely tiny results such as sin(1e-20).
    /// </summary>
    private static double Trigonometric(Func<double, double> function, double angle, AngleUnit unit)
    {
        double radians = ToRadians(angle, unit);
        double result = function(radians);
        return Math.Abs(result) < TrigonometricZeroThreshold && Math.Abs(radians) > 1e-7 ? 0 : result;
    }

    /// <summary>
    /// Builds the function catalog.
    /// </summary>
    private static Dictionary<string, BuiltInFunction> BuildFunctions()
    {
        var functions = new Dictionary<string, BuiltInFunction>(StringComparer.Ordinal);

        void Unary(string name, Func<double, double> f)
            => functions[name] = new BuiltInFunction(name, 1, 1, (a, _) => f(a[0]));

        void UnaryWithUnit(string name, Func<double, AngleUnit, double> f)
            => functions[name] = new BuiltInFunction(name, 1, 1, (a, unit) => f(a[0], unit));

        void Binary(string name, Func<double, double, double> f)
            => functions[name] = new BuiltInFunction(name, 2, 2, (a, _) => f(a[0], a[1]));

        // Algebra.
        Unary("sqrt", Math.Sqrt);
        Unary("cbrt", Math.Cbrt);
        Unary("abs", Math.Abs);
        Unary("floor", Math.Floor);
        Unary("ceil", Math.Ceiling);
        Unary("trunc", Math.Truncate);
        Unary("sign", x => double.IsNaN(x) ? double.NaN : Math.Sign(x));
        Unary("fact", Factorial);
        Unary("gamma", Gamma);
        functions["round"] = new BuiltInFunction("round", 1, 2, (a, _) => Round(a[0], a.Length > 1 ? a[1] : 0));
        Binary("pow", Math.Pow);
        Binary("mod", (a, b) => a % b);
        Binary("hypot", (a, b) => Math.Sqrt((a * a) + (b * b)));
        Binary("gcd", Gcd);
        Binary("lcm", Lcm);
        functions["min"] = new BuiltInFunction("min", 1, int.MaxValue, (a, _) => a.Min());
        functions["max"] = new BuiltInFunction("max", 1, int.MaxValue, (a, _) => a.Max());

        // Logarithms and exponentials.
        Unary("ln", Math.Log);
        Unary("log2", Math.Log2);
        Unary("log10", Math.Log10);
        Unary("exp", Math.Exp);
        functions["log"] = new BuiltInFunction("log", 1, 2, (a, _) => a.Length > 1 ? Math.Log(a[0]) / Math.Log(a[1]) : Math.Log10(a[0]));

        // Trigonometry (angle unit aware).
        UnaryWithUnit("sin", (x, u) => Trigonometric(Math.Sin, x, u));
        UnaryWithUnit("cos", (x, u) => Trigonometric(Math.Cos, x, u));
        UnaryWithUnit("tan", (x, u) => Trigonometric(Math.Tan, x, u));
        UnaryWithUnit("asin", (x, u) => FromRadians(Math.Asin(x), u));
        UnaryWithUnit("acos", (x, u) => FromRadians(Math.Acos(x), u));
        UnaryWithUnit("atan", (x, u) => FromRadians(Math.Atan(x), u));
        functions["atan2"] = new BuiltInFunction("atan2", 2, 2, (a, u) => FromRadians(Math.Atan2(a[0], a[1]), u));
        Unary("deg", x => x * 180 / Math.PI);
        Unary("rad", x => x * Math.PI / 180);

        // Hyperbolic functions (not affected by the angle unit).
        Unary("sinh", Math.Sinh);
        Unary("cosh", Math.Cosh);
        Unary("tanh", Math.Tanh);
        Unary("asinh", Math.Asinh);
        Unary("acosh", Math.Acosh);
        Unary("atanh", Math.Atanh);

        return functions;
    }
}
