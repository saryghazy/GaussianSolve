using GaussianSolver.MathEngine.Numerical;

namespace GaussianSolver.MathEngine.Tests;

public sealed class NonlinearSolverTests
{
    [Fact]
    public void MultivariableNewton_ConvergesForCoupledNonlinearEquations()
    {
        var equations = new Func<IReadOnlyList<double>, double>[]
        {
            point => point[0] * point[0] + point[1] * point[1] - 4d,
            point => point[0] - point[1]
        };

        var result = new MultivariableNewtonRaphsonSolver().Solve(equations, [1.5d, 1.5d]);

        Assert.True(result.Converged);
        Assert.InRange(Math.Abs(result.Estimate[0] - Math.Sqrt(2d)), 0d, 1e-7);
        Assert.InRange(Math.Abs(result.Estimate[1] - Math.Sqrt(2d)), 0d, 1e-7);
        Assert.True(result.ResidualNorm <= 1e-8);
        Assert.NotEmpty(result.Iterations);
    }

    [Fact]
    public void MultivariableNewton_ReportsSingularJacobian()
    {
        var equations = new Func<IReadOnlyList<double>, double>[]
        {
            point => point[0] + point[1] - 2d,
            point => 2d * point[0] + 2d * point[1] - 4d
        };

        var result = new MultivariableNewtonRaphsonSolver().Solve(equations, [0d, 0d]);

        Assert.Equal(NonlinearConvergenceStatus.SingularJacobian, result.Status);
    }

    [Fact]
    public void MultivariableNewton_ValidatesSystemShapeAndReportsNonFiniteResiduals()
    {
        var solver = new MultivariableNewtonRaphsonSolver();
        Assert.Throws<ArgumentException>(() => solver.Solve(
            [point => point[0]], [0d, 0d]));

        var unstable = solver.Solve(
            [point => double.NaN], [0d]);
        Assert.Equal(NonlinearConvergenceStatus.NumericalInstability, unstable.Status);
    }

    [Fact]
    public void Bisection_ConvergesInsideAValidBracket()
    {
        var result = new BisectionSolver().Solve(x => x * x - 2d, 1d, 2d,
            new NonlinearSolverOptions(1e-10, 100));

        Assert.Equal(NonlinearConvergenceStatus.Converged, result.Status);
        Assert.InRange(Math.Abs(result.Estimate - Math.Sqrt(2d)), 0d, 1e-9);
        Assert.True(result.Residual <= 1e-9);
        Assert.NotEmpty(result.Iterations);
    }

    [Fact]
    public void Bisection_ReturnsAnEndpointRootImmediately()
    {
        var result = new BisectionSolver().Solve(x => x, 0d, 1d);

        Assert.True(result.Converged);
        Assert.Equal(0d, result.Estimate);
        Assert.Empty(result.Iterations);
    }

    [Fact]
    public void Bisection_RejectsAnIntervalWithoutAValidSignChange()
    {
        Assert.Throws<ArgumentException>(() => new BisectionSolver().Solve(x => x * x + 1d, -1d, 1d));
        Assert.Throws<ArgumentException>(() => new BisectionSolver().Solve(x => x, 2d, 1d));
    }

    [Fact]
    public void Bisection_ReportsMaximumIterations()
    {
        var result = new BisectionSolver().Solve(x => x * x - 2d, 1d, 2d,
            new NonlinearSolverOptions(1e-15, 1));

        Assert.Equal(NonlinearConvergenceStatus.MaximumIterationsReached, result.Status);
        Assert.Single(result.Iterations);
    }

    [Fact]
    public void Secant_ConvergesWithoutDerivative()
    {
        var result = new SecantSolver().Solve(x => x * x - 2d, 1d, 2d);

        Assert.True(result.Converged);
        Assert.InRange(Math.Abs(result.Estimate - Math.Sqrt(2d)), 0d, 1e-7);
    }

    [Fact]
    public void Secant_ReportsZeroDenominatorAndRejectsEqualGuesses()
    {
        var result = new SecantSolver().Solve(x => x * x + 1d, -1d, 1d);

        Assert.Equal(NonlinearConvergenceStatus.ZeroSecantDenominator, result.Status);
        Assert.Throws<ArgumentException>(() => new SecantSolver().Solve(x => x, 1d, 1d));
    }

    [Fact]
    public void NewtonRaphson_ConvergesWithSuppliedDerivative()
    {
        var result = new NewtonRaphsonSolver().Solve(x => x * x - 2d, x => 2d * x, 1.5d);

        Assert.True(result.Converged);
        Assert.InRange(Math.Abs(result.Estimate - Math.Sqrt(2d)), 0d, 1e-8);
        Assert.All(result.Iterations, item => Assert.True(double.IsFinite(item.FunctionValue)));
    }

    [Fact]
    public void NewtonRaphson_ReportsZeroDerivative()
    {
        var result = new NewtonRaphsonSolver().Solve(x => x * x + 1d, x => 2d * x, 0d);

        Assert.Equal(NonlinearConvergenceStatus.ZeroDerivative, result.Status);
        Assert.Equal(1d, result.Residual);
    }

    [Fact]
    public void Solvers_ReportNonFiniteFunctionValuesAsNumericalInstability()
    {
        var result = new BisectionSolver().Solve(_ => double.NaN, -1d, 1d);

        Assert.Equal(NonlinearConvergenceStatus.NumericalInstability, result.Status);
        Assert.True(double.IsPositiveInfinity(result.Residual));
    }

    [Fact]
    public void Options_RequirePositiveFiniteToleranceAndIterationCount()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new NonlinearSolverOptions(0d).Validate());
        Assert.Throws<ArgumentOutOfRangeException>(() => new NonlinearSolverOptions(double.NaN).Validate());
        Assert.Throws<ArgumentOutOfRangeException>(() => new NonlinearSolverOptions(1e-6, 0).Validate());
    }
}
