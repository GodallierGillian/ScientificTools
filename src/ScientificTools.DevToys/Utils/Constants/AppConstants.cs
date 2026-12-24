namespace ScientificTools.Utils.Constants;

/// <summary>
/// Names, setting keys and limits shared across the extension.
/// </summary>
internal static class AppConstants
{
    /// <summary>Internal, unique name of the scientific calculator GUI tool.</summary>
    public const string ToolInternalName = "ScientificCalculator";

    /// <summary>Internal, unique name of the graphing calculator GUI tool.</summary>
    public const string GraphToolInternalName = "GraphingCalculator";

    /// <summary>Internal name of the "Mathematics" tool group.</summary>
    public const string ToolGroupName = "Mathematics";

    /// <summary>Name of the CLI command (<c>devtoys.cli calc ...</c>).</summary>
    public const string CliCommandName = "calc";

    /// <summary>Alias of the CLI command.</summary>
    public const string CliCommandAlias = "sc";

    /// <summary>Full name of the .resx resource set holding the localized strings.</summary>
    public const string ResourceManagerBaseName = "ScientificTools.Resources.Strings";

    /// <summary>Data type name produced by the smart detection of math expressions.</summary>
    public const string MathExpressionDataTypeName = "MathExpression";

    /// <summary>Font available by default in DevToys, used for every icon of the tool.</summary>
    public const string IconFontName = "FluentSystemIcons";

    /// <summary>Name of the implicit variable holding the previous result.</summary>
    public const string AnswerVariableName = "ans";

    /// <summary>Default name of the free variable of plotted functions.</summary>
    public const string PlotParameterName = "x";

    /// <summary>Name of the vertical axis in equations such as <c>x^2 + y^2 = 1</c>.</summary>
    public const string PlotOrdinateName = "y";

    /// <summary>Maximum size of a curve once the functions it calls are inlined.</summary>
    public const int MaxInlinedNodes = 2000;

    /// <summary>Size, in pixels, of the cells used to trace equations.</summary>
    public const int ImplicitCellSize = 4;

    /// <summary>Maximum number of entries kept in the session history.</summary>
    public const int MaxHistoryEntries = 200;

    /// <summary>Maximum number of curves that can be plotted at once.</summary>
    public const int MaxPlotFunctions = 6;

    /// <summary>Maximum length of a clipboard text considered by the smart detection.</summary>
    public const int MaxDetectedExpressionLength = 256;

    /// <summary>Number of samples used to analyze a curve over the visible range.</summary>
    public const int AnalysisSampleCount = 2000;

    /// <summary>Maximum number of remarkable points reported per category and per curve.</summary>
    public const int MaxPointsPerCategory = 50;

    /// <summary>Width, in pixels, of exported images.</summary>
    public const int ExportWidth = 1200;

    /// <summary>Height, in pixels, of exported images.</summary>
    public const int ExportHeight = 800;

    /// <summary>Default line width of curves, in pixels.</summary>
    public const double DefaultCurveThickness = 2.5;

    /// <summary>Thinnest line width a user can choose for a curve, in pixels.</summary>
    public const double MinCurveThickness = 0.5;

    /// <summary>Thickest line width a user can choose for a curve, in pixels.</summary>
    public const double MaxCurveThickness = 8;

    /// <summary>Zoom factor applied by the zoom in / zoom out buttons.</summary>
    public const double ZoomStep = 0.8;

    /// <summary>Glyphs of the <see cref="IconFontName"/> font.</summary>
    public static class Icons
    {
        /// <summary>Calculator (tool icon).</summary>
        public const char Calculator = '\uF20A';

        /// <summary>Math formula (group icon).</summary>
        public const char MathFormula = '\uE7E2';

        /// <summary>Zoom in.</summary>
        public const char ZoomIn = '\uF8C4';

        /// <summary>Zoom out.</summary>
        public const char ZoomOut = '\uF8C6';

        /// <summary>Reset.</summary>
        public const char Reset = '\uF19F';

        /// <summary>Copy.</summary>
        public const char Copy = '\uF32B';

        /// <summary>Delete.</summary>
        public const char Delete = '\uF34C';

        /// <summary>Add.</summary>
        public const char Add = '\uF109';

        /// <summary>Image export.</summary>
        public const char Image = '\uF488';

        /// <summary>Arrow up (previous expression).</summary>
        public const char ArrowUp = '\uF19B';

        /// <summary>Arrow down (next expression).</summary>
        public const char ArrowDown = '\uF148';

        /// <summary>Reuse an entry (arrow undo).</summary>
        public const char Reuse = '\uF199';

        /// <summary>History.</summary>
        public const char History = '\uF47E';

        /// <summary>Variables (braces).</summary>
        public const char Variables = '\uE1D7';

        /// <summary>Line chart.</summary>
        public const char Chart = '\uE458';

        /// <summary>Equal sign.</summary>
        public const char Equal = '\uE5E1';

        /// <summary>Keyboard.</summary>
        public const char Keyboard = '\uF4B8';

        /// <summary>Settings (gear).</summary>
        public const char Settings = '\uF6A9';

        /// <summary>Dismiss (clear).</summary>
        public const char Dismiss = '\uF369';
    }

    /// <summary>Settings keys persisted by DevToys.</summary>
    public static class SettingKeys
    {
        /// <summary>Selected angle unit.</summary>
        public const string AngleUnit = "ScientificCalculator.AngleUnit";

        /// <summary>Layout of the keypad.</summary>
        public const string KeypadStyle = "ScientificCalculator.KeypadStyle";

        /// <summary>Whether remarkable points are displayed on the graph.</summary>
        public const string ShowPointsOfInterest = "ScientificCalculator.ShowPointsOfInterest";

        /// <summary>Whether both axes use the same scale when an equation is plotted.</summary>
        public const string EqualScale = "GraphingCalculator.EqualScale";

        /// <summary>Whether the keypad is displayed below the graph.</summary>
        public const string ShowGraphKeypad = "GraphingCalculator.ShowKeypad";
    }
}
