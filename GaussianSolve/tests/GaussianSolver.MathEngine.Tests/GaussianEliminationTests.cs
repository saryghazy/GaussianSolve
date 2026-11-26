using GaussianSolver.MathEngine.LinearAlgebra;
using GaussianSolver.MathEngine.Matrices;
using GaussianSolver.MathEngine.Numbers;

namespace GaussianSolver.MathEngine.Tests;

public sealed class GaussianEliminationTests
{
    private static readonly GaussianEliminationSolver<Fraction> Solver =
        new(FractionNumeric.Instance);

    [Fact]
    public void Solve_ClassifiesUniqueSolutionUsingExactFractions()
    {
        var input = Fractions(new long[,] { { 2, 1, 5 }, { 1, -1, 1 } });

        var solution = Solver.Solve(input);

        Assert.Equal(LinearSolutionKind.Unique, solution.Kind);
        Assert.Equal(new Fraction(2), solution.ParticularSolution[0]);
        Assert.Equal(Fraction.One, solution.ParticularSolution[1]);
        Assert.Equal(new[] { 0, 1 }, solution.PivotVariables);
        Assert.Empty(solution.FreeVariables);
    }

    [Fact]
    public void Solve_UsesPartialPivotingWhenLeadingEntryIsZero()
    {
        var input = Fractions(new long[,] { { 0, 1, 2 }, { 1, 1, 3 } });

        var solution = Solver.Solve(input);

        Assert.Equal(LinearSolutionKind.Unique, solution.Kind);
        Assert.Equal(Fraction.One, solution.ParticularSolution[0]);
        Assert.Equal(new Fraction(2), solution.ParticularSolution[1]);
        Assert.Contains(solution.Steps, step => step.Operation == RowOperationKind.SwapRows);
    }

    [Fact]
    public void Solve_ClassifiesContradictoryRowsAsNoSolution()
    {
        var input = Fractions(new long[,] { { 1, 1, 2 }, { 2, 2, 5 } });

        var solution = Solver.Solve(input);

        Assert.Equal(LinearSolutionKind.None, solution.Kind);
        Assert.Empty(solution.NullspaceBasis);
    }

    [Fact]
    public void Solve_ReturnsParticularAndNullspaceBasisForInfiniteSolutions()
    {
        var input = Fractions(new long[,] { { 1, 1, 1, 3 }, { 2, 2, 2, 6 } });

        var solution = Solver.Solve(input, EliminationForm.ReducedRowEchelonForm);

        Assert.Equal(LinearSolutionKind.Infinite, solution.Kind);
        Assert.Equal(new[] { 0 }, solution.PivotVariables);
        Assert.Equal(new[] { 1, 2 }, solution.FreeVariables);
        Assert.Equal(new Fraction(3), solution.ParticularSolution[0]);
        Assert.Equal(new Fraction(-1), solution.NullspaceBasis[0][0]);
        Assert.Equal(Fraction.One, solution.NullspaceBasis[0][1]);
        Assert.Equal(new Fraction(-1), solution.NullspaceBasis[1][0]);
        Assert.Equal(Fraction.One, solution.NullspaceBasis[1][2]);
    }

    [Fact]
    public void Solve_DoesNotMutateCallerMatrixAndRecordsSnapshots()
    {
        var input = Fractions(new long[,] { { 1, 1, 2 }, { 1, -1, 0 } });
        var original = input.ToArray();

        var solution = Solver.Solve(input);

        var after = input.ToArray();
        Assert.Equal(original.GetLength(0), after.GetLength(0));
        Assert.Equal(original.GetLength(1), after.GetLength(1));
        for (var row = 0; row < original.GetLength(0); row++)
        for (var column = 0; column < original.GetLength(1); column++)
            Assert.Equal(original[row, column], after[row, column]);
        Assert.All(solution.Steps, step => Assert.True(step.MatrixSnapshot.RowCount > 0));
        Assert.Equal(Enumerable.Range(1, solution.Steps.Count), solution.Steps.Select(step => step.Number));
    }

    [Fact]
    public void Solve_UsesToleranceForFloatingPointPivots()
    {
        var input = new Matrix<double>(new[,] { { 1e-14, 1d, 1d }, { 1d, 1d, 2d } }, DoubleNumeric.Instance);
        var solver = new GaussianEliminationSolver<double>(DoubleNumeric.Instance, 1e-12);

        var solution = solver.Solve(input);

        Assert.Equal(LinearSolutionKind.Unique, solution.Kind);
        Assert.Contains(solution.Steps, step => step.Operation == RowOperationKind.SwapRows);
    }

    [Fact]
    public void Solve_RequiresAnAugmentedMatrix()
    {
        var matrix = new Matrix<Fraction>(1, 1, FractionNumeric.Instance);

        Assert.Throws<ArgumentException>(() => Solver.Solve(matrix));
    }

    private static Matrix<Fraction> Fractions(long[,] values)
    {
        var result = new Fraction[values.GetLength(0), values.GetLength(1)];
        for (var row = 0; row < values.GetLength(0); row++)
        for (var column = 0; column < values.GetLength(1); column++)
            result[row, column] = new Fraction(values[row, column]);
        return new Matrix<Fraction>(result, FractionNumeric.Instance);
    }
}
