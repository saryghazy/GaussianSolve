namespace GaussianSolver.MathEngine.Numbers;

public sealed class FractionNumeric : INumeric<Fraction>
{
    public static FractionNumeric Instance { get; } = new();
    private FractionNumeric() { }

    public Fraction Zero => Fraction.Zero;
    public Fraction One => Fraction.One;
    public Fraction Add(Fraction left, Fraction right) => left + right;
    public Fraction Subtract(Fraction left, Fraction right) => left - right;
    public Fraction Multiply(Fraction left, Fraction right) => left * right;
    public Fraction Divide(Fraction left, Fraction right) => left / right;
    public Fraction Negate(Fraction value) => -value;
    public Fraction Abs(Fraction value) => value.Numerator.Sign < 0 ? -value : value;
    public bool IsZero(Fraction value) => value.Numerator.IsZero;
    public int Compare(Fraction left, Fraction right) => left.CompareTo(right);
}
