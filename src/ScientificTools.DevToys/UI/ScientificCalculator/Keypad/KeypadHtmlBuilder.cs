using System.Net;
using System.Text;
using ScientificTools.Models;
using ScientificTools.Resources;
using ScientificTools.Utils;

namespace ScientificTools.UI.ScientificCalculator.Keypad;

/// <summary>
/// Builds the self-contained HTML page of the keypad (no network access: scripts and styles are inlined).
/// </summary>
internal static class KeypadHtmlBuilder
{
    /// <summary>
    /// Builds the page.
    /// </summary>
    /// <param name="style">The calculator to imitate.</param>
    /// <param name="angleUnit">The current angle unit, highlighted by the standard keypad.</param>
    /// <param name="darkTheme">Whether DevToys uses its dark theme. Only the standard keypad follows it.</param>
    public static string Build(KeypadStyle style, AngleUnit angleUnit, bool darkTheme)
    {
        KeypadLayout layout = KeypadLayouts.Get(style);
        var body = new StringBuilder();
        body.Append("<div id=\"keypad\" class=\"").Append(layout.CssClass).Append(darkTheme ? " dark" : " light")
            .Append("\" data-angle=\"").Append(angleUnit == AngleUnit.Degrees ? "degrees" : "radians")
            .Append("\" role=\"group\" aria-label=\"").Append(Html(Strings.KeypadTitle)).Append("\">\n");
        if (layout.Brand is not null)
        {
            body.Append("<div class=\"brand\" aria-hidden=\"true\">").Append(Html(layout.Brand)).Append("</div>\n");
        }

        body.Append("<div class=\"keys\">\n");
        if (layout.PadRows.Count > 0)
        {
            body.Append("<div class=\"top\"><div class=\"top-rows\">\n");
            AppendRows(body, layout.PadRows);
            body.Append("</div><div class=\"pad\">");
            AppendArrow(body, "previous", "▲", Strings.PreviousExpressionButton);
            AppendArrow(body, "left", "◄", Strings.KeypadLeftName);
            AppendArrow(body, "right", "►", Strings.KeypadRightName);
            AppendArrow(body, "next", "▼", Strings.NextExpressionButton);
            body.Append("</div></div>\n");
        }

        AppendRows(body, layout.Rows);
        body.Append("</div>\n<div class=\"menu\" id=\"menu\" hidden></div>\n</div>");

        return WebAssets.Load("keypad.html")
            .Replace("/*__STYLE__*/", WebAssets.Load("keypad.css"), StringComparison.Ordinal)
            .Replace("/*__SCRIPT__*/", WebAssets.Load("keypad.js"), StringComparison.Ordinal)
            .Replace("<!--__KEYPAD__-->", body.ToString(), StringComparison.Ordinal);
    }

    /// <summary>
    /// Writes rows of keys. Each key has its secondary action and its letter above it, as on the real calculators.
    /// </summary>
    private static void AppendRows(StringBuilder body, IReadOnlyList<IReadOnlyList<KeypadKey>> rows)
    {
        foreach (IReadOnlyList<KeypadKey> row in rows)
        {
            body.Append("<div class=\"row\">");
            foreach (KeypadKey key in row)
            {
                body.Append("<div class=\"cell\"><div class=\"above\" aria-hidden=\"true\"><span class=\"shift\">").Append(Html(key.Shift?.Label))
                    .Append("</span><span class=\"letter\">").Append(Html(key.Letter)).Append("</span></div>")
                    .Append("<button type=\"button\" class=\"key ").Append(key.Look).Append('"');
                if (key.Name is not null)
                {
                    body.Append(" aria-label=\"").Append(Html(key.Name)).Append("\" title=\"").Append(Html(key.Name)).Append('"');
                }

                AppendAction(body, key.Main, prefix: string.Empty);
                if (key.Shift is not null)
                {
                    AppendAction(body, key.Shift, prefix: "shift-");
                    body.Append(" data-shift-label=\"").Append(Html(key.Shift.Label)).Append('"');
                }

                if (key.Letter is not null)
                {
                    body.Append(" data-letter=\"").Append(Html(key.Letter)).Append('"');
                }

                body.Append('>').Append(Html(key.Main.Label)).Append("</button>");
                AppendMenu(body, key.Main, "menu");
                AppendMenu(body, key.Shift, "shift-menu");
                body.Append("</div>");
            }

            body.Append("</div>\n");
        }
    }

    /// <summary>
    /// Writes an action as the data attributes read by the script.
    /// </summary>
    private static void AppendAction(StringBuilder body, KeyAction action, string prefix)
    {
        if (action.Insert is not null)
        {
            body.Append(" data-").Append(prefix).Append("insert=\"").Append(Html(action.Insert)).Append('"');
            if (action.IsBinary)
            {
                body.Append(" data-").Append(prefix).Append("binary=\"true\"");
            }
        }
        else if (action.Command is not null)
        {
            body.Append(" data-").Append(prefix).Append("command=\"").Append(Html(action.Command)).Append('"');
        }
        else
        {
            body.Append(" data-").Append(prefix).Append("command=\"menu\"");
        }
    }

    /// <summary>
    /// Writes the choices of a menu key, shown over the keypad by the script.
    /// </summary>
    private static void AppendMenu(StringBuilder body, KeyAction? action, string name)
    {
        if (action?.Menu is null)
        {
            return;
        }

        body.Append("<template class=\"").Append(name).Append("\">");
        foreach (KeyAction item in action.Menu)
        {
            body.Append("<button type=\"button\" class=\"key control\"");
            AppendAction(body, item, prefix: string.Empty);
            body.Append('>').Append(Html(item.Label)).Append("</button>");
        }

        body.Append("</template>");
    }

    /// <summary>
    /// Writes an arrow of the directional pad.
    /// </summary>
    private static void AppendArrow(StringBuilder body, string command, string symbol, string name)
        => body.Append("<button type=\"button\" class=\"arrow ").Append(command).Append("\" data-command=\"").Append(command)
            .Append("\" aria-label=\"").Append(Html(name)).Append("\" title=\"").Append(Html(name)).Append("\">").Append(symbol).Append("</button>");

    private static string Html(string? text) => WebUtility.HtmlEncode(text ?? string.Empty);
}
