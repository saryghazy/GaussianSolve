using System.Numerics;
using GaussianSolver.MathEngine.Numbers;

namespace GaussianSolver.MathEngine.Tests;

public sealed class FractionTests
{
    [Fact]
    public void Constructor_ReducesAndNormalizesDenominator()
    {
        Assert.Equal(new Fraction(2, 3), new Fraction(-8, -12));
        Assert.Equal(new Fraction(-2, 3), new Fraction(8, -12));
    }

    [Fact]
    public void Arithmetic_RemainsExactForLargeIntegers()
    {
        var large = BigInteger.Parse("100000000000000000000000000000000000000");
        var left = new Fraction(large, 3);
        var right = new Fraction(1, 3);

        Assert.Equal(new Fraction(large + 1, 3), left + right);
        Assert.Equal(new Fraction(large - 1, 3), left - right);
        Assert.Equal(new Fraction(large, 9), left * right);
    }

    [Fact]
    public void DivideByZero_Throws()
    {
        Assert.Throws<DivideByZeroException>(() => _ = Fraction.One / Fraction.Zero);
        Assert.Throws<DivideByZeroException>(() => _ = new Fraction(1, 0));
    }

    [Fact]
    public void DefaultValue_IsZero()
    {
        Assert.Equal(Fraction.Zero, default(Fraction));
        Assert.Equal("0", default(Fraction).ToString());
    }

    [Fact]
    public void Parse_PreservesDecimalsBeyondDecimalTypePrecision()
    {
        var fraction = Fraction.Parse("0." + new string('0', 29) + "1");

        Assert.Equal(BigInteger.One, fraction.Numerator);
        Assert.Equal(BigInteger.Pow(10, 30), fraction.Denominator);
    }

    [Theory]
    [InlineData("0.125", "1/8")]
    [InlineData("-12.50", "-25/2")]
    [InlineData("4/6", "2/3")]
    [InlineData("7", "7")]
    public void Parse_ConvertsDecimalAndRationalTextExactly(string input, string expected)
    {
        Assert.Equal(expected, Fraction.Parse(input).ToString());
    }
}
