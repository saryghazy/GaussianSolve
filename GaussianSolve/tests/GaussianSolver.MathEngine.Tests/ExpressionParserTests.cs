using GaussianSolver.MathEngine.Expressions;

namespace GaussianSolver.MathEngine.Tests;

public sealed class ExpressionParserTests
{
    private readonly ExpressionParser _parser = new();
    private readonly ExpressionEvaluator _evaluator = new();

    [Fact]
    public void Lexer_RecognizesMultiCharacterNamesAndOperators()
    {
        var tokens = new ExpressionLexer().Tokenize("temperature + 2 * velocity");

        Assert.Equal(TokenKind.Identifier, tokens[0].Kind);
        Assert.Equal("temperature", tokens[0].Lexeme);
        Assert.Contains(tokens, token => token.Kind == TokenKind.Multiply);
        Assert.Equal("velocity", tokens[^2].Lexeme);
    }

    [Fact]
    public void Evaluator_SupportsImplicitMultiplicationAndParentheses()
    {
        var expression = _parser.Parse("2(x + 2) + 3x");

        Assert.Equal(14d, _evaluator.Evaluate(expression, new Dictionary<string, double> { ["x"] = 2d }));
    }

    [Fact]
    public void Parser_UsesStandardPrecedenceAndRightAssociativePowers()
    {
        var expression = _parser.Parse("-x^2 + 2^3^2");

        Assert.Equal(503d, _evaluator.Evaluate(expression, new Dictionary<string, double> { ["x"] = 3d }));
    }

    [Fact]
    public void EquationParser_ParsesBothSidesAndFindsVariables()
    {
        var equation = new EquationParser().Parse("temperature + 2 * velocity = 15");

        Assert.Equal(0d, _evaluator.EvaluateResidual(equation,
            new Dictionary<string, double> { ["temperature"] = 5d, ["velocity"] = 5d }));
        Assert.Equal(new[] { "temperature", "velocity" }, _evaluator.GetVariables(equation).OrderBy(name => name));
    }

    [Fact]
    public void EquationParser_TreatsEquationWithoutEqualsAsEqualToZero()
    {
        var equation = new EquationParser().Parse("x^2 + 3x - 4");

        Assert.Equal(0d, _evaluator.EvaluateResidual(equation, new Dictionary<string, double> { ["x"] = 1d }));
    }

    [Fact]
    public void Parser_AcceptsFractionExpressionsAndNegativeNumbers()
    {
        var equation = new EquationParser().Parse("x + 1/2 = 0");

        Assert.Equal(0d, _evaluator.EvaluateResidual(equation, new Dictionary<string, double> { ["x"] = -0.5d }));
    }

    [Fact]
    public void Evaluator_RejectsMissingVariableAndDivisionByZero()
    {
        Assert.Throws<KeyNotFoundException>(() => _evaluator.Evaluate(_parser.Parse("velocity")));
        Assert.Throws<DivideByZeroException>(() => _evaluator.Evaluate(_parser.Parse("1 / (x - 2)"),
            new Dictionary<string, double> { ["x"] = 2d }));
    }

    [Fact]
    public void Parser_ReturnsPositionedErrorsForMalformedInput()
    {
        var invalidCharacter = Assert.Throws<ExpressionParseException>(() => _parser.Parse("x + @"));
        var missingOperand = Assert.Throws<ExpressionParseException>(() => _parser.Parse("2 +"));

        Assert.Equal(4, invalidCharacter.Position);
        Assert.True(missingOperand.Position >= 2);
    }

    [Fact]
    public void EquationParser_RejectsMoreThanOneEqualitySign()
    {
        var exception = Assert.Throws<ExpressionParseException>(() => new EquationParser().Parse("x = 1 = 2"));

        Assert.Contains("only one", exception.Message);
    }
}
