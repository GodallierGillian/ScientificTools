using System.Globalization;

namespace ScientificTools.Core.Graphing.Rendering;

/// <summary>
/// Distinct colors assigned to the curves, readable on both light and dark backgrounds.
/// </summary>
internal static class PlotColors
{
    /// <summary>
    /// Gets the colors the user can pick for a curve: an English key (resource <c>Color{Key}</c>) and the hex value.
    /// The first ones form the default <see cref="Palette"/>.
    /// </summary>
    public static IReadOnlyList<(string Key, string Hex)> Choices { get; } =
    [
        ("Blue", "#2f7ed8"),
        ("Orange", "#e8590c"),
        ("Green", "#2b9348"),
        ("Magenta", "#c2255c"),
        ("Violet", "#7048e8"),
        ("Teal", "#0c8599"),
        ("Red", "#e03131"),
        ("Yellow", "#f59f00"),
        ("Pink", "#f06595"),
        ("LightGreen", "#74b816"),
        ("Brown", "#8d5524"),
        ("Gray", "#868e96"),
    ];

    /// <summary>
    /// Gets the default colors, in the order curves are assigned.
    /// </summary>
    public static IReadOnlyList<string> Palette { get; } = Choices.Take(6).Select(c => c.Hex).ToArray();

    /// <summary>
    /// Gets the default function names, in the order curves are assigned.
    /// </summary>
    public static IReadOnlyList<string> DefaultNames { get; } = ["f", "g", "h", "p", "q", "r"];

    /// <summary>
    /// Gets the color of the curve at the given index (the palette wraps around).
    /// </summary>
    /// <param name="index">The zero-based index of the curve.</param>
    public static string GetColor(int index) => Palette[((index % Palette.Count) + Palette.Count) % Palette.Count];

    /// <summary>
    /// Validates a color typed by the user and normalizes it to lower-case <c>#rrggbb</c>.
    /// Accepts <c>#rrggbb</c>, <c>rrggbb</c>, <c>#rgb</c> and <c>rgb</c>, with surrounding spaces.
    /// </summary>
    /// <param name="text">The typed color.</param>
    /// <param name="hex">The normalized color, or <see langword="null"/> when <paramref name="text"/> is not a color.</param>
    /// <returns><see langword="true"/> if <paramref name="text"/> is a color.</returns>
    /// <remarks>Only normalized values may reach the plotter, which writes them into HTML and SVG attributes.</remarks>
    public static bool TryNormalizeHex(string? text, out string? hex)
    {
        hex = null;
        string digits = (text ?? string.Empty).Trim().TrimStart('#');
        if (digits.Length == 3)
        {
            digits = string.Concat(digits.Select(c => new string(c, 2)));
        }

        if (digits.Length != 6 || !digits.All(Uri.IsHexDigit))
        {
            return false;
        }

        hex = "#" + digits.ToLowerInvariant();
        return true;
    }

    /// <summary>
    /// Formats red, green and blue components (clamped to 0-255) as <c>#rrggbb</c>.
    /// </summary>
    public static string ToHex(double red, double green, double blue)
    {
        static int Component(double value) => (int)Math.Round(Math.Clamp(double.IsFinite(value) ? value : 0, 0, 255));
        return string.Create(CultureInfo.InvariantCulture, $"#{Component(red):x2}{Component(green):x2}{Component(blue):x2}");
    }

    /// <summary>
    /// Splits a normalized <c>#rrggbb</c> color into its red, green and blue components.
    /// </summary>
    /// <param name="hex">A color returned by <see cref="TryNormalizeHex"/> or <see cref="ToHex"/>.</param>
    public static (int Red, int Green, int Blue) ToRgb(string hex)
    {
        int Component(int start) => int.Parse(hex.AsSpan(start, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return (Component(1), Component(3), Component(5));
    }
}
