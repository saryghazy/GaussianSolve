namespace GaussianSolver.MathEngine.Numerical;

public sealed record IterationRecord(
    int Number,
    double Estimate,
    double FunctionValue,
    double ErrorEstimate,
    string Description);
