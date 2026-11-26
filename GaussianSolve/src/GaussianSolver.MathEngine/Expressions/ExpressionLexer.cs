using System.Globalization;

namespace GaussianSolver.MathEngine.Expressions;

public sealed class ExpressionLexer
{
    public IReadOnlyList<Token> Tokenize(string source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var tokens = new List<Token>();
        var position = 0;

        while (position < source.Length)
        {
            var current = source[position];
            if (char.IsWhiteSpace(current))
            {
                position++;
                continue;
            }

            if (char.IsAsciiDigit(current) || current == '.' && position + 1 < source.Length && char.IsAsciiDigit(source[position + 1]))
            {
                var start = position++;
                while (position < source.Length && char.IsAsciiDigit(source[position])) position++;
                if (position < source.Length && source[position] == '.')
                {
                    position++;
                    while (position < source.Length && char.IsAsciiDigit(source[position])) position++;
                }

                var lexeme = source[start..position];
                if (!double.TryParse(lexeme, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number)
                    || !double.IsFinite(number))
                    throw new ExpressionParseException($"Invalid numeric literal '{lexeme}'", start);
                tokens.Add(new Token(TokenKind.Number, lexeme, start));
                continue;
            }

            if (char.IsLetter(current) || current == '_')
            {
                var start = position++;
                while (position < source.Length && (char.IsLetterOrDigit(source[position]) || source[position] == '_')) position++;
                tokens.Add(new Token(TokenKind.Identifier, source[start..position], start));
                continue;
            }

            var kind = current switch
            {
                '+' => TokenKind.Plus,
                '-' or '−' => TokenKind.Minus,
                '*' or '×' => TokenKind.Multiply,
                '/' or '÷' => TokenKind.Divide,
                '^' => TokenKind.Power,
                '(' => TokenKind.LeftParenthesis,
                ')' => TokenKind.RightParenthesis,
                '=' => TokenKind.Equals,
                _ => throw new ExpressionParseException($"Unexpected character '{current}'", position)
            };
            tokens.Add(new Token(kind, current.ToString(), position));
            position++;
        }

        tokens.Add(new Token(TokenKind.End, string.Empty, source.Length));
        return tokens;
    }
}
