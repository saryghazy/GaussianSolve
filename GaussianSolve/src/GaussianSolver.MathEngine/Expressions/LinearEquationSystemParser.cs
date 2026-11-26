using System.Globalization;
using GaussianSolver.MathEngine.Matrices;
using GaussianSolver.MathEngine.Numbers;

namespace GaussianSolver.MathEngine.Expressions;

/// <summary>Converts linear equation text into an exact augmented Fraction matrix.</summary>
public sealed class LinearEquationSystemParser
{
    private readonly EquationParser _equationParser;

    public LinearEquationSystemParser(EquationParser? equationParser = null) =>
        _equationParser = equationParser ?? new EquationParser();

    public ParsedLinearSystem Parse(IEnumerable<string> equationLines)
    {
        ArgumentNullException.ThrowIfNull(equationLines);
        var lines = equationLines.Where(line => !string.IsNullOrWhiteSpace(line)).Select(line => line.Trim()).ToArray();
        if (lines.Length == 0) throw new ArgumentException("Enter at least one equation.", nameof(equationLines));

        var equations = lines.Select(_equationParser.Parse).ToArray();
        var evaluator = new ExpressionEvaluator();
        var variables = equations
            .SelectMany(evaluator.GetVariables)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
        if (variables.Length == 0)
            throw new ArgumentException("The equation system must contain at least one variable.", nameof(equationLines));

        var variableIndexes = variables.Select((name, index) => (name, index))
            .ToDictionary(item => item.name, item => item.index, StringComparer.Ordinal);
        var values = new Fraction[equations.Length, variables.Length + 1];

        for (var row = 0; row < equations.Length; row++)
        {
            var left = ToAffine(equations[row].Left);
            var right = ToAffine(equations[row].Right);
            var residual = Add(left, Scale(right, new Fraction(-1)));

            foreach (var (name, coefficient) in residual.Coefficients)
                values[row, variableIndexes[name]] = coefficient;
            values[row, variables.Length] = -residual.Constant;
        }

        return new ParsedLinearSystem(variables, new Matrix<Fraction>(values, FractionNumeric.Instance));
    }

    private static AffineForm ToAffine(ExpressionNode expression) => expression switch
    {
        NumberExpression number => AffineForm.FromConstant(Fraction.Parse(number.SourceText, CultureInfo.InvariantCulture)),
        VariableExpression variable => AffineForm.FromVariable(variable.Name),
        UnaryExpression unary => ApplyUnary(unary),
        BinaryExpression binary => ApplyBinary(binary),
        _ => throw new ArgumentOutOfRangeException(nameof(expression))
    };

    private static AffineForm ApplyUnary(UnaryExpression expression)
    {
        var operand = ToAffine(expression.Operand);
        return expression.Operator == UnaryOperator.Positive ? operand : Scale(operand, new Fraction(-1));
    }

    private static AffineForm ApplyBinary(BinaryExpression expression)
    {
        var left = ToAffine(expression.Left);
        var right = ToAffine(expression.Right);
        return expression.Operator switch
        {
            BinaryOperator.Add => Add(left, right),
            BinaryOperator.Subtract => Add(left, Scale(right, new Fraction(-1))),
            BinaryOperator.Multiply => Multiply(left, right),
            BinaryOperator.Divide => Divide(left, right),
            BinaryOperator.Power => Power(left, right),
            _ => throw new ArgumentOutOfRangeException(nameof(expression))
        };
    }

    private static AffineForm Multiply(AffineForm left, AffineForm right)
    {
        if (left.IsConstant) return Scale(right, left.Constant);
        if (right.IsConstant) return Scale(left, right.Constant);
        throw new NonlinearEquationException("Multiplying two variable expressions is nonlinear and cannot be solved as a linear system.");
    }

    private static AffineForm Divide(AffineForm numerator, AffineForm denominator)
    {
        if (!denominator.IsConstant)
            throw new NonlinearEquationException("Dividing by an expression containing variables is nonlinear.");
        if (denominator.Constant == Fraction.Zero)
            throw new DivideByZeroException("An equation cannot divide by zero.");
        return Scale(numerator, Fraction.One / denominator.Constant);
    }

    private static AffineForm Power(AffineForm value, AffineForm exponent)
    {
        if (!exponent.IsConstant || exponent.Constant.Denominator != 1)
            throw new NonlinearEquationException("A linear equation can only use integer powers zero or one on a variable expression.");
        if (exponent.Constant == Fraction.Zero) return AffineForm.FromConstant(Fraction.One);
        if (exponent.Constant == Fraction.One) return value;
        if (!value.IsConstant)
            throw new NonlinearEquationException("Powers greater than one make an equation nonlinear.");

        var power = (int)exponent.Constant.Numerator;
        if (power is < -1000 or > 1000)
            throw new NonlinearEquationException("The constant exponent is outside the supported range.");
        var result = Fraction.One;
        for (var i = 0; i < Math.Abs(power); i++) result *= value.Constant;
        if (power < 0)
        {
            if (result == Fraction.Zero) throw new DivideByZeroException("Zero cannot be raised to a negative power.");
            result = Fraction.One / result;
        }
        return AffineForm.FromConstant(result);
    }

    private static AffineForm Add(AffineForm left, AffineForm right)
    {
        var coefficients = new Dictionary<string, Fraction>(left.Coefficients, StringComparer.Ordinal);
        foreach (var (name, coefficient) in right.Coefficients)
        {
            var combined = coefficients.GetValueOrDefault(name, Fraction.Zero) + coefficient;
            if (combined == Fraction.Zero) coefficients.Remove(name);
            else coefficients[name] = combined;
        }
        return new AffineForm(left.Constant + right.Constant, coefficients);
    }

    private static AffineForm Scale(AffineForm value, Fraction factor)
    {
        if (factor == Fraction.Zero) return AffineForm.FromConstant(Fraction.Zero);
        return new AffineForm(value.Constant * factor,
            value.Coefficients.ToDictionary(pair => pair.Key, pair => pair.Value * factor, StringComparer.Ordinal));
    }

    private sealed record AffineForm(Fraction Constant, Dictionary<string, Fraction> Coefficients)
    {
        public bool IsConstant => Coefficients.Count == 0;
        public static AffineForm FromConstant(Fraction value) => new(value, new Dictionary<string, Fraction>(StringComparer.Ordinal));
        public static AffineForm FromVariable(string name) => new(Fraction.Zero, new Dictionary<string, Fraction>(StringComparer.Ordinal) { [name] = Fraction.One });
    }
}

public sealed record ParsedLinearSystem(IReadOnlyList<string> Variables, Matrix<Fraction> AugmentedMatrix);
