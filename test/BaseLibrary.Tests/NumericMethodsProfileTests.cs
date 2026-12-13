using FluentAssertions;
using BaseLibrary.Math;

namespace BaseLibrary.Tests;

/// <summary>
/// E356: as tres pecas numericas do perfil do chi2 (cruzamento de nivel, superficie quadratica e contorno) contra
/// dado de forma conhecida, em que a resposta e analitica.
/// </summary>
public class NumericMethodsProfileTests
{
    [Fact]
    public void LevelCrossings_OfAnExactParabola_ShouldFallAtOneAndTwoSigma()
    {
        // Oraculo: NumericMethodsProfileTests, analitico: ΔS = ((x − 3)/σ)² cruza 1 em 3 ± σ e 3.84 em 3 ± 1.96σ
        const double sigma = 0.37, center = 3.0;
        double[] xs = NumericMethods.Linspace(center - 3 * sigma, center + 3 * sigma, 13);
        double[] ys = xs.Select(x => (x - center) * (x - center) / (sigma * sigma)).ToArray();

        double[] at1 = NumericMethods.LevelCrossings(xs, ys, 1.0);
        double[] at95 = NumericMethods.LevelCrossings(xs, ys, 1.959963984540054 * 1.959963984540054);

        at1.Should().HaveCount(2);
        at1[0].Should().BeApproximately(center - sigma, 1e-12);
        at1[1].Should().BeApproximately(center + sigma, 1e-12);
        at95.Should().HaveCount(2);
        at95[0].Should().BeApproximately(center - 1.959963984540054 * sigma, 1e-12);
        at95[1].Should().BeApproximately(center + 1.959963984540054 * sigma, 1e-12);
    }

    [Fact]
    public void LevelCrossings_WithUnevenSpacingAndOnlyTwoPoints_ShouldStayExactForParabolaAndLinearForALine()
    {
        // Oraculo: NumericMethodsProfileTests, analitico: y = 2x² − 1 cruza 0 em ±1/√2; a reta y = x cruza 0.5 em 0.5
        double[] xs = { -1.3, -0.9, -0.2, 0.15, 0.8, 1.4 };
        double[] ys = xs.Select(x => 2 * x * x - 1).ToArray();
        double[] roots = NumericMethods.LevelCrossings(xs, ys, 0.0);
        roots.Should().HaveCount(2);
        roots[0].Should().BeApproximately(-1 / System.Math.Sqrt(2), 1e-12);
        roots[1].Should().BeApproximately(1 / System.Math.Sqrt(2), 1e-12);

        NumericMethods.LevelCrossings(new[] { 0.0, 1.0 }, new[] { 0.0, 1.0 }, 0.5).Should().Equal(0.5);
    }

    [Fact]
    public void LevelCrossings_ShouldCountAPointOnTheLevelOnce_AndSkipIntervalsTouchingNaN()
    {
        // Oraculo: NumericMethodsProfileTests, definicao: ponto no nivel e cruzamento; NaN corta a curva
        double[] xs = { 0, 1, 2, 3, 4 };
        NumericMethods.LevelCrossings(xs, new[] { 2.0, 1.0, 0.0, 1.0, 2.0 }, 1.0).Should().Equal(1.0, 3.0);
        NumericMethods.LevelCrossings(xs, new[] { 0.0, double.NaN, 2.0, 0.0, 0.0 }, 1.0).Should().HaveCount(1);
        NumericMethods.LevelCrossings(xs, new[] { 3.0, 3.0, 3.0, 3.0, 3.0 }, 1.0).Should().BeEmpty();
    }

    [Fact]
    public void FitQuadraticSurface_OfAnExactQuadratic_ShouldRecoverTheHessianTheGradientAndTheVertex()
    {
        // Oraculo: NumericMethodsProfileTests, analitico: z = 4 + ½(2(x−1)² + 2·0.6(x−1)(y+2) + 0.5(y+2)²), vertice (1, −2)
        const double hxx = 2.0, hxy = 0.6, hyy = 0.5;
        var x = new List<double>();
        var y = new List<double>();
        var z = new List<double>();
        foreach (double u in NumericMethods.Linspace(-1, 3, 7))
        {
            foreach (double v in NumericMethods.Linspace(-5, 1, 5))
            {
                double dx = u - 1, dy = v + 2;
                x.Add(u);
                y.Add(v);
                z.Add(4 + 0.5 * (hxx * dx * dx + 2 * hxy * dx * dy + hyy * dy * dy));
            }
        }

        NumericMethods.QuadraticSurface fit = NumericMethods.FitQuadraticSurface(x.ToArray(), y.ToArray(), z.ToArray());

        fit.Hxx.Should().BeApproximately(hxx, 1e-10);
        fit.Hxy.Should().BeApproximately(hxy, 1e-10);
        fit.Hyy.Should().BeApproximately(hyy, 1e-10);
        fit.Vertex.X.Should().BeApproximately(1, 1e-10);
        fit.Vertex.Y.Should().BeApproximately(-2, 1e-10);
        fit.Evaluate(1, -2).Should().BeApproximately(4, 1e-10);
    }

    [Fact]
    public void FitQuadraticSurface_WithFewerThanSixPoints_ShouldRefuse()
    {
        Action fit = () => NumericMethods.FitQuadraticSurface(new double[5], new double[5], new double[5]);
        fit.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Contours_OfALinearField_ShouldLieExactlyOnTheLevelLine()
    {
        // Oraculo: NumericMethodsProfileTests, analitico: z = x + 2y; a interpolacao linear na aresta e exata
        double[] xs = NumericMethods.Linspace(-1, 1, 9);
        double[] ys = NumericMethods.Linspace(-1, 1, 7);
        var z = new double[xs.Length, ys.Length];
        for (int i = 0; i < xs.Length; i++)
            for (int j = 0; j < ys.Length; j++)
                z[i, j] = xs[i] + 2 * ys[j];

        NumericMethods.ContourSegment[] segments = NumericMethods.Contours(xs, ys, z, 0.3);

        segments.Should().NotBeEmpty();
        foreach (var s in segments)
        {
            (s.X1 + 2 * s.Y1).Should().BeApproximately(0.3, 1e-12);
            (s.X2 + 2 * s.Y2).Should().BeApproximately(0.3, 1e-12);
        }
    }

    [Fact]
    public void Contours_OfACircle_ShouldCloseAroundTheCenterAtTheRadius()
    {
        // Oraculo: NumericMethodsProfileTests, analitico: z = x² + y², nivel r²; o erro da aresta linear e menor que h²/r
        const double r = 0.7;
        double[] xs = NumericMethods.Linspace(-1, 1, 41);
        double h = xs[1] - xs[0];
        var z = new double[xs.Length, xs.Length];
        for (int i = 0; i < xs.Length; i++)
            for (int j = 0; j < xs.Length; j++)
                z[i, j] = xs[i] * xs[i] + xs[j] * xs[j];

        NumericMethods.ContourSegment[] segments = NumericMethods.Contours(xs, xs, z, r * r);

        segments.Length.Should().BeGreaterThan(40);
        foreach (var s in segments)
        {
            System.Math.Sqrt(s.X1 * s.X1 + s.Y1 * s.Y1).Should().BeApproximately(r, h * h / r);
            System.Math.Sqrt(s.X2 * s.X2 + s.Y2 * s.Y2).Should().BeApproximately(r, h * h / r);
        }
        // Fechada: cada ponta de segmento e ponta de outro.
        var ends = segments.SelectMany(s => new[] { (s.X1, s.Y1), (s.X2, s.Y2) })
            .Select(p => (System.Math.Round(p.Item1, 9), System.Math.Round(p.Item2, 9)))
            .GroupBy(p => p).Select(g => g.Count());
        ends.Should().OnlyContain(c => c == 2);
    }

    [Fact]
    public void Contours_ShouldSkipCellsWithNaN_AndSplitASaddleByTheCenter()
    {
        // Oraculo: NumericMethodsProfileTests, definicao: cela com NaN nao da segmento; sela com centro acima da dois
        double[] xs = { 0, 1 };
        NumericMethods.Contours(xs, xs, new double[,] { { 0, double.NaN }, { 2, 2 } }, 1).Should().BeEmpty();
        // Cantos 0 (0,0)=2 e 2 (1,1)=2 acima, 1 (1,0)=0 e 3 (0,1)=0 abaixo, centro 1 >= 1: os cantos de baixo isolados.
        var saddle = NumericMethods.Contours(xs, xs, new double[,] { { 2, 0 }, { 0, 2 } }, 1);
        saddle.Should().HaveCount(2);
    }
}
