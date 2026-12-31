using System.Numerics;
using BaseLibrary.Math;
using FluentAssertions;

namespace BaseLibrary.Tests;

/// <summary>
/// E220: <see cref="NumericMethods.PolynomialRoots"/>. Raizes escolhidas a mao, e o polinomio refeito com as raizes
/// devolvidas contra o dado, inclusive com raiz dupla, quase dupla e nula, que e onde a cadeia de falhas de
/// empilhamento cai nos limites (macla 0,46, extrinseca pequena).
/// </summary>
public class NumericMethodsPolynomialRootsTests
{
    [Fact]
    public void RealRootsComeInAscendingOrder()
    {
        // (x-1)(x-2)(x-3)(x-4)
        Complex[] roots = NumericMethods.PolynomialRoots([1, -10, 35, -50, 24]);

        roots.Should().HaveCount(4);
        for (int i = 0; i < 4; i++)
        {
            roots[i].Real.Should().BeApproximately(i + 1, 1e-10);
            roots[i].Imaginary.Should().Be(0);
        }
    }

    [Fact]
    public void ComplexRootsComeAsExactConjugatesWithThePositiveImaginaryPartFirst()
    {
        // x⁴ + x² + 1 = (x² + x + 1)(x² - x + 1)
        Complex[] roots = NumericMethods.PolynomialRoots([1, 0, 1, 0, 1]);

        double height = System.Math.Sqrt(3) / 2;
        Complex[] expected = [new(-0.5, height), new(-0.5, -height), new(0.5, height), new(0.5, -height)];
        for (int i = 0; i < 4; i++)
            Complex.Abs(roots[i] - expected[i]).Should().BeLessThan(1e-12);
        roots[1].Should().Be(Complex.Conjugate(roots[0]));
        roots[3].Should().Be(Complex.Conjugate(roots[2]));
    }

    [Fact]
    public void SmallDoubleRootIsFoundNextToAPairOnTheUnitCircle()
    {
        // (x² + x + 1)(x + 0,01)²
        Complex[] roots = NumericMethods.PolynomialRoots([1, 1.02, 1.0201, 0.0201, 0.0001]);

        Complex[] pair = [.. roots.Where(root => Complex.Abs(root) > 0.5)];
        Complex[] small = [.. roots.Where(root => Complex.Abs(root) < 0.5)];
        pair.Should().HaveCount(2);
        small.Should().HaveCount(2);
        Complex.Abs(pair[0] - new Complex(-0.5, System.Math.Sqrt(3) / 2)).Should().BeLessThan(1e-12);
        foreach (Complex root in small)
            Complex.Abs(root + 0.01).Should().BeLessThan(1e-6);
    }

    [Theory]
    [InlineData(new[] { 1, 0.912, 0.790010, 0.062586, 0.001296 })]
    [InlineData(new[] { 1.0, 0, -2, 0, 1 })]                          // (x² - 1)²: dois pares de raizes duplas
    [InlineData(new[] { 1, 0.5358983848622454, 0.07179676972449082 })] // confluente
    [InlineData(new[] { 2.0, -3, 5, -7, 11, -13 })]                   // grau impar, lider diferente de 1
    [InlineData(new[] { 1, 1, 1, 1e-9, 1e-18 })]                      // raizes de ordens de grandeza muito diferentes
    [InlineData(new[] { 4.0, -6 })]
    public void PolynomialRebuiltFromTheRootsRepeatsTheInput(double[] coefficients)
    {
        Complex[] roots = NumericMethods.PolynomialRoots(coefficients);

        roots.Should().HaveCount(coefficients.Length - 1);
        Complex[] rebuilt = Expand(roots);
        for (int i = 0; i < coefficients.Length; i++)
        {
            double expected = coefficients[i] / coefficients[0];
            rebuilt[i].Real.Should().BeApproximately(expected, 1e-13 * System.Math.Max(1, System.Math.Abs(expected)));
            rebuilt[i].Imaginary.Should().BeApproximately(0, 1e-13);
        }
    }

    [Fact]
    public void TrailingZeroCoefficientsGiveExactZeroRoots()
    {
        // x²(x² + 0,95x + 0,82143)
        Complex[] roots = NumericMethods.PolynomialRoots([1, 0.95, 0.82143, 0, 0]);

        roots.Count(root => root == Complex.Zero).Should().Be(2);
        Complex[] pair = [.. roots.Where(root => root != Complex.Zero)];
        pair[0].Real.Should().BeApproximately(-0.475, 1e-14);
        pair[0].Imaginary.Should().BeApproximately(System.Math.Sqrt(4 * 0.82143 - 0.95 * 0.95) / 2, 1e-14);
    }

    [Fact]
    public void SameInputGivesTheSameRoots()
    {
        double[] coefficients = [1, 0.912, 0.790010, 0.062586, 0.001296];

        NumericMethods.PolynomialRoots(coefficients).Should().Equal(NumericMethods.PolynomialRoots(coefficients));
    }

    [Theory]
    [InlineData(new[] { 1.0 })]
    [InlineData(new double[0])]
    [InlineData(new[] { 0.0, 1, 2 })]
    [InlineData(new[] { 1.0, double.NaN })]
    [InlineData(new[] { 1.0, double.PositiveInfinity, 1 })]
    public void InvalidPolynomialIsRejected(double[] coefficients)
    {
        Action act = () => NumericMethods.PolynomialRoots(coefficients);

        act.Should().Throw<ArgumentException>();
    }

    private static Complex[] Expand(Complex[] roots)
    {
        Complex[] polynomial = [Complex.One];
        foreach (Complex root in roots)
        {
            var next = new Complex[polynomial.Length + 1];
            for (int i = 0; i < polynomial.Length; i++)
            {
                next[i] += polynomial[i];
                next[i + 1] -= root * polynomial[i];
            }
            polynomial = next;
        }
        return polynomial;
    }
}
