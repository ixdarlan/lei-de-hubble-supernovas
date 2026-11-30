using Hubble.Cosmologia;

namespace Hubble.Testes;

/// <summary>As ferramentas numéricas, com funções de resposta conhecida.</summary>
public class NumericoTestes
{
    [Fact]
    public void LinspaceIncluiAsPontas()
    {
        var pontos = Numerico.Linspace(0, 1, 5);
        Assert.Equal([0, 0.25, 0.5, 0.75, 1], pontos);
    }

    [Fact]
    public void LogspaceEspacaNoLogaritmo()
    {
        var pontos = Numerico.Logspace(-2, 1, 4);
        Assert.Equal([0.01, 0.1, 1, 10], pontos.Select(p => Math.Round(p, 12)));
    }

    [Theory]
    [InlineData(0.5, 5)]
    [InlineData(1.25, 12.5)]
    [InlineData(-3, 0)] // antes da grade: valor da ponta
    [InlineData(9, 20)] // depois da grade: valor da ponta
    public void InterpolacaoLinear(double x, double esperado)
    {
        double[] xs = [0, 1, 2];
        double[] ys = [0, 10, 20];
        Assert.Equal(esperado, Numerico.Interpolar(x, xs, ys), 12);
    }

    [Fact]
    public void TrapezioEhExatoParaRetas()
    {
        var xs = Numerico.Linspace(0, 2, 11);
        var acumulado = Numerico.TrapezioAcumulado(xs.Select(x => (3 * x) + 1).ToArray(), xs);
        Assert.Equal(0, acumulado[0]);
        for (var i = 0; i < xs.Length; i++)
        {
            Assert.Equal((1.5 * xs[i] * xs[i]) + xs[i], acumulado[i], 12);
        }
    }

    [Fact]
    public void MediaPonderada() => Assert.Equal(2.5, Numerico.MediaPonderada([1, 3], [1, 3]), 12);

    [Fact]
    public void IntegralDeFuncoesConhecidas()
    {
        Assert.Equal(2, Numerico.Integrar(Math.Sin, 0, Math.PI), 12);
        Assert.Equal(2.0 / 3, Numerico.Integrar(Math.Sqrt, 0, 1), 10); // derivada infinita em 0
        Assert.Equal(Math.Log(5), Numerico.Integrar(x => 1 / x, 1, 5), 12);
    }

    [Fact]
    public void NelderMeadAchaOMinimoDeUmaParabola()
    {
        var minimo = Numerico.NelderMead(p => Math.Pow(p[0] - 3, 2) + (10 * Math.Pow(p[1] + 1, 2)), [0.5, 0.5]);
        Assert.Equal(3, minimo.X[0], 2);
        Assert.Equal(-1, minimo.X[1], 2);
        Assert.True(minimo.Valor < 1e-4);
    }

    [Fact]
    public void NelderMeadNaFuncaoDeRosenbrock()
    {
        var minimo = Numerico.NelderMead(
            p => Math.Pow(1 - p[0], 2) + (100 * Math.Pow(p[1] - (p[0] * p[0]), 2)), [-1.2, 1], 1e-8, 1e-8);
        Assert.Equal(1, minimo.X[0], 4);
        Assert.Equal(1, minimo.X[1], 4);
    }

    [Fact]
    public void BrentAchaOMinimoDentroDoIntervalo()
    {
        var minimo = Numerico.MinimizarNoIntervalo(x => Math.Pow(x - 2, 2) + 1, 0, 5);
        Assert.Equal(2, minimo.X[0], 4);
        Assert.Equal(1, minimo.Valor, 8);
    }

    [Fact]
    public void BrentParaNaBordaQuandoOMinimoEstaFora()
    {
        var minimo = Numerico.MinimizarNoIntervalo(x => x, 1, 4);
        Assert.Equal(1, minimo.X[0], 3);
    }
}
