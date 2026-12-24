using System.ComponentModel.Composition;
using DevToys.Api;
using ScientificTools.Resources;
using ScientificTools.Utils.Constants;

namespace ScientificTools.UI.ScientificCalculator;

/// <summary>
/// "Mathematics" group of the DevToys side bar, hosting the calculator.
/// </summary>
[Export(typeof(GuiToolGroup))]
[Name(AppConstants.ToolGroupName)]
[Order(After = PredefinedCommonToolGroupNames.Testers)]
internal sealed class MathematicsToolGroup : GuiToolGroup
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MathematicsToolGroup"/> class.
    /// </summary>
    [ImportingConstructor]
    internal MathematicsToolGroup()
    {
        IconFontName = AppConstants.IconFontName;
        IconGlyph = AppConstants.Icons.MathFormula;
        DisplayTitle = Strings.GroupTitle;
        AccessibleName = Strings.GroupTitle;
    }
}
