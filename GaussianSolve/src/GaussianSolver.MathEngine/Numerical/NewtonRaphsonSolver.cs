namespace GaussianSolver.MathEngine.Numerical;

public sealed class NewtonRaphsonSolver
{
    public NonlinearSolution Solve(
        Func<double, double> function,
        Func<double, double> derivative,
        double initialGuess,
        NonlinearSolverOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(function);
        ArgumentNullException.ThrowIfNull(derivative);
        options ??= new NonlinearSolverOptions();
        options.Validate();
        BisectionSolver.ValidateFinite(initialGuess, nameof(initialGuess));

        var history = new List<IterationRecord>();
        if (!BisectionSolver.TryEvaluate(function, initialGuess, out var value))
            return BisectionSolver.Failure(initialGuess, history, NonlinearConvergenceStatus.NumericalInstability);
        if (Math.Abs(value) <= options.Tolerance)
            return BisectionSolver.Finish(initialGuess, value, 0d, NonlinearConvergenceStatus.Converged, history);

        var estimate = initialGuess;
        var error = double.PositiveInfinity;
        for (var iteration = 1; iteration <= options.MaximumIterations; iteration++)
        {
            if (!BisectionSolver.TryEvaluate(derivative, estimate, out var slope))
                return BisectionSolver.Failure(estimate, history, NonlinearConvergenceStatus.NumericalInstability);
            if (Math.Abs(slope) <= options.Tolerance)
                return BisectionSolver.Finish(estimate, value, double.PositiveInfinity,
                    NonlinearConvergenceStatus.ZeroDerivative, history);

            var next = estimate - value / slope;
            if (!double.IsFinite(next) || !BisectionSolver.TryEvaluate(function, next, out var nextValue))
                return BisectionSolver.Failure(estimate, history, NonlinearConvergenceStatus.NumericalInstability);

            error = Math.Abs(next - estimate);
            history.Add(new IterationRecord(iteration, next, nextValue, error,
                $"Apply xₙ₊₁ = xₙ - f(xₙ)/f′(xₙ) at xₙ = {estimate:G17}."));
            estimate = next;
            value = nextValue;
            if (Math.Abs(value) <= options.Tolerance || error <= options.Tolerance)
                return BisectionSolver.Finish(estimate, value, error, NonlinearConvergenceStatus.Converged, history);
        }

        return BisectionSolver.Finish(estimate, value, error,
            NonlinearConvergenceStatus.MaximumIterationsReached, history);
    }
}
