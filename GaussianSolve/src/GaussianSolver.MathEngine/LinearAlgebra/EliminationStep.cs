using GaussianSolver.MathEngine.Matrices;

namespace GaussianSolver.MathEngine.LinearAlgebra;

public sealed record EliminationStep<T>(
    int Number,
    RowOperationKind Operation,
    string Description,
    string Explanation,
    IReadOnlyList<int> AffectedRows,
    T? PivotElement,
    Matrix<T> MatrixSnapshot);
