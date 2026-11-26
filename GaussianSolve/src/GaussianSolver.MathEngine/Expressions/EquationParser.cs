namespace GaussianSolver.MathEngine.Expressions;

public sealed class EquationParser
{
    private readonly ExpressionLexer _lexer;

    public EquationParser(ExpressionLexer? lexer = null) => _lexer = lexer ?? new ExpressionLexer();

    /// <summary>Parses an equation. If '=' is omitted, the expression is treated as equal to zero.</summary>
    public EquationExpression Parse(string source)
    {
        var tokens = _lexer.Tokenize(source);
        var equalityIndexes = tokens.Select((token, index) => (token, index))
            .Where(item => item.token.Kind == TokenKind.Equals)
            .Select(item => item.index)
            .ToArray();

        if (equalityIndexes.Length > 1)
            throw new ExpressionParseException("An equation can contain only one '='", tokens[equalityIndexes[1]].Position);

        var equalityIndex = equalityIndexes.Length == 0 ? tokens.Count - 1 : equalityIndexes[0];
        var leftTokens = tokens.Take(equalityIndex).Append(new Token(TokenKind.End, string.Empty, tokens[equalityIndex].Position)).ToArray();
        var left = ExpressionParser.ParseTokens(leftTokens);

        ExpressionNode right;
        if (equalityIndexes.Length == 0)
        {
            right = new NumberExpression(0d, "0");
        }
        else
        {
            var rightTokens = tokens.Skip(equalityIndex + 1).ToArray();
            right = ExpressionParser.ParseTokens(rightTokens);
        }

        return new EquationExpression(left, right);
    }
}
