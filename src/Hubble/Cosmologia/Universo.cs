namespace Hubble.Cosmologia;

/// <summary>
/// Um universo de Friedmann com matéria (<paramref name="Materia"/>, Ωm) e energia escura
/// (<paramref name="EnergiaEscura"/>, ΩΛ); o que falta para 1 é curvatura (Ωk).
/// </summary>
public sealed record Universo(double Materia, double EnergiaEscura)
{
    /// <summary>Velocidade da luz, em km/s.</summary>
    public const double C = 299_792.458;

    public const double KmPorMpc = 3.0857e19;
    public const double SegundosPorAno = 3.156e7;

    /// <summary>Até onde vai a grade de redshift usada para calcular distâncias.</summary>
    public const double ZMaximo = 2.5;

    public const int PontosDaGrade = 5000;

    private static readonly double[] Grade = Numerico.Linspace(0, ZMaximo, PontosDaGrade);

    public static Universo Vazio { get; } = new(0, 0);
    public static Universo SoMateria { get; } = new(1, 0);

    /// <summary>Universo plano (sem curvatura) com fração de matéria <paramref name="materia"/>.</summary>
    public static Universo Plano(double materia) => new(materia, 1 - materia);

    public double Curvatura => 1 - Materia - EnergiaEscura;

    /// <summary>E(z) = H(z)/H₀.</summary>
    public double E(double z) => Math.Sqrt((Materia * Math.Pow(1 + z, 3)) + (Curvatura * Math.Pow(1 + z, 2)) +
                                           EnergiaEscura);

    /// <summary>Tempo de Hubble 1/H₀, em bilhões de anos.</summary>
    public static double TempoDeHubble(double h0) => KmPorMpc / h0 / SegundosPorAno / 1e9;

    /// <summary>
    /// Módulo de distância μ previsto para cada redshift, com taxa de expansão <paramref name="h0"/> (km/s/Mpc).
    /// A distância comóvel é integrada pela regra do trapézio numa grade de 5.000 pontos até z = 2,5 e
    /// interpolada em cada z, como na primeira versão.
    /// </summary>
    public double[] ModuloDistancia(IReadOnlyList<double> zs, double h0)
    {
        var inverso = Grade.Select(z => 1 / E(z)).ToArray();
        var comovel = Numerico.TrapezioAcumulado(inverso, Grade);
        var ok = Curvatura;
        var mu = new double[zs.Count];
        for (var i = 0; i < zs.Count; i++)
        {
            var z = zs[i];
            var chi = Numerico.Interpolar(z, Grade, comovel);
            var dm = ok switch
            {
                > 1e-9 => Math.Sinh(Math.Sqrt(ok) * chi) / Math.Sqrt(ok),
                < -1e-9 => Math.Sin(Math.Sqrt(-ok) * chi) / Math.Sqrt(-ok),
                _ => chi,
            };
            var distancia = (1 + z) * C / h0 * dm; // distância de luminosidade, em Mpc
            mu[i] = (5 * Math.Log10(distancia)) + 25;
        }

        return mu;
    }

    /// <summary>
    /// Bilhões de anos entre o redshift <paramref name="z"/> e hoje; com z infinito, a idade do universo.
    /// </summary>
    /// <remarks>
    /// Integra dz / ((1 + z) E(z)) trocando z pelo fator de escala a = 1/(1 + z), o que leva o infinito
    /// para a = 0: o integrando vira √a / √(Ωm + Ωk a + ΩΛ a³), finito em todo o intervalo.
    /// </remarks>
    public double TempoAte(double z, double h0)
    {
        var a0 = double.IsPositiveInfinity(z) ? 0 : 1 / (1 + z);
        var ok = Curvatura;
        var integral = Numerico.Integrar(
            a => Math.Sqrt(a) / Math.Sqrt(Materia + (ok * a) + (EnergiaEscura * a * a * a)), a0, 1);
        return integral * TempoDeHubble(h0);
    }

    /// <summary>Parâmetro de desaceleração hoje, q₀ = Ωm/2 − ΩΛ (negativo: a expansão acelera).</summary>
    public double Desaceleracao => (Materia / 2) - EnergiaEscura;

    /// <summary>Redshift em que a expansão passou de freada a acelerada: (2 ΩΛ / Ωm)^(1/3) − 1.</summary>
    public double ZDaVirada => Math.Pow(2 * EnergiaEscura / Materia, 1.0 / 3) - 1;
}
