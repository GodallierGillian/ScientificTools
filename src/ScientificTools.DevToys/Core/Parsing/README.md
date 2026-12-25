# Parsing

Parsing of mathematical expressions.

## Files

| File | Role |
| --- | --- |
| `ExpressionNode.cs` | Base class of the abstract syntax tree of an expression. |
| `Lexer.cs` | Splits an expression into tokens. |
| `Parentheses.cs` | Tolerance for expressions being typed, whose parentheses are not all closed or filled yet. |
| `ParsedStatement.cs` | A parsed statement: an expression, optionally assigned to a variable or bound to a function name. |
| `Parser.cs` | Recursive descent parser turning tokens into an `ExpressionNode` tree. |
| `Token.cs` | A lexical token. |
| `TokenType.cs` | Kinds of lexical tokens recognized in an expression. |
