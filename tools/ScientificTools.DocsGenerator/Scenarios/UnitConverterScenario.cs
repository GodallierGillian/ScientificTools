using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace ScientificTools.DocsGenerator.Scenarios;

/// <summary>Screenshots of the unit converter.</summary>
internal static class UnitConverterScenario
{
    public static async Task RunAsync(DevToysSession devToys, UiTexts texts)
    {
        IPage page = devToys.Page;
        ILocator input = page.Locator(".ui-text-input-wrapper[id^='uc-input-'] input[type=text]");

        await devToys.SetViewportAsync(1920, 1080);
        await devToys.OpenToolAsync(texts["UnitsLongDisplayTitle"]);

        await input.FillAsync("1.5 GiB");
        await Assertions.Expect(page.Locator("#uc-results")).ToContainTextAsync(new Regex("1[.,]610612736|1[.,]610613"));
        await devToys.CaptureAsync("units-overview.png", page.GetByRole(AriaRole.Main));

        // The unit typed after the value selects the category.
        await input.FillAsync("100 km/h");
        await Assertions.Expect(page.Locator("#uc-results")).ToContainTextAsync(new Regex("62[.,]137119"));
        await devToys.CaptureAsync("units-speed.png", page.GetByRole(AriaRole.Main));
    }
}
