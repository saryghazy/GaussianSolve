namespace GaussianSolver.MathEngine.Numerical;

public sealed class NonlinearSolution
{
    public double Estimate { get; }
    public double Residual { get; }
    public double ErrorEstimate { get; }
    public NonlinearConvergenceStatus Status { get; }
    public IReadOnlyList<IterationRecord> Iterations { get; }
    public bool Converged => Status == NonlinearConvergenceStatus.Converged;

    internal NonlinearSolution(
        double estimate,
        double residual,
        double errorEstimate,
        NonlinearConvergenceStatus status,
        IEnumerable<IterationRecord> iterations)
    {
        Estimate = estimate;
        Residual = residual;
        ErrorEstimate = errorEstimate;
        Status = status;
        Iterations = iterations.ToArray();
    }
}
