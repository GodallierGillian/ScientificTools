using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace ScientificTools.DocsGenerator.Scenarios;

/// <summary>
/// Screenshots of the scientific calculator. An expression must have been copied before DevToys started: smart detection fills it in.
/// </summary>
internal static class CalculatorScenario
{
    public static async Task RunAsync(DevToysSession devToys, UiTexts texts, string expression)
    {
        IPage page = devToys.Page;
        ILocator input = page.Locator(".ui-text-input-wrapper[id^='sc-expression-'] input[type=text]");
        ILocator result = page.Locator("#sc-result");
        ILocator keypad = page.FrameLocator("#sc-keypad-iframe").Locator("#keypad");

        await devToys.SetViewportAsync(1920, 1080);
        await devToys.WaitForSmartDetectionAsync();
        await devToys.OpenToolAsync(texts["LongDisplayTitle"]);
        await Assertions.Expect(input).ToHaveValueAsync(expression);

        // Fills the history and the variables.
        await EvaluateAsync("rate = 0.05", "rate = 0.05");
        await EvaluateAsync("1200 * (1 + rate)", "= 1260");
        await PressAsync("Rad");
        await input.FillAsync(expression);
        await Assertions.Expect(result).ToContainTextAsync("1.414");
        await devToys.CaptureAsync("calculator-overview.png", page.GetByRole(AriaRole.Main));

        await devToys.SelectAsync(page.Locator("#sc-keypad-style"), texts["KeypadShiftLayout"]);
        await page.FrameLocator("#sc-keypad-iframe").Locator("#keypad.shift-layout").WaitForAsync();
        await PressAsync("AC", "3", "÷", "4");
        await Assertions.Expect(result).ToHaveTextAsync("= 0.75");
        await devToys.CaptureAsync("calculator-shift.png", keypad);

        await devToys.SelectAsync(page.Locator("#sc-keypad-style"), texts["KeypadSecondLayout"]);
        await page.FrameLocator("#sc-keypad-iframe").Locator("#keypad.second-layout").WaitForAsync();
        await PressAsync("7", "x²");
        await devToys.CaptureAsync("calculator-second.png", keypad);

        async Task EvaluateAsync(string text, string expected)
        {
            await input.FillAsync(text);
            await input.PressAsync("Enter");
            await Assertions.Expect(result).ToHaveTextAsync(expected);
            await Assertions.Expect(input).ToHaveValueAsync(string.Empty);
        }

        async Task PressAsync(params string[] labels)
        {
            foreach (string label in labels)
                await keypad.Locator("button:visible").Filter(new() { HasTextRegex = new Regex($"^{Regex.Escape(label)}$") }).First.ClickAsync();
        }
    }
}
