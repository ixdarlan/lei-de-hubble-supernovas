using Hubble.Graficos;
using SkiaSharp;
using static Hubble.Formatacao.NumeroBr;

namespace Hubble.Testes;

/// <summary>Carrega a cópia congelada uma vez para todos os testes de resultados.</summary>
public sealed class AnaliseCompartilhada
{
    public Analise Analise { get; } = Analise.Carregar();
}

/// <summary>
/// Os números que o README afirma, recalculados a partir da cópia congelada dos dados e comparados no
/// formato em que aparecem no texto. Se uma mudança no código alterar um resultado publicado, estes
/// testes falham e mostram qual.
/// </summary>
public class ResultadosTestes(AnaliseCompartilhada compartilhada) : IClassFixture<AnaliseCompartilhada>
{
    private readonly Analise _a = compartilhada.Analise;

    [Fact]
    public void Dados()
    {
        Assert.Equal("1.701", Br(_a.Medicoes.Count)); // "1.701 medições públicas de supernovas"
        Assert.Equal("1.543", Br(_a.Supernovas));
        Assert.Equal(77, _a.Medicoes.Count(s => s.Calibradora));
    }

    [Fact]
    public void LeiDeHubble()
    {
        Assert.Equal(277, _a.H0.Quantas); // "as 277 supernovas do fluxo de Hubble"
        Assert.Equal("0,023", Br(_a.Fluxo.Min(s => s.Z), 3));
        Assert.Equal("0,149", Br(_a.Fluxo.Max(s => s.Z), 3)); // "(0,023 < z < 0,15)"
        Assert.Equal("73,2", Br(_a.H0.H0, 1)); // "73,2 km/s por megaparsec"
        Assert.Equal("0,2", Br(_a.H0.Erro, 1));
        // "uma galáxia a 326 milhões de anos-luz (100 Mpc) se afasta a cerca de 7.300 km/s": arredondado à centena
        var a100Mpc = 100 * _a.H0.H0;
        Assert.Equal("7.300", Br(Math.Round(a100Mpc / 100) * 100));
    }

    [Fact]
    public void TempoDeHubble() => Assert.Equal("13,4", Br(_a.TempoDeHubble, 1));

    [Fact]
    public void FreandoOuAcelerando()
    {
        Assert.Equal("1.590", Br(_a.Z.Length)); // "as 1.590 supernovas com z > 0,01"
        Assert.Equal("0,35", Br(_a.Plano.Materia, 2)); // "aqui, 0,35"
        Assert.Equal("0,02", Br(_a.Plano.ErroMateria, 2));
        Assert.Equal("65", Br(100 * _a.Plano.EnergiaEscura)); // "cerca de 65% do universo"
        Assert.Equal("73,0", Br(_a.Plano.H0, 1));

        var tabela = _a.Comparacoes.Select(c => (c.Nome, Br(c.Qui2, 1), Br(c.H0, 1))).ToArray();
        Assert.Equal(
        [
            ("matéria + energia escura", "684,6", "73,0"),
            ("vazio", "721,1", "71,2"),
            ("só matéria", "1.336,9", "67,4"),
        ], tabela);
        var melhor = _a.Comparacoes[0].Qui2;
        Assert.Equal("36,5", Br(_a.Comparacoes[1].Qui2 - melhor, 1));
        Assert.Equal("652,3", Br(_a.Comparacoes[2].Qui2 - melhor, 1));
    }

    [Fact]
    public void IdadeEHistoria()
    {
        Assert.Equal("12,4", Br(_a.Idade, 1)); // "cerca de 12,4 bilhões de anos"
        Assert.Equal("8,9", Br(_a.IdadeSoMateria, 1)); // "teria só 8,9 bilhões"
        Assert.Equal("−0,48", Br(_a.Desaceleracao, 2));
        Assert.Equal("0,55", Br(_a.ZDaVirada, 2));
        Assert.Equal("5,1", Br(_a.AceleraHa, 1)); // "começou há uns 5 bilhões de anos"
        Assert.Equal("2,26", Br(_a.ZMaisDistante, 2));
        Assert.Equal("9,8", Br(_a.LuzMaisAntiga, 1));
    }

    [Fact]
    public void HistoriaDaFiguraBateComAIntegral()
    {
        // a curva da figura (trapézio numa grade em a) e a idade (integral adaptativa) contam a mesma história
        var escala = Hubble.Cosmologia.Numerico.Linspace(1e-4, 1, 2000);
        var idade = Figuras.IdadeNoFatorDeEscala(escala, _a.Plano);
        Assert.Equal(_a.Idade, idade[^1], 2);
    }

    [Fact]
    public void RelatorioTrazOsNumerosDoReadme()
    {
        var texto = Relatorio.Texto(_a);
        Assert.Contains("1.701 medições de 1.543 supernovas", texto);
        Assert.Contains("277 supernovas entre z = 0,023 e 0,149", texto);
        Assert.Contains("H₀ = 73,2 ± 0,2 km/s por megaparsec", texto);
        Assert.Contains("Tempo de Hubble: 13,4 bilhões de anos", texto);
        Assert.Contains("Fração de matéria: 0,35 ± 0,02  →  energia escura: 0,65", texto);
        Assert.Contains("Idade do universo (matéria + energia escura): 12,4 bilhões de anos", texto);
        Assert.Contains("A aceleração começou em z = 0,55, há 5,1 bilhões de anos", texto);
    }

    [Fact]
    public void FigurasSaemNosDoisTemasComOTamanhoOriginal()
    {
        var pasta = Directory.CreateTempSubdirectory("figuras-").FullName;
        var salvas = Figuras.DesenharTodas(_a, pasta);
        Assert.Equal(6, salvas.Count);
        var tamanhos = new Dictionary<string, (int, int)>
        {
            ["lei-de-hubble"] = (1392, 996),
            ["aceleracao"] = (1464, 1025),
            ["historia"] = (1464, 1025),
        };
        foreach (var nome in Figuras.Nomes)
        {
            foreach (var tema in new[] { "claro", "escuro" })
            {
                using var imagem = SKBitmap.Decode(Path.Combine(pasta, $"{nome}-{tema}.png"));
                Assert.NotNull(imagem);
                Assert.Equal(tamanhos[nome], (imagem.Width, imagem.Height));
            }
        }
    }
}
