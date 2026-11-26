using GaussianSolver.MathEngine.Expressions;
using GaussianSolver.MathEngine.Numbers;

namespace GaussianSolver.MathEngine.Tests;

public sealed class LinearEquationSystemParserTests
{
    private readonly LinearEquationSystemParser _parser = new();

    [Fact]
    public void Parse_BuildsExactAugmentedMatrixForEquationSystem()
    {
        var parsed = _parser.Parse(["x + y = 5", "x - y = 1"]);

        Assert.Equal(new[] { "x", "y" }, parsed.Variables);
        Assert.Equal(Fraction.One, parsed.AugmentedMatrix[0, 0]);
        Assert.Equal(Fraction.One, parsed.AugmentedMatrix[0, 1]);
        Assert.Equal(new Fraction(5), parsed.AugmentedMatrix[0, 2]);
        Assert.Equal(Fraction.One, parsed.AugmentedMatrix[1, 0]);
        Assert.Equal(new Fraction(-1), parsed.AugmentedMatrix[1, 1]);
        Assert.Equal(Fraction.One, parsed.AugmentedMatrix[1, 2]);
    }

    [Fact]
    public void Parse_ExtractsMultiCharacterVariablesAndImplicitProducts()
    {
        var parsed = _parser.Parse(["temperature + 2velocity = 15"]);

        Assert.Equal(new[] { "temperature", "velocity" }.OrderBy(x => x), parsed.Variables);
        var variableNames = parsed.Variables.ToArray();
        var velocityColumn = Array.IndexOf(variableNames, "velocity");
        var temperatureColumn = Array.IndexOf(variableNames, "temperature");
        Assert.Equal(new Fraction(2), parsed.AugmentedMatrix[0, velocityColumn]);
        Assert.Equal(Fraction.One, parsed.AugmentedMatrix[0, temperatureColumn]);
        Assert.Equal(new Fraction(15), parsed.AugmentedMatrix[0, parsed.Variables.Count]);
    }

    [Fact]
    public void Parse_PreservesDecimalAndFractionCoefficientsExactly()
    {
        var parsed = _parser.Parse(["0.1x + x/3 = 1"]);

        Assert.Equal(new Fraction(13, 30), parsed.AugmentedMatrix[0, 0]);
        Assert.Equal(Fraction.One, parsed.AugmentedMatrix[0, 1]);
    }

    [Fact]
    public void Parse_SupportsParenthesizedLinearExpressions()
    {
        var parsed = _parser.Parse(["(x + 2) / 3 = 5"]);

        Assert.Equal(new Fraction(1, 3), parsed.AugmentedMatrix[0, 0]);
        Assert.Equal(new Fraction(13, 3), parsed.AugmentedMatrix[0, 1]);
    }

    [Fact]
    public void Parse_RejectsNonlinearEquations()
    {
        Assert.Throws<NonlinearEquationException>(() => _parser.Parse(["x^2 = 4"]));
        Assert.Throws<NonlinearEquationException>(() => _parser.Parse(["x * y = 4"]));
    }
}
