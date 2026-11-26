namespace GaussianSolver.MathEngine.Numerical;

public sealed record VectorIterationRecord(
    int Number,
    IReadOnlyList<double> Estimate,
    double ResidualNorm,
    double ErrorEstimate,
    string Description);
