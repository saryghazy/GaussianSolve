using GaussianSolver.MathEngine.Matrices;
using GaussianSolver.MathEngine.Numbers;

namespace GaussianSolver.MathEngine.LinearAlgebra;

/// <summary>Gaussian elimination with partial pivoting and exact or floating arithmetic.</summary>
public sealed class GaussianEliminationSolver<T>
{
    private readonly INumeric<T> _numeric;
    private readonly T _zeroTolerance;

    public GaussianEliminationSolver(INumeric<T> numeric, T? zeroTolerance = default)
    {
        ArgumentNullException.ThrowIfNull(numeric);
        _numeric = numeric;
        _zeroTolerance = zeroTolerance is null ? numeric.Zero : zeroTolerance;
        if (numeric.Compare(_zeroTolerance, numeric.Zero) < 0)
            throw new ArgumentOutOfRangeException(nameof(zeroTolerance), "Zero tolerance cannot be negative.");
    }

    /// <param name="augmentedMatrix">A matrix with one final right-hand-side column.</param>
    /// <param name="form">Choose REF for forward elimination or RREF for Gauss-Jordan elimination.</param>
    public LinearSolution<T> Solve(Matrix<T> augmentedMatrix, EliminationForm form = EliminationForm.RowEchelonForm)
    {
        ArgumentNullException.ThrowIfNull(augmentedMatrix);
        if (augmentedMatrix.ColumnCount < 2)
            throw new ArgumentException("An augmented matrix needs at least one variable and one right-hand-side column.", nameof(augmentedMatrix));

        var matrix = augmentedMatrix.Clone();
        var variableCount = matrix.ColumnCount - 1;
        var pivotColumns = new List<int>();
        var steps = new List<EliminationStep<T>>();
        var pivotRow = 0;

        for (var column = 0; column < variableCount && pivotRow < matrix.RowCount; column++)
        {
            var selectedRow = FindPivotRow(matrix, pivotRow, column);
            if (selectedRow < 0) continue;

            if (selectedRow != pivotRow)
            {
                matrix.SwapRows(pivotRow, selectedRow);
                Record(steps, matrix, RowOperationKind.SwapRows,
                    $"R{pivotRow + 1} ↔ R{selectedRow + 1}", "Swap rows to place the largest available pivot in this column.",
                    [pivotRow, selectedRow], matrix[pivotRow, column]);
            }

            var pivot = matrix[pivotRow, column];
            for (var row = pivotRow + 1; row < matrix.RowCount; row++)
            {
                var entry = matrix[row, column];
                if (IsEffectivelyZero(entry)) continue;

                var factor = _numeric.Negate(_numeric.Divide(entry, pivot));
                matrix.AddRowMultiple(row, pivotRow, factor);
                matrix[row, column] = _numeric.Zero;
                Record(steps, matrix, RowOperationKind.AddRowMultiple,
                    $"R{row + 1} ← R{row + 1} - ({_numeric.Divide(entry, pivot)})R{pivotRow + 1}",
                    "Eliminate the entry below the pivot using an elementary row operation.",
                    [row, pivotRow], pivot);
            }

            pivotColumns.Add(column);
            pivotRow++;
        }

        if (form == EliminationForm.ReducedRowEchelonForm)
        {
            for (var index = pivotColumns.Count - 1; index >= 0; index--)
            {
                var row = index;
                var column = pivotColumns[index];
                var pivot = matrix[row, column];
                if (_numeric.Compare(pivot, _numeric.One) != 0)
                {
                    var scale = _numeric.Divide(_numeric.One, pivot);
                    matrix.ScaleRow(row, scale);
                    Record(steps, matrix, RowOperationKind.ScaleRow,
                        $"R{row + 1} ← ({scale})R{row + 1}", "Scale the pivot row so its pivot equals one.", [row], pivot);
                }

                for (var otherRow = 0; otherRow < row; otherRow++)
                {
                    var entry = matrix[otherRow, column];
                    if (IsEffectivelyZero(entry)) continue;
                    var factor = _numeric.Negate(entry);
                    matrix.AddRowMultiple(otherRow, row, factor);
                    matrix[otherRow, column] = _numeric.Zero;
                    Record(steps, matrix, RowOperationKind.AddRowMultiple,
                        $"R{otherRow + 1} ← R{otherRow + 1} - ({entry})R{row + 1}",
                        "Eliminate the entry above the pivot to reach reduced row echelon form.",
                        [otherRow, row], _numeric.One);
                }
            }
        }

        var inconsistent = Enumerable.Range(0, matrix.RowCount).Any(row =>
            Enumerable.Range(0, variableCount).All(column => IsEffectivelyZero(matrix[row, column]))
            && !IsEffectivelyZero(matrix[row, variableCount]));

        var freeColumns = Enumerable.Range(0, variableCount).Except(pivotColumns).ToArray();
        var kind = inconsistent ? LinearSolutionKind.None
            : freeColumns.Length == 0 ? LinearSolutionKind.Unique
            : LinearSolutionKind.Infinite;
        var particular = new T[variableCount];
        Array.Fill(particular, _numeric.Zero);
        var basis = new List<IReadOnlyList<T>>();

        if (!inconsistent)
        {
            BackSubstitute(matrix, pivotColumns, particular);
            foreach (var freeColumn in freeColumns)
            {
                var vector = new T[variableCount];
                Array.Fill(vector, _numeric.Zero);
                vector[freeColumn] = _numeric.One;
                BackSubstitute(matrix, pivotColumns, vector, homogeneous: true);
                basis.Add(vector);
            }
        }

        return new LinearSolution<T>(kind, pivotColumns, freeColumns, particular, basis, matrix, steps);
    }

    private int FindPivotRow(Matrix<T> matrix, int firstRow, int column)
    {
        var selected = -1;
        var largestMagnitude = _numeric.Zero;
        for (var row = firstRow; row < matrix.RowCount; row++)
        {
            var magnitude = _numeric.Abs(matrix[row, column]);
            if (selected < 0 || _numeric.Compare(magnitude, largestMagnitude) > 0)
            {
                selected = row;
                largestMagnitude = magnitude;
            }
        }

        return selected < 0 || _numeric.Compare(largestMagnitude, _zeroTolerance) <= 0 ? -1 : selected;
    }

    private bool IsEffectivelyZero(T value) => _numeric.Compare(_numeric.Abs(value), _zeroTolerance) <= 0;

    private void BackSubstitute(
        Matrix<T> matrix,
        IReadOnlyList<int> pivotColumns,
        T[] values,
        bool homogeneous = false)
    {
        var rhsColumn = matrix.ColumnCount - 1;
        for (var row = pivotColumns.Count - 1; row >= 0; row--)
        {
            var pivotColumn = pivotColumns[row];
            var value = homogeneous ? _numeric.Zero : matrix[row, rhsColumn];
            for (var column = pivotColumn + 1; column < values.Length; column++)
                value = _numeric.Subtract(value, _numeric.Multiply(matrix[row, column], values[column]));
            values[pivotColumn] = _numeric.Divide(value, matrix[row, pivotColumn]);
        }
    }

    private static void Record(
        ICollection<EliminationStep<T>> steps,
        Matrix<T> matrix,
        RowOperationKind operation,
        string description,
        string explanation,
        IReadOnlyList<int> affectedRows,
        T pivot) =>
        steps.Add(new EliminationStep<T>(steps.Count + 1, operation, description, explanation,
            affectedRows.ToArray(), pivot, matrix.Clone()));
}
