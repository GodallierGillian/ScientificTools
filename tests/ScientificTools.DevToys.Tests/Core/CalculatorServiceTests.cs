using ScientificTools.Core;
using ScientificTools.Models;
using ScientificTools.Models.Calculation;
using ScientificTools.Utils.Exceptions;

namespace ScientificTools.Tests.Core;

public class CalculatorServiceTests
{
    private readonly CalculatorService _calculator = new();

    [Theory]
    [InlineData("1 + 2 * 3", 7)]
    [InlineData("(1 + 2) * 3", 9)]
    [InlineData("2^10", 1024)]
    [InlineData("10 % 3", 1)]
    [InlineData("5!", 120)]
    [InlineData("sqrt(16)", 4)]
    [InlineData("0xFF & 0x0F", 15)]
    [InlineData("1 << 4", 16)]
    [InlineData("max(3, 7, 5)", 7)]
    [InlineData("log(1000)", 3)]
    public void Evaluate_Expression_ReturnsValue(string input, double expected)
    {
        CalculationResult result = _calculator.Evaluate(input, commit: false);

        Assert.Equal(expected, result.Value, 10);
    }

    [Fact]
    public void Evaluate_Degrees_UsesAngleUnit()
    {
        _calculator.AngleUnit = AngleUnit.Degrees;

        Assert.Equal(1, _calculator.Evaluate("sin(90)", commit: false).Value, 10);
    }

    [Fact]
    public void Evaluate_Preview_LeavesSessionUntouched()
    {
        _calculator.Evaluate("rate = 5", commit: false);

        Assert.Empty(_calculator.Variables);
        Assert.Empty(_calculator.History);
        Assert.Equal(0, _calculator.Answer);
    }

    [Fact]
    public void Evaluate_Commit_UpdatesAnswerVariablesAndHistory()
    {
        _calculator.Evaluate("rate = 5", commit: true);
        CalculationResult result = _calculator.Evaluate("ans * rate", commit: true);

        Assert.Equal(25, result.Value);
        Assert.Equal(25, _calculator.Answer);
        Assert.Equal(5, _calculator.Variables["rate"]);
        Assert.Equal(2, _calculator.History.Count);
        Assert.Equal("ans * rate", _calculator.History[0].Input);
    }

    [Theory]
    [InlineData("1 +", nameof(ExpressionErrorCode.UnexpectedEnd))]
    [InlineData("unknown + 1", nameof(ExpressionErrorCode.UnknownVariable))]
    [InlineData("nope(1)", nameof(ExpressionErrorCode.UnknownFunction))]
    [InlineData("(1 + 2", nameof(ExpressionErrorCode.MissingClosingParenthesis))]
    [InlineData("pi = 3", nameof(ExpressionErrorCode.ReservedName))]
    [InlineData("f(x) = x^2", nameof(ExpressionErrorCode.FunctionDefinitionNotAllowed))]
    [InlineData("1.5 & 1", nameof(ExpressionErrorCode.BitwiseRequiresIntegers))]
    public void Evaluate_InvalidInput_ThrowsWithCode(string input, string expected)
    {
        var exception = Assert.Throws<ExpressionException>(() => _calculator.Evaluate(input, commit: false));

        Assert.Equal(expected, exception.Code.ToString());
    }

    [Fact]
    public void SetVariable_ReservedName_Throws()
    {
        var exception = Assert.Throws<ExpressionException>(() => _calculator.SetVariable("sin", 1));

        Assert.Equal(ExpressionErrorCode.ReservedName, exception.Code);
    }

    [Fact]
    public void ClearVariables_ResetsAnswer()
    {
        _calculator.Evaluate("a = 3", commit: true);

        _calculator.ClearVariables();

        Assert.Empty(_calculator.Variables);
        Assert.Equal(0, _calculator.Answer);
    }
}
