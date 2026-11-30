using Hubble.Cosmologia;

namespace Hubble.Testes;

/// <summary>Cosmologia com universos de resposta conhecida em fórmula fechada e dados sintéticos.</summary>
public class CosmologiaTestes
{
    private const double H0 = 70;
    private static readonly double Dh = Universo.C / H0; // distância de Hubble, em Mpc

    [Fact]
    public void TempoDeHubble() =>
        Assert.Equal(13.97, Universo.TempoDeHubble(70), 2); // 1/H₀ com H₀ = 70 km/s/Mpc ≈ 14 bilhões de anos

    [Fact]
    public void UniversoVazioTemAIdadeDoTempoDeHubble()
    {
        var th = Universo.TempoDeHubble(H0);
        Assert.Equal(th, Universo.Vazio.TempoAte(double.PositiveInfinity, H0), 9);
        Assert.Equal(th * 0.5 / 1.5, Universo.Vazio.TempoAte(0.5, H0), 9); // t = (1/H₀) z/(1+z)
    }

    [Fact]
    public void SoMateriaTemDoisTercosDoTempoDeHubble()
    {
        var th = Universo.TempoDeHubble(H0);
        Assert.Equal(2.0 / 3 * th, Universo.SoMateria.TempoAte(double.PositiveInfinity, H0), 9);
        Assert.Equal(2.0 / 3 * th * (1 - Math.Pow(2, -1.5)), Universo.SoMateria.TempoAte(1, H0), 9);
    }

    [Fact]
    public void DistanciaNoUniversoVazio()
    {
        // vazio (aberto, Ωk = 1): d_L = (c/H₀) z (1 + z/2)
        double[] zs = [0.01, 0.1, 0.5, 1, 2];
        var mu = Universo.Vazio.ModuloDistancia(zs, H0);
        for (var i = 0; i < zs.Length; i++)
        {
            var dl = Dh * zs[i] * (1 + (zs[i] / 2));
            Assert.Equal((5 * Math.Log10(dl)) + 25, mu[i], 1e-6); // erro do trapézio na grade de 5.000 pontos
        }
    }

    [Fact]
    public void DistanciaNoUniversoSoDeMateria()
    {
        // Einstein-de Sitter: d_L = 2 (c/H₀) (1 + z) (1 − 1/√(1 + z))
        double[] zs = [0.05, 0.5, 2.2];
        var mu = Universo.SoMateria.ModuloDistancia(zs, H0);
        for (var i = 0; i < zs.Length; i++)
        {
            var dl = 2 * Dh * (1 + zs[i]) * (1 - (1 / Math.Sqrt(1 + zs[i])));
            Assert.Equal((5 * Math.Log10(dl)) + 25, mu[i], 1e-6); // erro do trapézio na grade de 5.000 pontos
        }
    }

    [Fact]
    public void UniversoFechadoUsaOSeno()
    {
        // Ωm = 2 (fechado, Ωk = −1): conferido contra a integral direta da distância comóvel
        var fechado = new Universo(2, 0);
        var chi = Numerico.Integrar(z => 1 / fechado.E(z), 0, 1);
        var dl = 2 * Dh * Math.Sin(chi);
        Assert.Equal((5 * Math.Log10(dl)) + 25, fechado.ModuloDistancia([1.0], H0)[0], 1e-6);
    }

    [Fact]
    public void DesaceleracaoEVirada()
    {
        Assert.Equal(0.5, Universo.SoMateria.Desaceleracao);
        var lcdm = Universo.Plano(0.3);
        Assert.Equal(-0.55, lcdm.Desaceleracao, 12);
        Assert.Equal(Math.Cbrt(1.4 / 0.3) - 1, lcdm.ZDaVirada, 12);
        // na virada, a aceleração ä ∝ ΩΛ − Ωm (1+z)³ / 2 é zero
        Assert.Equal(0, lcdm.EnergiaEscura - (lcdm.Materia * Math.Pow(1 + lcdm.ZDaVirada, 3) / 2), 12);
    }

    [Fact]
    public void CorrecaoDoSh0es()
    {
        Assert.Equal(1, LeiDeHubble.Correcao(0));
        Assert.Equal(1 + (0.775 * 0.1) - (1.6425 * 0.01 / 6), LeiDeHubble.Correcao(0.1), 12);
    }

    [Fact]
    public void EstimativaDeH0ComDadosSinteticos()
    {
        // supernovas exatamente na lei de Hubble (com a correção): H₀ volta exato e sem dispersão
        var zs = Numerico.Linspace(0.023, 0.15, 40);
        var mus = zs.Select(z => (5 * Math.Log10(Universo.C * z * LeiDeHubble.Correcao(z) / 73)) + 25).ToArray();
        var estimativa = LeiDeHubble.Estimar(zs, mus, zs.Select(_ => 0.15).ToArray());
        Assert.Equal(73, estimativa.H0, 9);
        Assert.Equal(0, estimativa.Erro, 9);
        Assert.Equal(40, estimativa.Quantas);
    }

    [Fact]
    public void EstimativaDeH0PonderaPelaPrecisao()
    {
        // duas supernovas, uma com H₀ = 60 e erro 0,1, outra com H₀ = 80 e erro 0,2: peso 4 para 1 no log
        double[] zs = [0.05, 0.05];
        var mus = new[] { 60.0, 80.0 }
            .Select(h => (5 * Math.Log10(Universo.C * 0.05 * LeiDeHubble.Correcao(0.05) / h)) + 25).ToArray();
        var estimativa = LeiDeHubble.Estimar(zs, mus, [0.1, 0.2]);
        Assert.Equal(Math.Pow(10, ((4 * Math.Log10(60)) + Math.Log10(80)) / 5), estimativa.H0, 9);
    }

    [Fact]
    public void AjusteRecuperaOUniversoQueGerouOsDados()
    {
        var zs = Numerico.Logspace(-1.9, 0.3, 120);
        var mus = Universo.Plano(0.3).ModuloDistancia(zs, 70);
        var ajuste = new Ajuste(zs, mus, zs.Select(_ => 0.1).ToArray());

        var plano = ajuste.AjustarPlano();
        Assert.Equal(70, plano.H0, 1);
        Assert.Equal(0.3, plano.Materia, 2);
        Assert.True(plano.Qui2 < 0.01);
        Assert.InRange(plano.ErroMateria, 0.005, 0.08);

        var comparacoes = ajuste.Comparar([("certo", Universo.Plano(0.3)), ("vazio", Universo.Vazio)]);
        Assert.Equal(70, comparacoes[0].H0, 3);
        Assert.True(comparacoes[1].Qui2 > 100 * comparacoes[0].Qui2 + 1);
    }

    [Fact]
    public void MediasPorFaixa()
    {
        double[] z = [0.011, 0.012, 0.013, 0.5, 0.6, 0.7, 0.8, 0.9];
        double[] residuo = [1, 2, 3, 0, 0, 0, 1, 1];
        double[] erro = [1, 1, 1, 1, 1, 1, 1, 1];
        var faixas = Analise.MediasPorFaixa(z, residuo, erro, [0.01, 0.02, 0.1, 1]);

        Assert.Equal(2, faixas.Count); // a faixa 0,02–0,1 está vazia
        Assert.Equal(Math.Sqrt(0.01 * 0.02), faixas[0].Centro, 12);
        Assert.Equal(2, faixas[0].Media, 12);
        Assert.Equal(1 / Math.Sqrt(3), faixas[0].Erro, 12);
        Assert.Equal(0.4, faixas[1].Media, 12);
        Assert.Equal(5, faixas[1].Quantas);
    }
}
