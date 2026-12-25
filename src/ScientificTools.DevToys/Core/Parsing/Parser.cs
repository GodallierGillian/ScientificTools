using ScientificTools.Models;
using ScientificTools.Models.Calculation;
using ScientificTools.Utils.Exceptions;

namespace ScientificTools.Core.Parsing;

/// <summary>
/// Recursive descent parser turning tokens into an <see cref="ExpressionNode"/> tree.
/// </summary>
/// <remarks>
/// Precedence, from lowest to highest:
/// <list type="number">
/// <item><c>|</c> (bitwise or)</item>
/// <item><c>xor</c> (bitwise exclusive or)</item>
/// <item><c>&amp;</c> (bitwise and)</item>
/// <item><c>&lt;&lt;</c> <c>&gt;&gt;</c> (shifts)</item>
/// <item><c>+</c> <c>-</c></item>
/// <item><c>*</c> <c>/</c> <c>%</c> and implicit multiplication (<c>2pi</c>, <c>3(x+1)</c>)</item>
/// <item>prefix <c>-</c> <c>+</c> <c>~</c></item>
/// <item><c>^</c> (right associative, so <c>-2^2 = -4</c> and <c>2^3^2 = 512</c>)</item>
/// <item>postfix <c>!</c></item>
/// </list>
/// <c>^</c> is the power operator; the bitwise exclusive or is written <c>xor</c>.
/// </remarks>
internal sealed class Parser
{
    /// <summary>Keyword used for the bitwise exclusive or operator.</summary>
    public const string XorKeyword = "xor";

    private readonly IReadOnlyList<Token> _tokens;
    private int _index;

    private Parser(IReadOnlyList<Token> tokens)
    {
        _tokens = tokens;
    }

    private Token Current => _tokens[_index];

    /// <summary>
    /// Parses a full expression.
    /// </summary>
    /// <param name="input">The expression text.</param>
    /// <exception cref="ExpressionException">The expression is empty or invalid.</exception>
    public static ExpressionNode ParseExpression(string input)
    {
        IReadOnlyList<Token> tokens = Lexer.Tokenize(input);
        if (tokens.Count == 1)
        {
            throw new ExpressionException(ExpressionErrorCode.EmptyExpression);
        }

        var parser = new Parser(tokens);
        ExpressionNode node = parser.ParseBitwiseOr();
        parser.ExpectEnd();
        return node;
    }

    /// <summary>
    /// Parses a statement: <c>expression</c>, <c>name = expression</c>, <c>name(param) = expression</c>
    /// or <c>expression = expression</c>.
    /// </summary>
    /// <param name="input">The statement text.</param>
    /// <exception cref="ExpressionException">The statement is empty or invalid.</exception>
    public static ParsedStatement ParseStatement(string input)
    {
        IReadOnlyList<Token> tokens = Lexer.Tokenize(input);
        if (tokens.Count == 1)
        {
            throw new ExpressionException(ExpressionErrorCode.EmptyExpression);
        }

        var parser = new Parser(tokens);

        // name = expression
        if (tokens.Count > 2 && tokens[0].Type == TokenType.Identifier && tokens[1].Type == TokenType.Equals)
        {
            parser._index = 2;
            return new ParsedStatement(StatementKind.VariableAssignment, parser.ParseRightHandSide(), tokens[0].Text);
        }

        // name(param) = expression
        if (tokens.Count > 5
            && tokens[0].Type == TokenType.Identifier
            && tokens[1].Type == TokenType.LeftParen
            && tokens[2].Type == TokenType.Identifier
            && tokens[3].Type == TokenType.RightParen
            && tokens[4].Type == TokenType.Equals)
        {
            parser._index = 5;
            return new ParsedStatement(
                StatementKind.FunctionDefinition,
                parser.ParseRightHandSide(),
                tokens[0].Text,
                tokens[2].Text);
        }

        ExpressionNode expression = parser.ParseBitwiseOr();

        // expression = expression
        if (parser.Current.Type == TokenType.Equals)
        {
            parser.Advance();
            return new ParsedStatement(
                StatementKind.Equation,
                new BinaryNode(BinaryOperator.Subtract, expression, parser.ParseRightHandSide()));
        }

        parser.ExpectEnd();
        return new ParsedStatement(StatementKind.Expression, expression);
    }

    /// <summary>
    /// Parses the expression following '=' and ensures the input is fully consumed.
    /// </summary>
    private ExpressionNode ParseRightHandSide()
    {
        if (Current.Type == TokenType.End)
        {
            throw new ExpressionException(ExpressionErrorCode.UnexpectedEnd, Current.Position);
        }

        ExpressionNode node = ParseBitwiseOr();
        ExpectEnd();
        return node;
    }

    /// <summary>
    /// Throws if tokens remain after a complete expression.
    /// </summary>
    private void ExpectEnd()
    {
        if (Current.Type == TokenType.RightParen)
        {
            throw new ExpressionException(ExpressionErrorCode.UnexpectedToken, Current.Position, ")");
        }

        if (Current.Type != TokenType.End)
        {
            throw new ExpressionException(ExpressionErrorCode.UnexpectedToken, Current.Position, Current.Text);
        }
    }

    /// <summary>
    /// Consumes the current token and returns it.
    /// </summary>
    private Token Advance()
    {
        Token token = Current;
        if (token.Type != TokenType.End)
        {
            _index++;
        }

        return token;
    }

    /// <summary>
    /// Gets whether the current token is the <c>xor</c> keyword.
    /// </summary>
    private bool IsXorKeyword()
        => Current.Type == TokenType.Identifier && string.Equals(Current.Text, XorKeyword, StringComparison.Ordinal);

    /// <summary>
    /// bitwiseOr := bitwiseXor ('|' bitwiseXor)*
    /// </summary>
    private ExpressionNode ParseBitwiseOr()
    {
        ExpressionNode left = ParseBitwiseXor();
        while (Current.Type == TokenType.Pipe)
        {
            Advance();
            left = new BinaryNode(BinaryOperator.BitwiseOr, left, ParseBitwiseXor());
        }

        return left;
    }

    /// <summary>
    /// bitwiseXor := bitwiseAnd ('xor' bitwiseAnd)*
    /// </summary>
    private ExpressionNode ParseBitwiseXor()
    {
        ExpressionNode left = ParseBitwiseAnd();
        while (IsXorKeyword())
        {
            Advance();
            left = new BinaryNode(BinaryOperator.BitwiseXor, left, ParseBitwiseAnd());
        }

        return left;
    }

    /// <summary>
    /// bitwiseAnd := shift ('&amp;' shift)*
    /// </summary>
    private ExpressionNode ParseBitwiseAnd()
    {
        ExpressionNode left = ParseShift();
        while (Current.Type == TokenType.Ampersand)
        {
            Advance();
            left = new BinaryNode(BinaryOperator.BitwiseAnd, left, ParseShift());
        }

        return left;
    }

    /// <summary>
    /// shift := additive (('&lt;&lt;' | '&gt;&gt;') additive)*
    /// </summary>
    private ExpressionNode ParseShift()
    {
        ExpressionNode left = ParseAdditive();
        while (Current.Type is TokenType.ShiftLeft or TokenType.ShiftRight)
        {
            BinaryOperator op = Advance().Type == TokenType.ShiftLeft ? BinaryOperator.ShiftLeft : BinaryOperator.ShiftRight;
            left = new BinaryNode(op, left, ParseAdditive());
        }

        return left;
    }

    /// <summary>
    /// additive := multiplicative (('+' | '-') multiplicative)*
    /// </summary>
    private ExpressionNode ParseAdditive()
    {
        ExpressionNode left = ParseMultiplicative();
        while (Current.Type is TokenType.Plus or TokenType.Minus)
        {
            BinaryOperator op = Advance().Type == TokenType.Plus ? BinaryOperator.Add : BinaryOperator.Subtract;
            left = new BinaryNode(op, left, ParseMultiplicative());
        }

        return left;
    }

    /// <summary>
    /// multiplicative := unary (('*' | '/' | '%') unary | implicitFactor)*
    /// </summary>
    private ExpressionNode ParseMultiplicative()
    {
        ExpressionNode left = ParseUnary();
        while (true)
        {
            BinaryOperator? op = Current.Type switch
            {
                TokenType.Star => BinaryOperator.Multiply,
                TokenType.Slash => BinaryOperator.Divide,
                TokenType.Percent => BinaryOperator.Modulo,
                _ => null,
            };

            if (op is not null)
            {
                Advance();
                left = new BinaryNode(op.Value, left, ParseUnary());
            }
            else if (StartsImplicitMultiplication())
            {
                // "2pi", "3x", "2(x+1)", "(a)(b)": the right factor cannot start with a sign.
                left = new BinaryNode(BinaryOperator.Multiply, left, ParsePower());
            }
            else
            {
                return left;
            }
        }
    }

    /// <summary>
    /// Gets whether the current token can be the right factor of an implicit multiplication.
    /// </summary>
    private bool StartsImplicitMultiplication()
        => Current.Type == TokenType.LeftParen
           || (Current.Type == TokenType.Identifier && !IsXorKeyword());

    /// <summary>
    /// unary := ('-' | '+' | '~') unary | power
    /// </summary>
    private ExpressionNode ParseUnary()
    {
        switch (Current.Type)
        {
            case TokenType.Minus:
                Advance();
                return new UnaryNode(UnaryOperator.Negate, ParseUnary());
            case TokenType.Plus:
                Advance();
                return ParseUnary();
            case TokenType.Tilde:
                Advance();
                return new UnaryNode(UnaryOperator.BitwiseNot, ParseUnary());
            default:
                return ParsePower();
        }
    }

    /// <summary>
    /// power := postfix ('^' unary)?
    /// </summary>
    private ExpressionNode ParsePower()
    {
        ExpressionNode left = ParsePostfix();
        if (Current.Type == TokenType.Caret)
        {
            Advance();
            return new BinaryNode(BinaryOperator.Power, left, ParseUnary());
        }

        return left;
    }

    /// <summary>
    /// postfix := primary '!'*
    /// </summary>
    private ExpressionNode ParsePostfix()
    {
        ExpressionNode node = ParsePrimary();
        while (Current.Type == TokenType.Bang)
        {
            Advance();
            node = new UnaryNode(UnaryOperator.Factorial, node);
        }

        return node;
    }

    /// <summary>
    /// primary := number | identifier | identifier '(' arguments ')' | '(' expression ')'
    /// </summary>
    private ExpressionNode ParsePrimary()
    {
        Token token = Current;
        switch (token.Type)
        {
            case TokenType.Number:
                Advance();
                return new NumberNode(token.NumberValue);

            case TokenType.Identifier when !IsXorKeyword():
                Advance();
                if (Current.Type == TokenType.LeftParen)
                {
                    return ParseFunctionCall(token);
                }

                return new VariableNode(token.Text, token.Position);

            case TokenType.LeftParen:
                Advance();
                ExpressionNode inner = ParseBitwiseOr();
                ExpectClosingParenthesis(token);
                return inner;

            case TokenType.End:
                throw new ExpressionException(ExpressionErrorCode.UnexpectedEnd, token.Position);

            default:
                throw new ExpressionException(ExpressionErrorCode.UnexpectedToken, token.Position, token.Text);
        }
    }

    /// <summary>
    /// Parses the argument list of a function call; the current token is '('.
    /// </summary>
    private FunctionCallNode ParseFunctionCall(Token name)
    {
        Token openParen = Advance();
        var arguments = new List<ExpressionNode>();
        if (Current.Type != TokenType.RightParen)
        {
            arguments.Add(ParseBitwiseOr());
            while (Current.Type == TokenType.Comma)
            {
                Advance();
                arguments.Add(ParseBitwiseOr());
            }
        }

        ExpectClosingParenthesis(openParen);
        return new FunctionCallNode(name.Text, arguments, name.Position);
    }

    /// <summary>
    /// Consumes a ')' or throws an error pointing at the unmatched '('.
    /// </summary>
    private void ExpectClosingParenthesis(Token openParen)
    {
        if (Current.Type == TokenType.RightParen)
        {
            Advance();
            return;
        }

        if (Current.Type == TokenType.End)
        {
            throw new ExpressionException(ExpressionErrorCode.MissingClosingParenthesis, openParen.Position);
        }

        throw new ExpressionException(ExpressionErrorCode.UnexpectedToken, Current.Position, Current.Text);
    }
}
