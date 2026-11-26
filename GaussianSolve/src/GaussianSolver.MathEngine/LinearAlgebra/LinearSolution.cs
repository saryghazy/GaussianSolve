using GaussianSolver.MathEngine.Matrices;

namespace GaussianSolver.MathEngine.LinearAlgebra;

/// <summary>
/// A solution of an augmented linear system. For infinitely many solutions,
/// x = ParticularSolution + sum(parameter[j] * NullspaceBasis[j]).
/// Variable indexes are zero-based.
/// </summary>
public sealed class LinearSolution<T>
{
    public LinearSolutionKind Kind { get; }
    public IReadOnlyList<int> PivotVariables { get; }
    public IReadOnlyList<int> FreeVariables { get; }
    public IReadOnlyList<T> ParticularSolution { get; }
    public IReadOnlyList<IReadOnlyList<T>> NullspaceBasis { get; }
    public Matrix<T> TransformedMatrix { get; }
    public IReadOnlyList<EliminationStep<T>> Steps { get; }

    internal LinearSolution(
        LinearSolutionKind kind,
        IEnumerable<int> pivotVariables,
        IEnumerable<int> freeVariables,
        IEnumerable<T> particularSolution,
        IEnumerable<IReadOnlyList<T>> nullspaceBasis,
        Matrix<T> transformedMatrix,
        IEnumerable<EliminationStep<T>> steps)
    {
        Kind = kind;
        PivotVariables = pivotVariables.ToArray();
        FreeVariables = freeVariables.ToArray();
        ParticularSolution = particularSolution.ToArray();
        NullspaceBasis = nullspaceBasis.Select(vector => (IReadOnlyList<T>)vector.ToArray()).ToArray();
        TransformedMatrix = transformedMatrix.Clone();
        Steps = steps.ToArray();
    }
}
