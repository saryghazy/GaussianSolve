namespace GaussianSolver.MathEngine.Numbers;

public sealed class DoubleNumeric : INumeric<double>
{
    public static DoubleNumeric Instance { get; } = new();
    private DoubleNumeric() { }

    public double Zero => 0d;
    public double One => 1d;
    public double Add(double left, double right) => EnsureFinite(EnsureFinite(left) + EnsureFinite(right));
    public double Subtract(double left, double right) => EnsureFinite(EnsureFinite(left) - EnsureFinite(right));
    public double Multiply(double left, double right) => EnsureFinite(EnsureFinite(left) * EnsureFinite(right));

    public double Divide(double left, double right)
    {
        EnsureFinite(left);
        EnsureFinite(right);

        if (right == 0d)
        {
            throw new DivideByZeroException("Cannot divide by zero.");
        }

        return EnsureFinite(left / right);
    }

    public double Negate(double value) => EnsureFinite(-EnsureFinite(value));
    public double Abs(double value) => Math.Abs(EnsureFinite(value));
    public bool IsZero(double value) => EnsureFinite(value) == 0d;
    public int Compare(double left, double right) => EnsureFinite(left).CompareTo(EnsureFinite(right));

    private static double EnsureFinite(double value) => double.IsFinite(value)
        ? value
        : throw new ArithmeticException("Numeric operations require finite values.");
}
