using BaseLibrary.Math;
using System.Numerics;

namespace BaseLibrary.Tests;

public class ComplexCubicRootsTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(1e90)]
    [InlineData(1e-90)]
    public void ComplexRootsAcrossScales(double scale)
    {
        // Oraculo: a mao, multiplicar (x−i)(x−1−2i)(x+2−3i) e trocar x por x/s.
        Check(scale, Complex.ImaginaryOne, new(1, 2), new(-2, 3));
    }

    [Fact]
    public void MultiplicityAndBranchSelection()
    {
        // Oraculo: caso limite, os dois radicandos de Cardano coincidem ou um é zero.
        Complex i = Complex.ImaginaryOne;
        Check(1, i, i, i);
        Check(1, 2 + i, -1 + 2 * i, 2 + i);
        Check(1, 0, 0, 0);
        Check(1, 0, 0, -1);
        Check(1, 1, 2, 3);
        Check(1, -1, (1 + i * System.Math.Sqrt(3)) / 2, (1 - i * System.Math.Sqrt(3)) / 2);
        Check(1, i, i + .0001, i - .0001);
    }

    [Fact]
    public void NonFiniteCoefficientsAreRejected()
    {
        Assert.Throws<ArgumentException>(() => NumericMethods.ComplexCubicRoots(double.NaN, 1, 2));
        Assert.Throws<ArgumentException>(() => NumericMethods.ComplexCubicRoots(1, Complex.Infinity, 2));
        Assert.Throws<ArgumentException>(() => NumericMethods.ComplexCubicRoots(1, 2, new(0, double.NaN)));
    }

    private static void Check(double scale, Complex x, Complex y, Complex z)
    {
        Complex a = -(x + y + z), b = x * y + x * z + y * z, c = -x * y * z;
        var roots = NumericMethods.ComplexCubicRoots(scale * a, scale * scale * b, scale * scale * scale * c);
        // Oraculo: a mao, Viète e substituição em unidades da raiz. Até 50 operações complexas
        // com módulos até 4. A cota de 2e−12 cobre as rotações e o cancelamento na translação.
        Assert.Equal(3, roots.Length);
        var values = roots.Select(root => root / scale).ToList();
        foreach (var root in values)
        {
            var residual = ((root + a) * root + b) * root + c;
            double r = root.Magnitude;
            double norm = ((r + a.Magnitude) * r + b.Magnitude) * r + c.Magnitude;
            Assert.InRange(residual.Magnitude, 0, 2e-12 * (1 + norm));
        }
        var (u, v, w) = (values[0], values[1], values[2]);
        Assert.InRange((u + v + w + a).Magnitude, 0, 2e-12);
        Assert.InRange((u * v + u * w + v * w - b).Magnitude, 0, 2e-12);
        Assert.InRange((u * v * w + c).Magnitude, 0, 2e-12);

        foreach (var expected in new[] { x, y, z })
        {
            var nearest = values.MinBy(root => (root - expected).Magnitude);
            // Na trinca próxima, |f'| ≥ 1e−8. A incerteza de entrada de 1e−15
            // admite 1e−7 na posição, bem abaixo da separação de 1e−4.
            double error = (nearest - expected).Magnitude;
            Assert.InRange(error, 0, x != y && (x - y).Magnitude < .001 ? 1e-7 : 2e-12);
            values.Remove(nearest);
        }
    }
}
