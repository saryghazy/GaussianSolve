using GaussianSolver.MathEngine.LinearAlgebra;
using GaussianSolver.MathEngine.Matrices;
using GaussianSolver.MathEngine.Numbers;

namespace GaussianSolver.MathEngine.Numerical;

/// <summary>Newton's method for square nonlinear systems, using a central-difference Jacobian.</summary>
public sealed class MultivariableNewtonRaphsonSolver
{
    private const double JacobianPivotTolerance = 1e-12;
    private readonly GaussianEliminationSolver<double> _linearSolver =
        new(DoubleNumeric.Instance, JacobianPivotTolerance);

    public MultivariableSolution Solve(
        IReadOnlyList<Func<IReadOnlyList<double>, double>> equations,
        IReadOnlyList<double> initialGuess,
        NonlinearSolverOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(equations);
        ArgumentNullException.ThrowIfNull(initialGuess);
        options ??= new NonlinearSolverOptions();
        options.Validate();
        if (initialGuess.Count == 0 || equations.Count != initialGuess.Count)
            throw new ArgumentException("A square nonlinear system needs the same positive number of equations and variables.");
        if (equations.Any(equation => equation is null))
            throw new ArgumentException("Every system equation must be provided.", nameof(equations));

        var estimate = initialGuess.ToArray();
        if (estimate.Any(value => !double.IsFinite(value)))
            throw new ArgumentOutOfRangeException(nameof(initialGuess), "Initial guesses must be finite.");

        var history = new List<VectorIterationRecord>();
        if (!TryEvaluateSystem(equations, estimate, out var residuals))
            return Finish(estimate, double.PositiveInfinity, double.PositiveInfinity,
                NonlinearConvergenceStatus.NumericalInstability, history);

        var residualNorm = InfinityNorm(residuals);
        if (residualNorm <= options.Tolerance)
            return Finish(estimate, residualNorm, 0d, NonlinearConvergenceStatus.Converged, history);

        var error = double.PositiveInfinity;
        for (var iteration = 1; iteration <= options.MaximumIterations; iteration++)
        {
            if (!TryBuildJacobian(equations, estimate, out var jacobian))
                return Finish(estimate, residualNorm, error, NonlinearConvergenceStatus.NumericalInstability, history);

            var augmented = new double[estimate.Length, estimate.Length + 1];
            for (var row = 0; row < estimate.Length; row++)
            {
                for (var column = 0; column < estimate.Length; column++)
                    augmented[row, column] = jacobian[row, column];
                augmented[row, estimate.Length] = -residuals[row];
            }

            var correction = _linearSolver.Solve(
                new Matrix<double>(augmented, DoubleNumeric.Instance), EliminationForm.ReducedRowEchelonForm);
            if (correction.Kind != LinearSolutionKind.Unique)
                return Finish(estimate, residualNorm, error, NonlinearConvergenceStatus.SingularJacobian, history);

            var delta = correction.ParticularSolution.ToArray();
            var damping = 1d;
            var accepted = false;
            double[] candidate = estimate;
            double[] candidateResiduals = residuals;
            var candidateNorm = residualNorm;

            for (var attempt = 0; attempt < 12; attempt++, damping /= 2d)
            {
                candidate = estimate.Select((value, index) => value + damping * delta[index]).ToArray();
                if (candidate.Any(value => !double.IsFinite(value))) continue;
                if (!TryEvaluateSystem(equations, candidate, out candidateResiduals)) continue;
                candidateNorm = InfinityNorm(candidateResiduals);
                if (candidateNorm < residualNorm || candidateNorm <= options.Tolerance)
                {
                    accepted = true;
                    break;
                }
            }

            if (!accepted)
                return Finish(estimate, residualNorm, error, NonlinearConvergenceStatus.NoProgress, history);

            error = InfinityNorm(estimate.Select((value, index) => candidate[index] - value).ToArray());
            estimate = candidate;
            residuals = candidateResiduals;
            residualNorm = candidateNorm;
            history.Add(new VectorIterationRecord(iteration, estimate.ToArray(), residualNorm, error,
                $"Solve J(xₙ)Δx = -F(xₙ), then apply damping factor {damping:G6}."));

            if (residualNorm <= options.Tolerance || error <= options.Tolerance)
                return Finish(estimate, residualNorm, error, NonlinearConvergenceStatus.Converged, history);
        }

        return Finish(estimate, residualNorm, error,
            NonlinearConvergenceStatus.MaximumIterationsReached, history);
    }

    private static bool TryBuildJacobian(
        IReadOnlyList<Func<IReadOnlyList<double>, double>> equations,
        double[] point,
        out double[,] jacobian)
    {
        var dimension = point.Length;
        jacobian = new double[dimension, dimension];
        for (var column = 0; column < dimension; column++)
        {
            var h = Math.Sqrt(2.2204460492503131e-16) * Math.Max(1d, Math.Abs(point[column]));
            var plus = (double[])point.Clone();
            var minus = (double[])point.Clone();
            plus[column] += h;
            minus[column] -= h;
            if (!TryEvaluateSystem(equations, plus, out var plusValues)
                || !TryEvaluateSystem(equations, minus, out var minusValues))
                return false;

            for (var row = 0; row < dimension; row++)
            {
                jacobian[row, column] = (plusValues[row] - minusValues[row]) / (2d * h);
                if (!double.IsFinite(jacobian[row, column])) return false;
            }
        }

        return true;
    }

    private static bool TryEvaluateSystem(
        IReadOnlyList<Func<IReadOnlyList<double>, double>> equations,
        double[] point,
        out double[] values)
    {
        values = new double[equations.Count];
        var readOnlyPoint = Array.AsReadOnly(point);
        try
        {
            for (var row = 0; row < equations.Count; row++)
            {
                values[row] = equations[row](readOnlyPoint);
                if (!double.IsFinite(values[row])) return false;
            }
            return true;
        }
        catch (ArithmeticException)
        {
            return false;
        }
    }

    private static double InfinityNorm(IEnumerable<double> values) => values.Max(Math.Abs);

    private static MultivariableSolution Finish(double[] estimate, double residualNorm, double error,
        NonlinearConvergenceStatus status, IEnumerable<VectorIterationRecord> history) =>
        new(estimate, residualNorm, error, status, history);
}
