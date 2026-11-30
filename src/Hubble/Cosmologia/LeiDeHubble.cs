namespace Hubble.Cosmologia;

/// <summary>H₀ estimado: a taxa de expansão, o erro estatístico e quantas supernovas entraram.</summary>
public sealed record EstimativaH0(double H0, double Erro, int Quantas);

/// <summary>Lei de Hubble, v = H₀ d, com a correção de distância usada pela equipe SH0ES.</summary>
public static class LeiDeHubble
{
    /// <summary>Parâmetros da expansão em série usada pelo SH0ES: desaceleração q₀ e "jerk" j₀.</summary>
    public const double Q0 = -0.55, J0 = 1.0;

    /// <summary>
    /// Fator que corrige v/d pelo crescimento do universo enquanto a luz viajava (Riess et al. 2022):
    /// 1 + (1 − q₀) z / 2 − (1 − q₀ − 3 q₀² + j₀) z² / 6.
    /// </summary>
    public static double Correcao(double z) =>
        1 + (0.5 * (1 - Q0) * z) - ((1 - Q0 - (3 * Q0 * Q0) + J0) * z * z / 6);

    /// <summary>Distância (Mpc) a partir do módulo de distância μ: 10^((μ − 25)/5).</summary>
    public static double DistanciaMpc(double mu) => Math.Pow(10, (mu - 25) / 5);

    /// <summary>Velocidade de afastamento aproximada, c·z, em km/s.</summary>
    public static double Velocidade(double z) => Universo.C * z;

    /// <summary>H₀ de uma supernova: velocidade ÷ distância, já com a correção.</summary>
    public static double H0DaSupernova(double z, double mu) => Velocidade(z) / DistanciaMpc(mu) * Correcao(z);

    /// <summary>
    /// Média ponderada de log₁₀ H₀ das supernovas, com peso 1/σ²; o erro é a dispersão ponderada
    /// dividida por √n, convertida de volta para km/s/Mpc.
    /// </summary>
    public static EstimativaH0 Estimar(IReadOnlyList<double> zs, IReadOnlyList<double> mus,
        IReadOnlyList<double> erros)
    {
        var pesos = erros.Select(e => 1 / (e * e)).ToArray();
        var logH0 = zs.Select((z, i) => Math.Log10(H0DaSupernova(z, mus[i]))).ToArray();
        var h0 = Math.Pow(10, Numerico.MediaPonderada(logH0, pesos));
        var centro = Math.Log10(h0);
        var dispersao = Math.Sqrt(Numerico.MediaPonderada(logH0.Select(l => (l - centro) * (l - centro)).ToArray(),
            pesos));
        var erro = h0 * Math.Log(10) * dispersao / Math.Sqrt(zs.Count);
        return new EstimativaH0(h0, erro, zs.Count);
    }
}
