using System.Globalization;
using ScientificTools.DocsGenerator;
using ScientificTools.DocsGenerator.Scenarios;

// Usage: <port> <images folder> <culture> <Dark|Light> <copied expression>
// Takes the screenshots of the DevToys instance listening on the port.
if (args is not [string port, string imagesFolder, string culture, string theme, string expression])
{
    Console.Error.WriteLine("Usage: <port> <images folder> <culture> <Dark|Light> <copied expression>");
    return 2;
}

try
{
    UiTexts texts = new(CultureInfo.GetCultureInfo(culture));
    await using DevToysSession devToys = await DevToysSession.ConnectAsync($"http://127.0.0.1:{port}", imagesFolder, darkTheme: theme == "Dark");

    // One scenario per tool of the extension.
    await CalculatorScenario.RunAsync(devToys, texts, expression);
    await GraphScenario.RunAsync(devToys, texts);
    await UnitConverterScenario.RunAsync(devToys, texts);
    return 0;
}
catch (Exception ex) when (ex is Microsoft.Playwright.PlaywrightException or TimeoutException or InvalidOperationException or IOException)
{
    Console.Error.WriteLine($"Documentation generation failed: {ex.Message}");
    return 1;
}
