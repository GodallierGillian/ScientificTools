namespace ScientificTools.Utils.Constants;

/// <summary>
/// Constants of the unit converter: tool names, setting keys, data types, icons, limits and exit codes.
/// </summary>
internal static class UnitConstants
{
    /// <summary>Internal (non localized) name of the GUI tool, used by DevToys to identify it.</summary>
    public const string ToolName = "UnitConverter";

    /// <summary>Internal name of the command line tool.</summary>
    public const string CliToolName = "UnitConverter.Cli";

    /// <summary>Name of the CLI command: <c>devtoys.cli units --input "1.5 GiB"</c>.</summary>
    public const string CliCommandName = "units";

    /// <summary>Short alias of the CLI command.</summary>
    public const string CliCommandAlias = "uc";

    /// <summary>Base name of the embedded <c>Resources/Strings.resx</c> file (root namespace + folder + file name).</summary>
    public const string ResourceBaseName = "ScientificTools.Resources.Strings";

    /// <summary>Name of the built-in DevToys icon font.</summary>
    public const string FluentIconFont = "FluentSystemIcons";

    /// <summary>Value displayed in the input the first time the tool is opened.</summary>
    public const string DefaultInput = "1";

    /// <summary>
    /// Glyphs of the "FluentSystemIcons" font shipped with DevToys (20 px regular variants).
    /// </summary>
    public static class Icons
    {
        /// <summary>ic_fluent_ruler_20_regular: tool icon and "Length" category.</summary>
        public const char Ruler = '\uF67C';

        /// <summary>ic_fluent_copy_20_regular: copy buttons.</summary>
        public const char Copy = '\uF32B';

        /// <summary>ic_fluent_database_20_regular: "Data storage" category.</summary>
        public const char Database = '\uE466';

        /// <summary>ic_fluent_arrow_swap_20_regular: "Data transfer rate" category.</summary>
        public const char ArrowSwap = '\uF18D';

        /// <summary>ic_fluent_scales_20_regular: "Mass" category.</summary>
        public const char Scales = '\uEA50';

        /// <summary>ic_fluent_beaker_20_regular: "Volume" category.</summary>
        public const char Beaker = '\uF1D7';

        /// <summary>ic_fluent_top_speed_20_regular: "Speed" category.</summary>
        public const char TopSpeed = '\uED9B';

        /// <summary>ic_fluent_temperature_20_regular: "Temperature" category.</summary>
        public const char Temperature = '\uF78F';

        /// <summary>ic_fluent_timer_20_regular: "Time" category.</summary>
        public const char Timer = '\uED88';

        /// <summary>ic_fluent_calculator_20_regular: "Decimal places" option.</summary>
        public const char Calculator = '\uF20A';
    }

    /// <summary>
    /// Setting keys (persisted by DevToys between sessions).
    /// </summary>
    public static class Settings
    {
        /// <summary>Category selected the last time.</summary>
        public const string Category = "UnitConverter.Category";

        /// <summary>Text typed in the input the last time.</summary>
        public const string LastInput = "UnitConverter.LastInput";

        /// <summary>Selected number of decimal places (-1 = exact).</summary>
        public const string Precision = "UnitConverter.Precision";

        /// <summary>True when the copy buttons append the unit symbol to the value.</summary>
        public const string CopyWithSymbol = "UnitConverter.CopyWithSymbol";

        /// <summary>Prefix of the "source unit" setting, one per category (suffixed with the category name).</summary>
        public const string SourceUnitPrefix = "UnitConverter.SourceUnit.";
    }

    /// <summary>Smart detection data type names.</summary>
    public static class DataTypes
    {
        /// <summary>Data type produced by the clipboard detector when the text is a quantity, e.g. "1.5 GiB".</summary>
        public const string Quantity = "UnitConverter.Quantity";
    }

    /// <summary>Size and precision limits.</summary>
    public static class Limits
    {
        /// <summary>Maximum length of a text that the parser accepts.</summary>
        public const int MaxInputLength = 200;

        /// <summary>Maximum length of a clipboard text considered by the smart detection.</summary>
        public const int MaxDetectionLength = 50;

        /// <summary>Highest number of decimal places that can be requested (CLI).</summary>
        public const int MaxDecimals = 20;

        /// <summary>Number of decimal places selected the first time the tool is opened.</summary>
        public const int DefaultDecimals = 6;

        /// <summary>Choices offered by the "Decimal places" drop-down (-1 = exact).</summary>
        public static readonly int[] DecimalChoices = [0, 2, 4, 6, 8, -1];

        /// <summary>Duration, in milliseconds, of the "copied" notification.</summary>
        public const int NotificationDurationMs = 2000;
    }

    /// <summary>Exit codes returned by the command line tool.</summary>
    public static class ExitCodes
    {
        /// <summary>The command succeeded.</summary>
        public const int Success = 0;

        /// <summary>The value given by the user could not be parsed.</summary>
        public const int InvalidValue = 1;

        /// <summary>A unit is unknown, missing or not compatible with the other one.</summary>
        public const int InvalidUnit = 2;

        /// <summary>An option has an invalid value (precision…).</summary>
        public const int InvalidOption = 3;

        /// <summary>An unexpected error occurred.</summary>
        public const int UnexpectedError = 4;
    }
}
