using Microsoft.Extensions.Logging.Abstractions;
using ScientificTools.Core.Units;
using ScientificTools.Models.Units;
using ScientificTools.UI.UnitConverter;
using ScientificTools.Utils.Constants;

namespace ScientificTools.Tests.UI;

/// <summary>Tests of the command line tool, writing to in-memory writers instead of the console.</summary>
public sealed class UnitConverterCliCommandTests
{
    private readonly StringWriter _output = new();
    private readonly StringWriter _error = new();

    /// <summary>With --to, only the converted value is printed.</summary>
    [Fact]
    public async Task To_PrintsSingleValue()
    {
        int exitCode = await Run(new() { Input = "1 GiB", To = "B" });

        Assert.Equal(UnitConstants.ExitCodes.Success, exitCode);
        Assert.Equal("1073741824", _output.ToString().Trim());
    }

    /// <summary>
    /// --from gives the unit of a bare number; --precision and --symbol shape the output.
    /// The symbol follows the language (French: "Mio"), the number stays invariant.
    /// </summary>
    /// <param name="cultureName">Culture of the run.</param>
    /// <param name="expected">Expected output.</param>
    [Theory]
    [InlineData("en-US", "1.4305 MiB")]
    [InlineData("fr-FR", "1.4305 Mio")]
    public async Task FromPrecisionSymbol_ShapeTheOutput(string cultureName, string expected)
    {
        using var scope = new CultureScope(cultureName);

        int exitCode = await Run(new() { Input = "1.5e6", From = "B", To = "MiB", Precision = "4", Symbol = true });

        Assert.Equal(UnitConstants.ExitCodes.Success, exitCode);
        Assert.Equal(expected, _output.ToString().Trim());
    }

    /// <summary>Without --to, every unit of the category is printed, in two sections, the source marked with "*".</summary>
    [Fact]
    public async Task NoTarget_PrintsTableWithBothColumns()
    {
        using var scope = new CultureScope("en-US");

        int exitCode = await Run(new() { Input = "1 MiB" });

        string table = _output.ToString();
        Assert.Equal(UnitConstants.ExitCodes.Success, exitCode);
        Assert.Contains("# International System", table);
        Assert.Contains("# IEC standard", table);
        Assert.Contains("1048576", table);
        Assert.Contains("1.048576", table);
        Assert.Contains("* MiB", table);
    }

    /// <summary>Each kind of error returns its own exit code.</summary>
    /// <param name="input">--input.</param>
    /// <param name="from">--from.</param>
    /// <param name="to">--to.</param>
    /// <param name="precision">--precision.</param>
    /// <param name="expectedExitCode">Expected exit code.</param>
    [Theory]
    [InlineData("abc", null, null, null, UnitConstants.ExitCodes.InvalidValue)]
    [InlineData("12", null, null, null, UnitConstants.ExitCodes.InvalidUnit)]
    [InlineData("12 parsecs", null, null, null, UnitConstants.ExitCodes.InvalidUnit)]
    [InlineData("12 kg", null, "MiB", null, UnitConstants.ExitCodes.InvalidUnit)]
    [InlineData("12", "foo", null, null, UnitConstants.ExitCodes.InvalidUnit)]
    [InlineData("12 kg", null, "lb", "many", UnitConstants.ExitCodes.InvalidOption)]
    [InlineData("12 kg", null, "lb", "99", UnitConstants.ExitCodes.InvalidOption)]
    public async Task Errors_ReturnDedicatedExitCodes(string input, string? from, string? to, string? precision, int expectedExitCode)
    {
        int exitCode = await Run(new() { Input = input, From = from, To = to, Precision = precision });

        Assert.Equal(expectedExitCode, exitCode);
        Assert.NotEmpty(_error.ToString());
        Assert.Empty(_output.ToString());
    }

    /// <summary>The precision option accepts a number of decimals or "exact".</summary>
    /// <param name="text">Option value.</param>
    /// <param name="expectedCode">Expected precision code (-1 = exact).</param>
    [Theory]
    [InlineData(null, -1)]
    [InlineData("exact", -1)]
    [InlineData("EXACT", -1)]
    [InlineData("0", 0)]
    [InlineData("20", 20)]
    public void TryParsePrecision_ValidValues(string? text, int expectedCode)
    {
        Assert.True(UnitConverterCliCommand.TryParsePrecision(text, out Precision precision));
        Assert.Equal(expectedCode, precision.Code);
    }

    /// <summary>Runs a command configured by the test, with the in-memory writers.</summary>
    private Task<int> Run(CliArguments arguments)
    {
        var command = new UnitConverterCliCommand(new UnitConversionService(), _output, _error)
        {
            Input = arguments.Input,
            From = arguments.From,
            To = arguments.To,
            Precision = arguments.Precision,
            Symbol = arguments.Symbol,
        };

        return command.InvokeAsync(NullLogger.Instance, CancellationToken.None).AsTask();
    }

    /// <summary>Options of a test run.</summary>
    private sealed record CliArguments
    {
        public string? Input { get; init; }

        public string? From { get; init; }

        public string? To { get; init; }

        public string? Precision { get; init; }

        public bool Symbol { get; init; }
    }
}
