using System.Text;
using GaussianSolver.MathEngine.Numbers;

namespace GaussianSolver.MathEngine.Matrices;

/// <summary>A mutable rectangular matrix whose arithmetic is supplied explicitly.</summary>
public sealed class Matrix<T>
{
    private readonly T[,] _values;
    private readonly INumeric<T> _numeric;

    public int RowCount => _values.GetLength(0);
    public int ColumnCount => _values.GetLength(1);

    public Matrix(int rows, int columns, INumeric<T> numeric)
    {
        ArgumentNullException.ThrowIfNull(numeric);
        if (rows <= 0) throw new ArgumentOutOfRangeException(nameof(rows), "A matrix needs at least one row.");
        if (columns <= 0) throw new ArgumentOutOfRangeException(nameof(columns), "A matrix needs at least one column.");

        _values = new T[rows, columns];
        _numeric = numeric;
        Fill(numeric.Zero);
    }

    public Matrix(T[,] values, INumeric<T> numeric)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(numeric);
        if (values.GetLength(0) == 0 || values.GetLength(1) == 0)
            throw new ArgumentException("A matrix cannot have an empty dimension.", nameof(values));

        _values = (T[,])values.Clone();
        _numeric = numeric;
    }

    public T this[int row, int column]
    {
        get => _values[row, column];
        set => _values[row, column] = value;
    }

    public Matrix<T> Clone() => new(_values, _numeric);

    public T[,] ToArray() => (T[,])_values.Clone();

    public void Fill(T value)
    {
        for (var row = 0; row < RowCount; row++)
        for (var column = 0; column < ColumnCount; column++)
            _values[row, column] = value;
    }

    public void SwapRows(int firstRow, int secondRow)
    {
        ValidateRow(firstRow);
        ValidateRow(secondRow);
        if (firstRow == secondRow) return;

        for (var column = 0; column < ColumnCount; column++)
            (_values[firstRow, column], _values[secondRow, column]) =
                (_values[secondRow, column], _values[firstRow, column]);
    }

    public void ScaleRow(int row, T factor)
    {
        ValidateRow(row);
        for (var column = 0; column < ColumnCount; column++)
            _values[row, column] = _numeric.Multiply(_values[row, column], factor);
    }

    /// <summary>Performs targetRow = targetRow + factor * sourceRow.</summary>
    public void AddRowMultiple(int targetRow, int sourceRow, T factor)
    {
        ValidateRow(targetRow);
        ValidateRow(sourceRow);
        for (var column = 0; column < ColumnCount; column++)
            _values[targetRow, column] = _numeric.Add(
                _values[targetRow, column], _numeric.Multiply(factor, _values[sourceRow, column]));
    }

    public override string ToString()
    {
        var builder = new StringBuilder();
        for (var row = 0; row < RowCount; row++)
        {
            if (row > 0) builder.AppendLine();
            builder.Append("[");
            for (var column = 0; column < ColumnCount; column++)
            {
                if (column > 0) builder.Append(", ");
                builder.Append(_values[row, column]);
            }
            builder.Append("]");
        }

        return builder.ToString();
    }

    private void ValidateRow(int row)
    {
        if ((uint)row >= (uint)RowCount) throw new ArgumentOutOfRangeException(nameof(row));
    }
}
