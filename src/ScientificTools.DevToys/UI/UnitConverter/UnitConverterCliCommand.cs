using System.ComponentModel.Composition;
using System.Globalization;
using System.Text;
using DevToys.Api;
using Microsoft.Extensions.Logging;
using ScientificTools.Core.Units;
using ScientificTools.Models.Units;
using ScientificTools.Resources;
using ScientificTools.Utils.Constants;
using ScientificTools.Utils.Exceptions;
using ScientificTools.Utils.Logging;

namespace ScientificTools.UI.UnitConverter;

/// <summary>
/// Command line version of the tool.
/// <example>
/// <code>
/// devtoys.cli units --input "1.5 GiB"                 # every data storage unit, two sections (SI / IEC)
/// devtoys.cli units -i 1.5e6 --from B --to MiB -p 4   # a single value: 1.4305
/// devtoys.cli units -i "100 km/h" -t mph --symbol     # 62.137119223733396961743418436 mph
/// </code>
/// </example>
/// Numbers are printed with the invariant culture (dot as decimal separator, no grouping) so that
/// the output can be reused by scripts.
/// </summary>
[Export(typeof(ICommandLineTool))]
[Name(UnitConstants.CliToolName)]
[CommandName(
    Name = UnitConstants.CliCommandName,
    Alias = UnitConstants.CliCommandAlias,
    ResourceManagerBaseName = UnitConstants.ResourceBaseName,
    DescriptionResourceName = nameof(Strings.UnitsCliDescription))]
internal sealed class UnitConverterCliCommand : ICommandLineTool
{
    private readonly UnitConversionService _service;
    private readonly TextWriter? _output;
    private readonly TextWriter? _error;

    /// <summary>Creates the command, writing to the console.</summary>
    public UnitConverterCliCommand()
        : this(new UnitConversionService(), output: null, error: null)
    {
    }

    /// <summary>Creates the command with a given service and writers (used by tests).</summary>
    /// <param name="service">Conversion service.</param>
    /// <param name="output">Writer of the results (the console when null).</param>
    /// <param name="error">Writer of the errors (the console error stream when null).</param>
    internal UnitConverterCliCommand(UnitConversionService service, TextWriter? output, TextWriter? error)
    {
        _service = service;
        _output = output;
        _error = error;
    }

    /// <summary>Value to convert, optionally followed by its unit ("1.5 GiB").</summary>
    [CommandLineOption(
        Name = "input",
        Alias = "i",
        IsRequired = true,
        DescriptionResourceName = nameof(Strings.CliInputOptionDescription))]
    internal string? Input { get; set; }

    /// <summary>Source unit, when <see cref="Input"/> is a bare number.</summary>
    [CommandLineOption(
        Name = "from",
        Alias = "f",
        DescriptionResourceName = nameof(Strings.CliFromOptionDescription))]
    internal string? From { get; set; }

    /// <summary>Target unit: when set, only the converted value is printed.</summary>
    [CommandLineOption(
        Name = "to",
        Alias = "t",
        DescriptionResourceName = nameof(Strings.CliToOptionDescription))]
    internal string? To { get; set; }

    /// <summary>Number of decimal places, or "exact" (default).</summary>
    [CommandLineOption(
        Name = "precision",
        Alias = "p",
        DescriptionResourceName = nameof(Strings.CliPrecisionOptionDescription))]
    internal string? Precision { get; set; }

    /// <summary>True to append the unit symbol to the value printed with <see cref="To"/>.</summary>
    [CommandLineOption(
        Name = "symbol",
        Alias = "s",
        DescriptionResourceName = nameof(Strings.CliSymbolOptionDescription))]
    internal bool Symbol { get; set; }

    private TextWriter Output => _output ?? Console.Out;

    private TextWriter Error => _error ?? Console.Error;

    /// <summary>Runs the command.</summary>
    /// <param name="logger">DevToys logger (never receives the user input).</param>
    /// <param name="cancellationToken">Canceled when the user quits.</param>
    /// <returns>An exit code from <see cref="UnitConstants.ExitCodes"/>.</returns>
    public ValueTask<int> InvokeAsync(ILogger logger, CancellationToken cancellationToken)
    {
        try
        {
            if (!TryParsePrecision(Precision, out Precision precision))
            {
                Error.WriteLine(Format(Strings.ErrorInvalidPrecision, Precision ?? string.Empty, UnitConstants.Limits.MaxDecimals));
                return ValueTask.FromResult(UnitConstants.ExitCodes.InvalidOption);
            }

            ParsedQuantity quantity = _service.Parse(Input);
            UnitDefinition source = quantity.Unit ?? ResolveOrThrow(From, preferredCategory: null)
                ?? throw new UnknownUnitException(null, Strings.ErrorMissingUnit);

            logger.LogConversion(source.Category, source.Id);

            if (string.IsNullOrWhiteSpace(To))
            {
                Output.WriteLine(FormatTable(_service.ConvertAll(quantity.Value, source), source, precision));
            }
            else
            {
                UnitDefinition target = ResolveOrThrow(To, source.Category)!;
                NumericValue converted = _service.Convert(quantity.Value, source, target);
                Output.WriteLine(Symbol
                    ? ValueFormatter.FormatForCopy(converted, precision, UnitTexts.Symbol(target))
                    : ValueFormatter.FormatForCopy(converted, precision));
            }

            return ValueTask.FromResult(UnitConstants.ExitCodes.Success);
        }
        catch (InvalidQuantityException ex)
        {
            logger.LogInvalidInput();
            Error.WriteLine(ex.Message);
            Error.WriteLine(Strings.InvalidInputDescription);
            return ValueTask.FromResult(UnitConstants.ExitCodes.InvalidValue);
        }
        catch (Exception ex) when (ex is UnknownUnitException or IncompatibleUnitsException)
        {
            logger.LogUnknownUnit();
            Error.WriteLine(ex.Message);
            return ValueTask.FromResult(UnitConstants.ExitCodes.InvalidUnit);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogUnexpectedError(ex, nameof(InvokeAsync));
            Error.WriteLine(ex.Message);
            return ValueTask.FromResult(UnitConstants.ExitCodes.UnexpectedError);
        }
    }

    /// <summary>
    /// Formats every conversion as a table: one section per column (SI / IEC, metric / imperial),
    /// then one aligned line per unit ("symbol  value  name"). The source unit is marked with "*".
    /// </summary>
    /// <param name="results">Conversions to print.</param>
    /// <param name="source">Source unit.</param>
    /// <param name="precision">Number of decimal places, or exact.</param>
    /// <returns>The table.</returns>
    internal static string FormatTable(IReadOnlyList<ConversionResult> results, UnitDefinition source, Precision precision)
    {
        if (results.Count == 0)
            return string.Empty;

        var lines = results
            .Select(r => (
                r.Unit,
                Symbol: UnitTexts.Symbol(r.Unit),
                Value: ValueFormatter.FormatForCopy(r.Value, precision)))
            .ToList();

        int symbolWidth = lines.Max(l => l.Symbol.Length) + 2;
        int valueWidth = lines.Max(l => l.Value.Length) + 2;
        var sb = new StringBuilder();

        foreach (IGrouping<UnitColumn, (UnitDefinition Unit, string Symbol, string Value)> column in lines.GroupBy(l => l.Unit.Column))
        {
            if (sb.Length > 0)
                sb.AppendLine();

            sb.Append("# ").AppendLine(UnitTexts.ColumnTitle(source.Category, column.Key));
            foreach ((UnitDefinition unit, string symbol, string value) in column)
            {
                sb.Append(unit.Id == source.Id ? "* " : "  ")
                  .Append(symbol.PadRight(symbolWidth))
                  .Append(value.PadLeft(valueWidth - 2).PadRight(valueWidth))
                  .AppendLine(UnitTexts.Name(unit));
            }
        }

        return sb.ToString().TrimEnd();
    }

    /// <summary>Parses the --precision option: a number of decimals (0 to 20) or "exact".</summary>
    /// <param name="text">Option value (null = exact).</param>
    /// <param name="precision">The parsed precision.</param>
    /// <returns>True if the option is valid.</returns>
    internal static bool TryParsePrecision(string? text, out Precision precision)
    {
        precision = Models.Units.Precision.Exact;
        if (string.IsNullOrWhiteSpace(text)
            || text.Trim().Equals("exact", StringComparison.OrdinalIgnoreCase)
            || text.Trim().Equals("exacte", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (int.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int decimals)
            && decimals >= 0
            && decimals <= UnitConstants.Limits.MaxDecimals)
        {
            precision = Models.Units.Precision.Of(decimals);
            return true;
        }

        return false;
    }

    /// <summary>Resolves a unit option, or returns null when it is empty.</summary>
    /// <param name="text">Option value.</param>
    /// <param name="preferredCategory">Category searched first.</param>
    /// <returns>The unit, or null if <paramref name="text"/> is empty.</returns>
    /// <exception cref="UnknownUnitException">The unit is unknown.</exception>
    private UnitDefinition? ResolveOrThrow(string? text, UnitCategory? preferredCategory)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        return _service.ResolveUnit(text, preferredCategory)
            ?? throw new UnknownUnitException(text, Format(Strings.ErrorUnknownUnit, text.Trim()));
    }

    /// <summary>Formats a localized message with the current culture.</summary>
    /// <param name="format">Composite format.</param>
    /// <param name="args">Arguments.</param>
    /// <returns>The formatted message.</returns>
    private static string Format(string format, params object[] args) => string.Format(CultureInfo.CurrentCulture, format, args);
}
