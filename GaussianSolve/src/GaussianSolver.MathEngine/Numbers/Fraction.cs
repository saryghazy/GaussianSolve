using System.Globalization;
using System.Numerics;

namespace GaussianSolver.MathEngine.Numbers;

/// <summary>An exact rational number whose denominator is always positive and reduced.</summary>
public readonly struct Fraction : IEquatable<Fraction>, IComparable<Fraction>, IFormattable
{
    private readonly BigInteger _numerator;
    private readonly BigInteger _denominator;

    // A default-initialized struct is the number zero, not an invalid 0/0 value.
    public BigInteger Numerator => _numerator;
    public BigInteger Denominator => _denominator.IsZero ? BigInteger.One : _denominator;

    public static Fraction Zero => new(BigInteger.Zero, BigInteger.One);
    public static Fraction One => new(BigInteger.One, BigInteger.One);

    public Fraction(BigInteger numerator, BigInteger denominator)
    {
        if (denominator.IsZero)
        {
            throw new DivideByZeroException("A fraction denominator cannot be zero.");
        }

        if (denominator.Sign < 0)
        {
            numerator = BigInteger.Negate(numerator);
            denominator = BigInteger.Negate(denominator);
        }

        var gcd = BigInteger.GreatestCommonDivisor(BigInteger.Abs(numerator), denominator);
        _numerator = numerator / gcd;
        _denominator = denominator / gcd;
    }

    public Fraction(BigInteger integer) : this(integer, BigInteger.One) { }

    public static Fraction Parse(string text, IFormatProvider? provider = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        provider ??= CultureInfo.InvariantCulture;
        var value = text.Trim();
        var slash = value.IndexOf('/');

        if (slash >= 0)
        {
            if (slash != value.LastIndexOf('/'))
            {
                throw new FormatException("A fraction must contain at most one '/'.");
            }

            var numerator = BigInteger.Parse(value[..slash].Trim(), NumberStyles.Integer, provider);
            var denominator = BigInteger.Parse(value[(slash + 1)..].Trim(), NumberStyles.Integer, provider);
            return new Fraction(numerator, denominator);
        }

        var numberFormat = NumberFormatInfo.GetInstance(provider);
        var negative = value.StartsWith(numberFormat.NegativeSign, StringComparison.Ordinal);
        var positive = value.StartsWith(numberFormat.PositiveSign, StringComparison.Ordinal);
        if (negative || positive)
            value = value[(negative ? numberFormat.NegativeSign : numberFormat.PositiveSign).Length..];

        var separator = numberFormat.NumberDecimalSeparator;
        var separatorIndex = value.IndexOf(separator, StringComparison.Ordinal);
        if (separatorIndex >= 0 && value.IndexOf(separator, separatorIndex + separator.Length, StringComparison.Ordinal) >= 0)
            throw new FormatException("A decimal number can contain only one decimal separator.");

        var whole = separatorIndex < 0 ? value : value[..separatorIndex];
        var fractional = separatorIndex < 0 ? string.Empty : value[(separatorIndex + separator.Length)..];
        if (whole.Length == 0) whole = "0";
        var digits = whole + fractional;
        if (digits.Length == 0 || digits.Any(character => character is < '0' or > '9'))
            throw new FormatException("The value is not a valid integer, decimal, or fraction.");

        var numeratorValue = BigInteger.Parse(digits, NumberStyles.None, CultureInfo.InvariantCulture);
        if (negative) numeratorValue = BigInteger.Negate(numeratorValue);
        return new Fraction(numeratorValue, BigInteger.Pow(10, fractional.Length));
    }

    public double ToDouble() => (double)Numerator / (double)Denominator;

    public static Fraction operator +(Fraction left, Fraction right) =>
        new(left.Numerator * right.Denominator + right.Numerator * left.Denominator,
            left.Denominator * right.Denominator);

    public static Fraction operator -(Fraction left, Fraction right) =>
        new(left.Numerator * right.Denominator - right.Numerator * left.Denominator,
            left.Denominator * right.Denominator);

    public static Fraction operator *(Fraction left, Fraction right) =>
        new(left.Numerator * right.Numerator, left.Denominator * right.Denominator);

    public static Fraction operator /(Fraction left, Fraction right)
    {
        if (right.Numerator.IsZero)
        {
            throw new DivideByZeroException("Cannot divide a fraction by zero.");
        }

        return new Fraction(left.Numerator * right.Denominator, left.Denominator * right.Numerator);
    }

    public static Fraction operator -(Fraction value) => new(BigInteger.Negate(value.Numerator), value.Denominator);
    public static bool operator ==(Fraction left, Fraction right) => left.Equals(right);
    public static bool operator !=(Fraction left, Fraction right) => !left.Equals(right);
    public static bool operator <(Fraction left, Fraction right) => left.CompareTo(right) < 0;
    public static bool operator >(Fraction left, Fraction right) => left.CompareTo(right) > 0;
    public static bool operator <=(Fraction left, Fraction right) => left.CompareTo(right) <= 0;
    public static bool operator >=(Fraction left, Fraction right) => left.CompareTo(right) >= 0;

    public int CompareTo(Fraction other) =>
        (Numerator * other.Denominator).CompareTo(other.Numerator * Denominator);

    public bool Equals(Fraction other) => Numerator == other.Numerator && Denominator == other.Denominator;
    public override bool Equals(object? obj) => obj is Fraction other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(Numerator, Denominator);

    public override string ToString() => ToString(null, CultureInfo.InvariantCulture);

    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        _ = format;
        _ = formatProvider;
        return Denominator.IsOne ? Numerator.ToString(CultureInfo.InvariantCulture)
            : $"{Numerator.ToString(CultureInfo.InvariantCulture)}/{Denominator.ToString(CultureInfo.InvariantCulture)}";
    }
}
