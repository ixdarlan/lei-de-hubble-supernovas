using Hubble.Cosmologia;
using SkiaSharp;
using static Hubble.Formatacao.NumeroBr;

namespace Hubble.Graficos;

/// <summary>
/// As três figuras da análise. Cada uma é desenhada nos dois temas e salva em
/// figuras/&lt;nome&gt;-claro.png e figuras/&lt;nome&gt;-escuro.png. As medidas (em pixels, a 160 dpi)
/// reproduzem as figuras originais, feitas em Matplotlib.
/// </summary>
public static class Figuras
{
    public static readonly IReadOnlyList<string> Nomes = ["lei-de-hubble", "aceleracao", "historia"];

    public static IReadOnlyList<string> DesenharTodas(Analise a, string? pasta = null)
    {
        pasta ??= Caminhos.Figuras;
        var salvas = new List<string>();
        foreach (var tema in Tema.Todos)
        {
            salvas.Add(Salvar(pasta, "lei-de-hubble", LeiDeHubble(a, tema), tema));
            salvas.Add(Salvar(pasta, "aceleracao", Aceleracao(a, tema), tema));
            salvas.Add(Salvar(pasta, "historia", Historia(a, tema), tema));
        }

        return salvas;
    }

    private static string Salvar(string pasta, string nome, Figura figura, Tema tema)
    {
        using (figura)
        {
            var caminho = Path.Combine(pasta, $"{nome}-{tema.Nome}.png");
            figura.Salvar(caminho);
            return caminho;
        }
    }

    /// <summary>Arredonda para a dezena mais próxima (empate para o par, como o round do NumPy).</summary>
    private static double Dezena(double valor) => Math.Round(valor / 10, MidpointRounding.ToEven) * 10;

    // ---------- 2. A lei de Hubble ----------

    public static Figura LeiDeHubble(Analise a, Tema t)
    {
        var h0 = a.H0.H0;
        var zCurva = Numerico.Linspace(0, 0.155, 200);
        var dCurva = zCurva.Select(z => Universo.C * z * Cosmologia.LeiDeHubble.Correcao(z) / h0).ToArray();
        var vCurva = zCurva.Select(Cosmologia.LeiDeHubble.Velocidade).ToArray();
        var distancias = a.Fluxo.Select(s => Cosmologia.LeiDeHubble.DistanciaMpc(s.Mu)).ToArray();

        var fig = new Figura(1392, 996, t);
        var ax = new Eixos(fig, new SKRect(228, 146, 1343, 810), new Escala(0, 720), new Escala(0, 48000));
        var xs = Enumerable.Range(0, 8).Select(i => 100.0 * i).ToArray();
        var ys = Enumerable.Range(0, 5).Select(i => 10000.0 * i).ToArray();
        ax.Grade(xs, ys);
        ax.Linha(dCurva, vCurva, t.Laranja);
        ax.Pontos(distancias, a.Fluxo.Select(s => Cosmologia.LeiDeHubble.Velocidade(s.Z)).ToArray(), 30, t.Azul,
            borda: t.Fundo, larguraBorda: 1.2);
        ax.Moldura();

        ax.AnotarDeslocado($"H₀ = {Br(h0, 1)} km/s por megaparsec:\ncada 1 Mpc a mais, {Br(h0)} km/s mais rápido",
            (dCurva[150], vCurva[150]), (-250, 25), Horizontal.Esquerda, Vertical.Base, 10.5);

        ax.MarcasX(xs.Select(v => (v, Automatico(v))));
        ax.MarcasY(ys.Select(v => (v, Automatico(v))));
        ax.NomeX("distância (megaparsecs · 1 Mpc ≈ 3,26 milhões de anos-luz)");
        ax.NomeY("velocidade de afastamento (km/s)");
        ax.Legenda(
        [
            new ItemLinha($"lei de Hubble com H₀ = {Br(h0, 1)}", t.Laranja),
            new ItemPonto("supernovas", t.Azul, 30, t.Fundo, 1.2),
        ], Ancora.InferiorDireita);
        ax.Titulo("Quanto mais longe, mais rápido se afasta",
            $"{a.Fluxo.Count} supernovas entre {Br(Dezena(distancias.Min()))} e {Br(Dezena(distancias.Max()))} " +
            "megaparsecs de distância");
        fig.Fonte("Dados: Pantheon+ (Scolnic et al. 2022; Brout et al. 2022), distâncias calibradas pelo SH0ES");
        return fig;
    }

    // ---------- 4. Freando ou acelerando? ----------

    public static Figura Aceleracao(Analise a, Tema t)
    {
        var h0 = a.Plano.H0;
        var zModelo = Numerico.Logspace(Math.Log10(0.01), Math.Log10(2.3), 300);
        var vazio = Universo.Vazio.ModuloDistancia(zModelo, h0);
        var lcdm = a.Plano.Universo.ModuloDistancia(zModelo, h0).Select((m, i) => m - vazio[i]).ToArray();
        var materia = Universo.SoMateria.ModuloDistancia(zModelo, h0).Select((m, i) => m - vazio[i]).ToArray();

        var fig = new Figura(1464, 1025, t);
        var ax = new Eixos(fig, new SKRect(238, 146, 1415, 835), new Escala(0.01, 2.3, Log: true),
            new Escala(-0.75, 0.6));
        double[] decadas = [0.01, 0.1, 1];
        var ys = Enumerable.Range(-3, 7).Select(i => Math.Round(0.2 * i, 1)).ToArray();
        ax.Grade(decadas, ys);

        ax.Pontos(a.Z, a.Residuos, 7, t.Apagado);
        ax.LinhaHorizontal(0, t.Texto2);
        ax.Linha(zModelo, lcdm, t.Laranja);
        ax.Linha(zModelo, materia, t.Verde);
        ax.BarrasDeErro(a.Faixas.Select(f => f.Centro).ToArray(), a.Faixas.Select(f => f.Media).ToArray(),
            a.Faixas.Select(f => f.Erro).ToArray(), 36, t.Azul, t.Fundo, 1.5, 1.2);
        ax.Moldura();

        fig.Texto("universo vazio", ax.Px(0.25), ax.Py(-0.035), 10, t.Texto2, va: Vertical.Topo);
        ax.Anotar("mais longe do que num universo vazio:\na expansão acelerou", (0.4, 0.092), (0.06, 0.42),
            Horizontal.Esquerda, Vertical.Centro, 10.5);

        ax.MarcasX(decadas.Select(v => (v, Automatico(v))));
        ax.MarcasY(ys.Select(v => (v, Automatico(v))));
        ax.NomeX("redshift z (quanto mais alto, mais longe e mais no passado)");
        ax.NomeY("diferença de distância (magnitudes)");
        ax.Legenda(
        [
            new ItemLinha("matéria + energia escura (melhor ajuste)", t.Laranja),
            new ItemLinha("só matéria", t.Verde),
            new ItemErro("supernovas (média por faixa)", t.Azul, 36, t.Fundo, 1.5, 1.2),
        ], Ancora.InferiorEsquerda);
        ax.Titulo("As supernovas distantes estão longe demais",
            "Distância de cada supernova comparada à de um universo vazio com a mesma expansão de hoje");
        fig.Fonte("Dados: Pantheon+ (Scolnic et al. 2022; Brout et al. 2022). Pontos cinza: supernovas individuais");
        return fig;
    }

    // ---------- 5. A história da expansão ----------

    /// <summary>
    /// Idade do universo (em bilhões de anos) em cada fator de escala <paramref name="a"/> (hoje = 1), num
    /// universo plano: integral acumulada de √a / √(Ωm + ΩΛ a³) pela regra do trapézio.
    /// </summary>
    public static double[] IdadeNoFatorDeEscala(double[] a, AjustePlano plano)
    {
        var integrando = a.Select(x => Math.Sqrt(x) / Math.Sqrt(plano.Materia + (plano.EnergiaEscura * x * x * x)))
            .ToArray();
        var tempoDeHubble = Universo.TempoDeHubble(plano.H0);
        return Numerico.TrapezioAcumulado(integrando, a).Select(v => v * tempoDeHubble).ToArray();
    }

    public static Figura Historia(Analise a, Tema t)
    {
        var escala = Numerico.Linspace(1e-4, 1, 2000);
        var tLcdm = IdadeNoFatorDeEscala(escala, a.Plano);
        var tMateria = escala.Select(x => 2.0 / 3 * Math.Pow(x, 1.5) * Universo.TempoDeHubble(a.Plano.H0)).ToArray();
        var aVirada = 1 / (1 + a.ZDaVirada);
        var tVirada = Numerico.Interpolar(aVirada, escala, tLcdm);

        var fig = new Figura(1464, 1025, t);
        var ax = new Eixos(fig, new SKRect(238, 146, 1415, 835), new Escala(-14, 1), new Escala(0, 1.12));
        var xs = Enumerable.Range(0, 8).Select(i => -14.0 + (2 * i)).ToArray();
        var ys = Enumerable.Range(0, 6).Select(i => Math.Round(0.2 * i, 1)).ToArray();
        ax.Grade(xs, ys);

        ax.Linha(tLcdm.Select(v => v - tLcdm[^1]).ToArray(), escala, t.Laranja);
        ax.Linha(tMateria.Select(v => v - tMateria[^1]).ToArray(), escala, t.Verde);
        ax.Moldura();
        ax.Pontos([0], [1], 60, t.Texto, borda: t.Fundo, larguraBorda: 2);
        var virada = (tVirada - tLcdm[^1], aVirada);
        ax.Pontos([virada.Item1], [virada.Item2], 60, t.Laranja, borda: t.Fundo, larguraBorda: 2);

        ax.TextoDeslocado("hoje", (0, 1), (-12, 8), Horizontal.Direita, Vertical.LinhaDeBase, 10.5);
        ax.AnotarDeslocado($"a expansão passa a acelerar\n(há {Br(a.AceleraHa, 1)} bilhões de anos)", virada,
            (-40, 40), Horizontal.Direita, Vertical.Base, 10.5);
        ax.Anotar($"Big Bang há {Br(a.Idade, 1)}\nbilhões de anos", (-a.Idade, 0), (-13.8, 0.42),
            Horizontal.Esquerda, Vertical.Base, 10.5);
        ax.Anotar($"sem energia escura:\nsó {Br(a.IdadeSoMateria, 1)} bilhões de anos", (-a.IdadeSoMateria, 0),
            (-7.6, 0.06), Horizontal.Esquerda, Vertical.Base, 10.5);

        ax.MarcasX(xs.Select(v => (v, Automatico(v))));
        ax.MarcasY(ys.Select(v => (v, Automatico(v))));
        ax.NomeX("bilhões de anos em relação a hoje");
        ax.NomeY("tamanho do universo (hoje = 1)");
        ax.Legenda(
        [
            new ItemLinha("matéria + energia escura", t.Laranja),
            new ItemLinha("só matéria", t.Verde),
        ], Ancora.SuperiorEsquerda);
        ax.Titulo("A história da expansão",
            $"Universo ajustado às supernovas (H₀ = {Br(a.Plano.H0, 1)}, {Br(100 * a.Plano.EnergiaEscura)}% de " +
            "energia escura) e um universo só de matéria");
        fig.Fonte("Calculado a partir do ajuste aos dados do Pantheon+");
        return fig;
    }
}
