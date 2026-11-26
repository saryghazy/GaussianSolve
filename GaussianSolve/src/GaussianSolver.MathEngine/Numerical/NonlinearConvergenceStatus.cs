namespace GaussianSolver.MathEngine.Numerical;

public enum NonlinearConvergenceStatus
{
    Converged,
    MaximumIterationsReached,
    ZeroDerivative,
    ZeroSecantDenominator,
    SingularJacobian,
    NoProgress,
    NumericalInstability
}
