using System.Globalization;

namespace GaussianSolver.MathEngine.Expressions;

public sealed class ExpressionParser
{
    private readonly ExpressionLexer _lexer;

    public ExpressionParser(ExpressionLexer? lexer = null) => _lexer = lexer ?? new ExpressionLexer();

    public ExpressionNode Parse(string source) => ParseTokens(_lexer.Tokenize(source));

    internal static ExpressionNode ParseTokens(IReadOnlyList<Token> tokens)
    {
        var parser = new TokenParser(tokens);
        var expression = parser.ParseAdditive();
        parser.Expect(TokenKind.End, "Unexpected token after the expression");
        return expression;
    }

    private sealed class TokenParser(IReadOnlyList<Token> tokens)
    {
        private int _index;
        private Token Current => tokens[_index];

        public ExpressionNode ParseAdditive()
        {
            var left = ParseMultiplicative();
            while (Current.Kind is TokenKind.Plus or TokenKind.Minus)
            {
                var operation = Advance().Kind == TokenKind.Plus ? BinaryOperator.Add : BinaryOperator.Subtract;
                left = new BinaryExpression(operation, left, ParseMultiplicative());
            }
            return left;
        }

        private ExpressionNode ParseMultiplicative()
        {
            var left = ParseUnary();
            while (Current.Kind is TokenKind.Multiply or TokenKind.Divide || StartsImplicitProduct(Current.Kind))
            {
                var kind = Current.Kind;
                var operation = kind switch
                {
                    TokenKind.Multiply => BinaryOperator.Multiply,
                    TokenKind.Divide => BinaryOperator.Divide,
                    _ => BinaryOperator.Multiply
                };
                if (kind is TokenKind.Multiply or TokenKind.Divide) Advance();
                left = new BinaryExpression(operation, left, ParseUnary());
            }
            return left;
        }

        private ExpressionNode ParseUnary()
        {
            if (Current.Kind == TokenKind.Plus)
            {
                Advance();
                return new UnaryExpression(UnaryOperator.Positive, ParseUnary());
            }
            if (Current.Kind == TokenKind.Minus)
            {
                Advance();
                return new UnaryExpression(UnaryOperator.Negative, ParseUnary());
            }
            return ParsePower();
        }

        private ExpressionNode ParsePower()
        {
            var left = ParsePrimary();
            if (Current.Kind == TokenKind.Power)
            {
                Advance();
                left = new BinaryExpression(BinaryOperator.Power, left, ParseUnary());
            }
            return left;
        }

        private ExpressionNode ParsePrimary()
        {
            var token = Current;
            switch (token.Kind)
            {
                case TokenKind.Number:
                    Advance();
                    return new NumberExpression(double.Parse(token.Lexeme, CultureInfo.InvariantCulture), token.Lexeme);
                case TokenKind.Identifier:
                    Advance();
                    return new VariableExpression(token.Lexeme);
                case TokenKind.LeftParenthesis:
                    Advance();
                    var expression = ParseAdditive();
                    Expect(TokenKind.RightParenthesis, "Expected ')'");
                    return expression;
                default:
                    throw new ExpressionParseException("Expected a number, variable, or parenthesized expression", token.Position);
            }
        }

        public void Expect(TokenKind kind, string message)
        {
            if (Current.Kind != kind) throw new ExpressionParseException(message, Current.Position);
            Advance();
        }

        private Token Advance() => tokens[_index++];

        private static bool StartsImplicitProduct(TokenKind kind) =>
            kind is TokenKind.Number or TokenKind.Identifier or TokenKind.LeftParenthesis;
    }
}
