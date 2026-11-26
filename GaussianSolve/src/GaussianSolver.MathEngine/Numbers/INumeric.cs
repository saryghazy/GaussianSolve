namespace GaussianSolver.MathEngine.Numbers;

/// <summary>Operations required by generic matrix and solver algorithms.</summary>
public interface INumeric<T>
{
    T Zero { get; }
    T One { get; }
    T Add(T left, T right);
    T Subtract(T left, T right);
    T Multiply(T left, T right);
    T Divide(T left, T right);
    T Negate(T value);
    T Abs(T value);
    bool IsZero(T value);
    int Compare(T left, T right);
}
