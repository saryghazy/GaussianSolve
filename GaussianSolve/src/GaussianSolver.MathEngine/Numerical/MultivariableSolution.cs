namespace GaussianSolver.MathEngine.Numerical;

public sealed class MultivariableSolution
{
    public IReadOnlyList<double> Estimate { get; }
    public double ResidualNorm { get; }
    public double ErrorEstimate { get; }
    public NonlinearConvergenceStatus Status { get; }
    public IReadOnlyList<VectorIterationRecord> Iterations { get; }
    public bool Converged => Status == NonlinearConvergenceStatus.Converged;

    internal MultivariableSolution(IEnumerable<double> estimate, double residualNorm, double errorEstimate,
        NonlinearConvergenceStatus status, IEnumerable<VectorIterationRecord> iterations)
    {
        Estimate = estimate.ToArray();
        ResidualNorm = residualNorm;
        ErrorEstimate = errorEstimate;
        Status = status;
        Iterations = iterations.ToArray();
    }
}
