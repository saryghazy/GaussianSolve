namespace GaussianSolver.MathEngine.Expressions;

public sealed record Token(TokenKind Kind, string Lexeme, int Position);
