namespace GaussianSolver.MathEngine.Expressions;

public abstract record ExpressionNode;

public sealed record NumberExpression(double Value, string SourceText) : ExpressionNode;

public sealed record VariableExpression(string Name) : ExpressionNode;

public enum UnaryOperator
{
    Positive,
    Negative
}

public sealed record UnaryExpression(UnaryOperator Operator, ExpressionNode Operand) : ExpressionNode;

public enum BinaryOperator
{
    Add,
    Subtract,
    Multiply,
    Divide,
    Power
}

public sealed record BinaryExpression(BinaryOperator Operator, ExpressionNode Left, ExpressionNode Right) : ExpressionNode;
