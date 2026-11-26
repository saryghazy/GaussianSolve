namespace GaussianSolver.MathEngine.Expressions;

public sealed class ExpressionEvaluator
{
    public double Evaluate(ExpressionNode expression, IReadOnlyDictionary<string, double>? variables = null)
    {
        ArgumentNullException.ThrowIfNull(expression);
        var result = EvaluateNode(expression, variables ?? new Dictionary<string, double>());
        if (!double.IsFinite(result))
            throw new ArithmeticException("The expression produced a non-finite result.");
        return result;
    }

    public double EvaluateResidual(EquationExpression equation, IReadOnlyDictionary<string, double>? variables = null)
    {
        ArgumentNullException.ThrowIfNull(equation);
        return Evaluate(equation.ToResidualExpression(), variables);
    }

    public IReadOnlySet<string> GetVariables(ExpressionNode expression)
    {
        ArgumentNullException.ThrowIfNull(expression);
        var names = new HashSet<string>(StringComparer.Ordinal);
        CollectVariables(expression, names);
        return names;
    }

    public IReadOnlySet<string> GetVariables(EquationExpression equation)
    {
        ArgumentNullException.ThrowIfNull(equation);
        var names = new HashSet<string>(GetVariables(equation.Left), StringComparer.Ordinal);
        names.UnionWith(GetVariables(equation.Right));
        return names;
    }

    private static double EvaluateNode(ExpressionNode node, IReadOnlyDictionary<string, double> variables) => node switch
    {
        NumberExpression number => number.Value,
        VariableExpression variable => ResolveVariable(variable, variables),
        UnaryExpression unary => EvaluateUnary(unary, variables),
        BinaryExpression binary => EvaluateBinary(binary, variables),
        _ => throw new ArgumentOutOfRangeException(nameof(node), $"Unsupported expression node {node.GetType().Name}.")
    };

    private static double ResolveVariable(VariableExpression variable, IReadOnlyDictionary<string, double> variables)
    {
        if (!variables.TryGetValue(variable.Name, out var value))
            throw new KeyNotFoundException($"No value was provided for variable '{variable.Name}'.");
        if (!double.IsFinite(value))
            throw new ArithmeticException($"Variable '{variable.Name}' must have a finite value.");
        return value;
    }

    private static double EvaluateUnary(UnaryExpression expression, IReadOnlyDictionary<string, double> variables)
    {
        var value = EvaluateNode(expression.Operand, variables);
        return expression.Operator switch
        {
            UnaryOperator.Positive => value,
            UnaryOperator.Negative => -value,
            _ => throw new ArgumentOutOfRangeException(nameof(expression))
        };
    }

    private static double EvaluateBinary(BinaryExpression expression, IReadOnlyDictionary<string, double> variables)
    {
        var left = EvaluateNode(expression.Left, variables);
        var right = EvaluateNode(expression.Right, variables);
        return expression.Operator switch
        {
            BinaryOperator.Add => left + right,
            BinaryOperator.Subtract => left - right,
            BinaryOperator.Multiply => left * right,
            BinaryOperator.Divide when right != 0d => left / right,
            BinaryOperator.Divide => throw new DivideByZeroException("An expression cannot divide by zero."),
            BinaryOperator.Power => Math.Pow(left, right),
            _ => throw new ArgumentOutOfRangeException(nameof(expression))
        };
    }

    private static void CollectVariables(ExpressionNode node, ISet<string> names)
    {
        switch (node)
        {
            case VariableExpression variable:
                names.Add(variable.Name);
                break;
            case UnaryExpression unary:
                CollectVariables(unary.Operand, names);
                break;
            case BinaryExpression binary:
                CollectVariables(binary.Left, names);
                CollectVariables(binary.Right, names);
                break;
        }
    }
}
