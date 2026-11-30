using Hubble.Cosmologia;
using Hubble.Dados;

namespace Hubble;

/// <summary>Média dos resíduos numa faixa de redshift.</summary>
/// <param name="Centro">Centro da faixa (média geométrica das bordas).</param>
/// <param name="Media">Média ponderada (peso 1/σ²) dos resíduos.</param>
/// <param name="Erro">Erro da média: 1/√(soma dos pesos).</param>
/// <param name="Quantas">Supernovas na faixa.</param>
public sealed record MediaNaFaixa(double Centro, double Media, double Erro, int Quantas);

/// <summary>
/// A análise inteira, na ordem do texto: os dados, a lei de Hubble, a idade pelo tempo de Hubble, freando
/// ou acelerando, e a história da expansão. Carrega a cópia congelada uma vez e calcula tudo o que a linha
/// de comando, as figuras e os testes usam.
/// </summary>
public sealed class Analise
{
    /// <summary>Abaixo deste redshift, o movimento próprio das galáxias atrapalha o ajuste dos universos.</summary>
    public const double ZMinimoDistantes = 0.01;

    /// <summary>Bordas das faixas de redshift das médias de resíduos: 15 bordas de 0,01 a 2,3, em escala log.</summary>
    public static readonly double[] BordasDasFaixas = Numerico.Logspace(Math.Log10(0.01), Math.Log10(2.3), 15);

    public Analise(IReadOnlyList<Supernova> medicoes)
    {
        Medicoes = medicoes;
        Supernovas = medicoes.Select(s => s.Cid).Distinct().Count();

        // ---------- 2. Lei de Hubble ----------
        Fluxo = medicoes.Where(s => s.NoFluxoDeHubble).ToArray();
        H0 = LeiDeHubble.Estimar(Fluxo.Select(s => s.Z).ToArray(), Fluxo.Select(s => s.Mu).ToArray(),
            Fluxo.Select(s => s.ErroMu).ToArray());

        // ---------- 4. Freando ou acelerando? ----------
        Distantes = medicoes.Where(s => s.Z > ZMinimoDistantes).ToArray();
        Z = Distantes.Select(s => s.Z).ToArray();
        Mu = Distantes.Select(s => s.Mu).ToArray();
        ErroMu = Distantes.Select(s => s.ErroMu).ToArray();
        var ajuste = new Ajuste(Z, Mu, ErroMu);
        Plano = ajuste.AjustarPlano();
        Comparacoes = ajuste.Comparar(
        [
            ("matéria + energia escura", Plano.Universo),
            ("vazio", Universo.Vazio),
            ("só matéria", Universo.SoMateria),
        ]);

        var vazio = Universo.Vazio.ModuloDistancia(Z, Plano.H0);
        Residuos = Mu.Select((m, i) => m - vazio[i]).ToArray();
        Faixas = MediasPorFaixa(Z, Residuos, ErroMu, BordasDasFaixas);

        // ---------- 5. A idade e a história da expansão ----------
        var universo = Plano.Universo;
        Idade = universo.TempoAte(double.PositiveInfinity, Plano.H0);
        IdadeSoMateria = Universo.SoMateria.TempoAte(double.PositiveInfinity, Plano.H0);
        ZDaVirada = universo.ZDaVirada;
        AceleraHa = universo.TempoAte(ZDaVirada, Plano.H0);
        ZMaisDistante = medicoes.Max(s => s.Z);
        LuzMaisAntiga = universo.TempoAte(ZMaisDistante, Plano.H0);
    }

    public static Analise Carregar() => new(Pantheon.Carregar());

    /// <summary>Médias ponderadas dos resíduos em cada faixa [borda, próxima borda); faixas com menos de 3 supernovas ficam de fora.</summary>
    public static IReadOnlyList<MediaNaFaixa> MediasPorFaixa(IReadOnlyList<double> z, IReadOnlyList<double> residuos,
        IReadOnlyList<double> erros, IReadOnlyList<double> bordas)
    {
        var faixas = new List<MediaNaFaixa>();
        for (var f = 0; f + 1 < bordas.Count; f++)
        {
            var (inicio, fim) = (bordas[f], bordas[f + 1]);
            var dentro = Enumerable.Range(0, z.Count).Where(i => z[i] >= inicio && z[i] < fim).ToArray();
            if (dentro.Length < 3)
            {
                continue;
            }

            var pesos = dentro.Select(i => 1 / (erros[i] * erros[i])).ToArray();
            faixas.Add(new MediaNaFaixa(Math.Sqrt(inicio * fim),
                Numerico.MediaPonderada(dentro.Select(i => residuos[i]).ToArray(), pesos), 1 / Math.Sqrt(pesos.Sum()),
                dentro.Length));
        }

        return faixas;
    }

    // ---------- 1. Os dados ----------
    public IReadOnlyList<Supernova> Medicoes { get; }
    public int Supernovas { get; }

    // ---------- 2. A lei de Hubble ----------
    public IReadOnlyList<Supernova> Fluxo { get; }
    public EstimativaH0 H0 { get; }

    // ---------- 3. Quantos anos tem o universo? ----------
    public double TempoDeHubble => Universo.TempoDeHubble(H0.H0);

    // ---------- 4. Freando ou acelerando? ----------
    public IReadOnlyList<Supernova> Distantes { get; }
    public double[] Z { get; }
    public double[] Mu { get; }
    public double[] ErroMu { get; }
    public AjustePlano Plano { get; }
    public IReadOnlyList<Comparacao> Comparacoes { get; }

    /// <summary>Quanto cada supernova está mais longe (+) ou mais perto (−) do que num universo vazio, em magnitudes.</summary>
    public double[] Residuos { get; }

    public IReadOnlyList<MediaNaFaixa> Faixas { get; }

    // ---------- 5. A idade de verdade e a história da expansão ----------
    public double Idade { get; }
    public double IdadeSoMateria { get; }
    public double Desaceleracao => Plano.Universo.Desaceleracao;
    public double ZDaVirada { get; }

    /// <summary>Há quantos bilhões de anos a expansão passou a acelerar.</summary>
    public double AceleraHa { get; }

    public double ZMaisDistante { get; }
    public double LuzMaisAntiga { get; }
}
