using GaussianSolver.MathEngine.Matrices;
using GaussianSolver.MathEngine.Numbers;

namespace GaussianSolver.MathEngine.Tests;

public sealed class MatrixTests
{
    [Fact]
    public void RowOperations_UseSuppliedNumericType()
    {
        var matrix = new Matrix<Fraction>(new[,]
        {
            { new Fraction(1), new Fraction(2) },
            { new Fraction(3), new Fraction(4) }
        }, FractionNumeric.Instance);

        matrix.AddRowMultiple(1, 0, new Fraction(-3));

        Assert.Equal(Fraction.Zero, matrix[1, 0]);
        Assert.Equal(new Fraction(-2), matrix[1, 1]);
    }

    [Fact]
    public void Clone_IsIndependentOfOriginal()
    {
        var original = new Matrix<double>(new[,] { { 1d, 2d } }, DoubleNumeric.Instance);
        var copy = original.Clone();
        copy[0, 0] = 10d;

        Assert.Equal(1d, original[0, 0]);
        Assert.Equal(10d, copy[0, 0]);
    }

    [Fact]
    public void SwapRows_SwapsEveryColumn()
    {
        var matrix = new Matrix<double>(new[,] { { 1d, 2d }, { 3d, 4d } }, DoubleNumeric.Instance);

        matrix.SwapRows(0, 1);

        Assert.Equal(new[] { 3d, 4d }, new[] { matrix[0, 0], matrix[0, 1] });
        Assert.Equal(new[] { 1d, 2d }, new[] { matrix[1, 0], matrix[1, 1] });
    }
}
