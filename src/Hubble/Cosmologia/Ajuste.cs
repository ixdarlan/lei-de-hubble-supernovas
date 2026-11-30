namespace Hubble.Cosmologia;

/// <summary>Um universo comparado aos dados: o χ² mínimo e o H₀ que o produz.</summary>
public sealed record Comparacao(string Nome, Universo Universo, double Qui2, double H0);

/// <summary>Melhor universo plano: H₀, fração de matéria (com incerteza) e o χ² no mínimo.</summary>
public sealed record AjustePlano(double H0, double Materia, double ErroMateria, double Qui2)
{
    public double EnergiaEscura => 1 - Materia;
    public Universo Universo => Universo.Plano(Materia);
}

/// <summary>
/// Ajuste de universos aos módulos de distância das supernovas, por χ² com o erro individual de cada
/// uma (sem a matriz de covariância completa).
/// </summary>
public sealed class Ajuste(IReadOnlyList<double> zs, IReadOnlyList<double> mus, IReadOnlyList<double> erros)
{
    /// <summary>Faixa de H₀ (km/s/Mpc) em que se procura o melhor valor para cada universo.</summary>
    public static readonly (double Min, double Max) FaixaH0 = (55, 90);

    /// <summary>Faixa de H₀ usada no perfil da fração de matéria.</summary>
    public static readonly (double Min, double Max) FaixaH0Perfil = (60, 85);

    public IReadOnlyList<double> Zs { get; } = zs;
    public IReadOnlyList<double> Mus { get; } = mus;
    public IReadOnlyList<double> Erros { get; } = erros;

    public double Qui2(Universo universo, double h0)
    {
        var previsto = universo.ModuloDistancia(Zs, h0);
        var soma = 0.0;
        for (var i = 0; i < Zs.Count; i++)
        {
            var desvio = (Mus[i] - previsto[i]) / Erros[i];
            soma += desvio * desvio;
        }

        return soma;
    }

    /// <summary>Melhor H₀ para um universo fixo (Brent no intervalo).</summary>
    public Minimo MelhorH0(Universo universo, (double Min, double Max) faixa) =>
        Numerico.MinimizarNoIntervalo(h => Qui2(universo, h), faixa.Min, faixa.Max);

    /// <summary>
    /// Universo plano em que os dados escolhem H₀ e a fração de matéria (Nelder-Mead a partir de
    /// H₀ = 73 e Ωm = 0,3). A incerteza de Ωm é a meia largura da região em que o χ² (minimizado em H₀)
    /// sobe no máximo 1, numa grade de 33 valores de Ωm ± 0,08.
    /// </summary>
    public AjustePlano AjustarPlano()
    {
        var minimo = Numerico.NelderMead(p => Qui2(Universo.Plano(p[1]), p[0]), [73, 0.3]);
        var (h0, materia) = (minimo.X[0], minimo.X[1]);

        var fracoes = Numerico.Linspace(materia - 0.08, materia + 0.08, 33);
        var dentro = fracoes
            .Where(f => MelhorH0(Universo.Plano(f), FaixaH0Perfil).Valor <= minimo.Valor + 1)
            .ToArray();
        var erro = (dentro.Max() - dentro.Min()) / 2;
        return new AjustePlano(h0, materia, erro, minimo.Valor);
    }

    /// <summary>Compara cada universo com os dados, deixando H₀ livre em <see cref="FaixaH0"/>.</summary>
    public IReadOnlyList<Comparacao> Comparar(IEnumerable<(string Nome, Universo Universo)> universos) =>
        universos.Select(u =>
        {
            var melhor = MelhorH0(u.Universo, FaixaH0);
            return new Comparacao(u.Nome, u.Universo, melhor.Valor, melhor.X[0]);
        }).ToArray();
}
