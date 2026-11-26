namespace GaussianSolver.MathEngine.Expressions;

public sealed class ExpressionParseException : FormatException
{
    public int Position { get; }

    public ExpressionParseException(string message, int position)
        : base($"{message} (position {position + 1}).") => Position = position;
}
