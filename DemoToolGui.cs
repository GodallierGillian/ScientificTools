using DevToys.Api;
using System.ComponentModel.Composition;
using static DevToys.Api.GUI;

namespace DemoTool;

[Export(typeof(IGuiTool))]
[Name("DemoTool")]                                                         // A unique, internal name of the tool.
[ToolDisplayInformation(
    IconFontName = "FluentSystemIcons",                                       // This font is available by default in DevToys
    IconGlyph = '\uE670',                                                     // An icon that represents a pizza
    GroupName = PredefinedCommonToolGroupNames.Converters,                    // The group in which the tool will appear in the side bar.
    ResourceManagerAssemblyIdentifier = nameof(DemoToolAssemblyIdentifier), // The Resource Assembly Identifier to use
    ResourceManagerBaseName = "DemoTool.DemoTool",                      // The full name (including namespace) of the resource file containing our localized texts
    ShortDisplayTitleResourceName = nameof(DemoTool.ShortDisplayTitle),    // The name of the resource to use for the short display title
    LongDisplayTitleResourceName = nameof(DemoTool.LongDisplayTitle),
    DescriptionResourceName = nameof(DemoTool.Description),
    AccessibleNameResourceName = nameof(DemoTool.AccessibleName))]
internal sealed class DemoToolGui : IGuiTool
{
    public UIToolView View => new(Label().Style(UILabelStyle.BodyStrong).Text(DemoTool.HelloWorldLabel));

    // Called when DevToys detects data in the clipboard that matches this tool (Smart Detection).
    public void OnDataReceived(string dataTypeName, object? parsedData)
    {
    }
}