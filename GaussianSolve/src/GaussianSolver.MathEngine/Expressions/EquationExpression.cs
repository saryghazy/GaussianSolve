namespace GaussianSolver.MathEngine.Expressions;

public sealed record EquationExpression(ExpressionNode Left, ExpressionNode Right)
{
    public ExpressionNode ToResidualExpression() =>
        new BinaryExpression(BinaryOperator.Subtract, Left, Right);
}
