namespace GaussianSolver.MathEngine.Numerical;

public sealed class SecantSolver
{
    public NonlinearSolution Solve(
        Func<double, double> function,
        double firstGuess,
        double secondGuess,
        NonlinearSolverOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(function);
        options ??= new NonlinearSolverOptions();
        options.Validate();
        BisectionSolver.ValidateFinite(firstGuess, nameof(firstGuess));
        BisectionSolver.ValidateFinite(secondGuess, nameof(secondGuess));
        if (firstGuess == secondGuess)
            throw new ArgumentException("Secant initial guesses must be different.");

        var history = new List<IterationRecord>();
        if (!BisectionSolver.TryEvaluate(function, firstGuess, out var firstValue)
            || !BisectionSolver.TryEvaluate(function, secondGuess, out var secondValue))
            return BisectionSolver.Failure(secondGuess, history, NonlinearConvergenceStatus.NumericalInstability);
        if (Math.Abs(firstValue) <= options.Tolerance)
            return BisectionSolver.Finish(firstGuess, firstValue, 0d, NonlinearConvergenceStatus.Converged, history);
        if (Math.Abs(secondValue) <= options.Tolerance)
            return BisectionSolver.Finish(secondGuess, secondValue, 0d, NonlinearConvergenceStatus.Converged, history);

        var error = double.PositiveInfinity;
        for (var iteration = 1; iteration <= options.MaximumIterations; iteration++)
        {
            var denominator = secondValue - firstValue;
            if (!double.IsFinite(denominator))
                return BisectionSolver.Failure(secondGuess, history, NonlinearConvergenceStatus.NumericalInstability);
            if (denominator == 0d)
                return BisectionSolver.Finish(secondGuess, secondValue, double.PositiveInfinity,
                    NonlinearConvergenceStatus.ZeroSecantDenominator, history);

            var next = secondGuess - secondValue * (secondGuess - firstGuess) / denominator;
            if (!double.IsFinite(next) || !BisectionSolver.TryEvaluate(function, next, out var nextValue))
                return BisectionSolver.Failure(secondGuess, history, NonlinearConvergenceStatus.NumericalInstability);

            error = Math.Abs(next - secondGuess);
            history.Add(new IterationRecord(iteration, next, nextValue, error,
                $"Use the secant through ({firstGuess:G17}, f₀) and ({secondGuess:G17}, f₁)."));
            if (Math.Abs(nextValue) <= options.Tolerance || error <= options.Tolerance)
                return BisectionSolver.Finish(next, nextValue, error, NonlinearConvergenceStatus.Converged, history);

            firstGuess = secondGuess;
            firstValue = secondValue;
            secondGuess = next;
            secondValue = nextValue;
        }

        return BisectionSolver.Finish(secondGuess, secondValue, error,
            NonlinearConvergenceStatus.MaximumIterationsReached, history);
    }
}
