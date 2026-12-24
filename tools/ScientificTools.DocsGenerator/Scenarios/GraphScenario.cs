using Microsoft.Playwright;

namespace ScientificTools.DocsGenerator.Scenarios;

/// <summary>Screenshots of the graphing calculator.</summary>
internal static class GraphScenario
{
    public static async Task RunAsync(DevToysSession devToys, UiTexts texts)
    {
        IPage page = devToys.Page;
        IFrameLocator graph = page.FrameLocator("#gc-graph-iframe");

        await devToys.SetViewportAsync(1920, 1080);
        await devToys.OpenToolAsync(texts["GraphLongDisplayTitle"]);
        await page.GetByText(texts["FunctionsTitle"], new() { Exact = true }).First.ClickAsync();

        // A circle, a parabola and a curve that calls the parabola.
        await CurveOf("f").FillAsync("x^2 + y^2 = 9");
        await CurveOf("g").FillAsync("x^2 - 4");
        await page.Locator("#gc-add").ClickAsync();
        await CurveOf("h").FillAsync("h(x) = -g(x) / 2");
        await Assertions.Expect(graph.Locator("#legend")).ToContainTextAsync("h(x) = -g(x) / 2");
        await Assertions.Expect(page.Locator("[id^='gc-points']").First).ToContainTextAsync("f ∩ h");
        await devToys.CaptureAsync("graph-overview.png", page.GetByRole(AriaRole.Main));

        await page.Locator("#gc-keypad-toggle").ClickAsync();
        ILocator keypad = page.FrameLocator("#gc-keypad-iframe").Locator("#keypad");
        await keypad.WaitForAsync();
        await devToys.CaptureAsync("graph-keypad.png", keypad);
        await page.Locator("#gc-keypad-toggle").ClickAsync();
        await keypad.WaitForAsync(new() { State = WaitForSelectorState.Hidden });

        // DevToys does not write the identifier of a setting group: it is found by its title and its last setting.
        ILocator title = page.GetByText(texts["ViewTitle"], new() { Exact = true }).First;
        await title.ClickAsync();
        ILocator lastSetting = page.Locator("#gc-show-points");
        await lastSetting.WaitForAsync();
        await devToys.CaptureAsync("graph-view.png", title, lastSetting);

        // The text inputs get a random suffix from DevToys.
        ILocator CurveOf(string name) => page.Locator($".ui-text-input-wrapper[id^='gc-function-{name}-'] input[type=text]");
    }
}
