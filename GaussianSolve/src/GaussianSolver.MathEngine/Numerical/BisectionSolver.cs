namespace GaussianSolver.MathEngine.Numerical;

public sealed class BisectionSolver
{
    public NonlinearSolution Solve(
        Func<double, double> function,
        double lowerBound,
        double upperBound,
        NonlinearSolverOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(function);
        options ??= new NonlinearSolverOptions();
        options.Validate();
        ValidateFinite(lowerBound, nameof(lowerBound));
        ValidateFinite(upperBound, nameof(upperBound));
        if (lowerBound >= upperBound)
            throw new ArgumentException("The initial interval must have lowerBound < upperBound.");

        var history = new List<IterationRecord>();
        if (!TryEvaluate(function, lowerBound, out var lowerValue)
            || !TryEvaluate(function, upperBound, out var upperValue))
            return Failure((lowerBound + upperBound) / 2d, history, NonlinearConvergenceStatus.NumericalInstability);

        if (Math.Abs(lowerValue) <= options.Tolerance)
            return Finish(lowerBound, lowerValue, 0d, NonlinearConvergenceStatus.Converged, history);
        if (Math.Abs(upperValue) <= options.Tolerance)
            return Finish(upperBound, upperValue, 0d, NonlinearConvergenceStatus.Converged, history);
        if (Math.Sign(lowerValue) == Math.Sign(upperValue))
            throw new ArgumentException("Bisection requires function values with opposite signs at the interval endpoints.");

        var estimate = 0d;
        var value = 0d;
        var error = double.PositiveInfinity;
        for (var iteration = 1; iteration <= options.MaximumIterations; iteration++)
        {
            estimate = lowerBound + (upperBound - lowerBound) / 2d;
            error = (upperBound - lowerBound) / 2d;
            if (!TryEvaluate(function, estimate, out value))
                return Failure(estimate, history, NonlinearConvergenceStatus.NumericalInstability);

            history.Add(new IterationRecord(iteration, estimate, value, error,
                $"Halve [{lowerBound:G17}, {upperBound:G17}] and evaluate the midpoint."));
            if (Math.Abs(value) <= options.Tolerance || error <= options.Tolerance)
                return Finish(estimate, value, error, NonlinearConvergenceStatus.Converged, history);

            if (Math.Sign(value) == Math.Sign(lowerValue))
            {
                lowerBound = estimate;
                lowerValue = value;
            }
            else
            {
                upperBound = estimate;
                upperValue = value;
            }
        }

        return Finish(estimate, value, error, NonlinearConvergenceStatus.MaximumIterationsReached, history);
    }

    internal static bool TryEvaluate(Func<double, double> function, double x, out double value)
    {
        try
        {
            value = function(x);
            return double.IsFinite(value);
        }
        catch (ArithmeticException)
        {
            value = double.NaN;
            return false;
        }
    }

    internal static NonlinearSolution Finish(double estimate, double functionValue, double error,
        NonlinearConvergenceStatus status, IEnumerable<IterationRecord> history) =>
        new(estimate, Math.Abs(functionValue), error, status, history);

    internal static NonlinearSolution Failure(double estimate, IEnumerable<IterationRecord> history,
        NonlinearConvergenceStatus status) =>
        new(estimate, double.PositiveInfinity, double.PositiveInfinity, status, history);

    internal static void ValidateFinite(double value, string parameterName)
    {
        if (!double.IsFinite(value)) throw new ArgumentOutOfRangeException(parameterName, "The value must be finite.");
    }
}
