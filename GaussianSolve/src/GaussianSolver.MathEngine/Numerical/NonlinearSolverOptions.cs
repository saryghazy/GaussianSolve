namespace GaussianSolver.MathEngine.Numerical;

public sealed record NonlinearSolverOptions(double Tolerance = 1e-8, int MaximumIterations = 100)
{
    public void Validate()
    {
        if (!double.IsFinite(Tolerance) || Tolerance <= 0d)
            throw new ArgumentOutOfRangeException(nameof(Tolerance), "Tolerance must be a finite positive number.");
        if (MaximumIterations < 1)
            throw new ArgumentOutOfRangeException(nameof(MaximumIterations), "At least one iteration is required.");
    }
}
