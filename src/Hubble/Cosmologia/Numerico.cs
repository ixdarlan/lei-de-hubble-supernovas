namespace Hubble.Cosmologia;

/// <summary>Resultado de uma minimização: o ponto, o valor da função nele e quantas vezes ela foi calculada.</summary>
public sealed record Minimo(double[] X, double Valor, int Avaliacoes);

/// <summary>
/// As ferramentas numéricas da análise, escritas para dar os mesmos resultados das funções do NumPy e
/// do SciPy usadas na primeira versão (em Python): grades, interpolação, integração e minimização.
/// </summary>
public static class Numerico
{
    /// <summary><paramref name="n"/> pontos igualmente espaçados de <paramref name="inicio"/> a <paramref name="fim"/> (numpy.linspace).</summary>
    public static double[] Linspace(double inicio, double fim, int n)
    {
        var passo = (fim - inicio) / (n - 1);
        var pontos = new double[n];
        for (var i = 0; i < n; i++)
        {
            pontos[i] = inicio + (i * passo);
        }

        pontos[^1] = fim;
        return pontos;
    }

    /// <summary><paramref name="n"/> pontos de 10^<paramref name="inicio"/> a 10^<paramref name="fim"/>, igualmente espaçados no logaritmo (numpy.logspace).</summary>
    public static double[] Logspace(double inicio, double fim, int n) =>
        Linspace(inicio, fim, n).Select(e => Math.Pow(10, e)).ToArray();

    /// <summary>Interpolação linear em <paramref name="xs"/> crescentes; fora da grade, o valor da ponta (numpy.interp).</summary>
    public static double Interpolar(double x, IReadOnlyList<double> xs, IReadOnlyList<double> ys)
    {
        if (x <= xs[0])
        {
            return ys[0];
        }

        if (x >= xs[^1])
        {
            return ys[^1];
        }

        int baixo = 0, alto = xs.Count - 1;
        while (alto - baixo > 1)
        {
            var meio = (baixo + alto) / 2;
            if (xs[meio] <= x)
            {
                baixo = meio;
            }
            else
            {
                alto = meio;
            }
        }

        var inclinacao = (ys[alto] - ys[baixo]) / (xs[alto] - xs[baixo]);
        return ys[baixo] + (inclinacao * (x - xs[baixo]));
    }

    /// <summary>Integral acumulada pela regra do trapézio, começando em 0 (scipy.integrate.cumulative_trapezoid com initial=0).</summary>
    public static double[] TrapezioAcumulado(IReadOnlyList<double> ys, IReadOnlyList<double> xs)
    {
        var soma = new double[xs.Count];
        for (var i = 1; i < xs.Count; i++)
        {
            soma[i] = soma[i - 1] + ((xs[i] - xs[i - 1]) * (ys[i] + ys[i - 1]) / 2);
        }

        return soma;
    }

    /// <summary>Média ponderada (numpy.average com weights).</summary>
    public static double MediaPonderada(IReadOnlyList<double> valores, IReadOnlyList<double> pesos)
    {
        double soma = 0, somaPesos = 0;
        for (var i = 0; i < valores.Count; i++)
        {
            soma += valores[i] * pesos[i];
            somaPesos += pesos[i];
        }

        return soma / somaPesos;
    }

    // ---------- Integração ----------

    private static readonly double[] NosKronrod =
    [
        0.991455371120812639206854697526329, 0.949107912342758524526189684047851,
        0.864864423359769072789712788640926, 0.741531185599394439863864773280788,
        0.586087235467691130294144845693013, 0.405845151377397166906606412076961,
        0.207784955007898467600689403773245, 0.000000000000000000000000000000000,
    ];

    private static readonly double[] PesosKronrod =
    [
        0.022935322010529224963732008058970, 0.063092092629978553290700663189204,
        0.104790010322250183839876322541518, 0.140653259715525918745189590510238,
        0.169004726639267902826583426598550, 0.190350578064785409913256402421014,
        0.204432940075298892414161999234649, 0.209482141084727828012999174891714,
    ];

    // Pesos de Gauss (7 pontos) nos nós de índice ímpar da regra de Kronrod.
    private static readonly double[] PesosGauss =
    [
        0.129484966168869693270611432679082, 0.279705391489276667901467771423780,
        0.381830050505118944950369775488975, 0.417959183673469387755102040816327,
    ];

    /// <summary>
    /// Integral de <paramref name="f"/> entre <paramref name="a"/> e <paramref name="b"/> (finitos), por
    /// Gauss-Kronrod 7-15 adaptativo, a mesma regra do QUADPACK que o scipy.integrate.quad usa.
    /// </summary>
    public static double Integrar(Func<double, double> f, double a, double b, double tolerancia = 1.49e-10,
        int profundidade = 50)
    {
        var (valor, erro) = Kronrod(f, a, b);
        return Refinar(f, a, b, valor, erro, tolerancia, profundidade);
    }

    private static double Refinar(Func<double, double> f, double a, double b, double valor, double erro,
        double tolerancia, int profundidade)
    {
        if (erro <= Math.Max(tolerancia, 1e-14 * Math.Abs(valor)) || profundidade == 0)
        {
            return valor;
        }

        var meio = (a + b) / 2;
        var (esquerda, erroEsquerda) = Kronrod(f, a, meio);
        var (direita, erroDireita) = Kronrod(f, meio, b);
        return Refinar(f, a, meio, esquerda, erroEsquerda, tolerancia / 2, profundidade - 1) +
               Refinar(f, meio, b, direita, erroDireita, tolerancia / 2, profundidade - 1);
    }

    private static (double Valor, double Erro) Kronrod(Func<double, double> f, double a, double b)
    {
        var centro = (a + b) / 2;
        var meiaLargura = (b - a) / 2;
        var fCentro = f(centro);
        var kronrod = fCentro * PesosKronrod[7];
        var gauss = fCentro * PesosGauss[3];
        for (var i = 0; i < 7; i++)
        {
            var dx = meiaLargura * NosKronrod[i];
            var soma = f(centro - dx) + f(centro + dx);
            kronrod += PesosKronrod[i] * soma;
            if (i % 2 == 1)
            {
                gauss += PesosGauss[i / 2] * soma;
            }
        }

        return (kronrod * meiaLargura, Math.Abs((kronrod - gauss) * meiaLargura));
    }

    // ---------- Minimização ----------

    /// <summary>
    /// Mínimo de <paramref name="f"/> pelo método de Nelder-Mead, com as mesmas regras e critérios de
    /// parada do scipy.optimize.minimize(method="Nelder-Mead"): simplex inicial com passos de 5%,
    /// tolerâncias de 1e-4 em x e em f e no máximo 200 iterações por variável.
    /// </summary>
    public static Minimo NelderMead(Func<double[], double> f, double[] inicio, double toleranciaX = 1e-4,
        double toleranciaF = 1e-4)
    {
        const double reflexao = 1, expansao = 2, contracao = 0.5, encolhimento = 0.5;
        var n = inicio.Length;
        var limite = 200 * n;
        var avaliacoes = 0;
        double Calcular(double[] x)
        {
            avaliacoes++;
            return f(x);
        }

        var simplex = new double[n + 1][];
        simplex[0] = (double[])inicio.Clone();
        for (var k = 0; k < n; k++)
        {
            var y = (double[])inicio.Clone();
            y[k] = y[k] != 0 ? 1.05 * y[k] : 0.00025;
            simplex[k + 1] = y;
        }

        var valores = simplex.Select(Calcular).ToArray();
        Ordenar(simplex, valores);

        for (var iteracao = 1; avaliacoes < limite && iteracao < limite; iteracao++)
        {
            var dx = 0.0;
            var df = 0.0;
            for (var j = 1; j <= n; j++)
            {
                df = Math.Max(df, Math.Abs(valores[0] - valores[j]));
                for (var k = 0; k < n; k++)
                {
                    dx = Math.Max(dx, Math.Abs(simplex[j][k] - simplex[0][k]));
                }
            }

            if (dx <= toleranciaX && df <= toleranciaF)
            {
                break;
            }

            var centroide = new double[n];
            for (var j = 0; j < n; j++)
            {
                for (var k = 0; k < n; k++)
                {
                    centroide[k] += simplex[j][k];
                }
            }

            for (var k = 0; k < n; k++)
            {
                centroide[k] /= n;
            }

            double[] Combinar(double a, double b) =>
                Enumerable.Range(0, n).Select(k => (a * centroide[k]) + (b * simplex[n][k])).ToArray();

            var refletido = Combinar(1 + reflexao, -reflexao);
            var fRefletido = Calcular(refletido);
            var encolher = false;
            if (fRefletido < valores[0])
            {
                var expandido = Combinar(1 + (reflexao * expansao), -reflexao * expansao);
                var fExpandido = Calcular(expandido);
                (simplex[n], valores[n]) = fExpandido < fRefletido ? (expandido, fExpandido) : (refletido, fRefletido);
            }
            else if (fRefletido < valores[n - 1])
            {
                (simplex[n], valores[n]) = (refletido, fRefletido);
            }
            else if (fRefletido < valores[n])
            {
                var contraido = Combinar(1 + (contracao * reflexao), -contracao * reflexao);
                var fContraido = Calcular(contraido);
                if (fContraido <= fRefletido)
                {
                    (simplex[n], valores[n]) = (contraido, fContraido);
                }
                else
                {
                    encolher = true;
                }
            }
            else
            {
                var contraidoDentro = Combinar(1 - contracao, contracao);
                var fContraidoDentro = Calcular(contraidoDentro);
                if (fContraidoDentro < valores[n])
                {
                    (simplex[n], valores[n]) = (contraidoDentro, fContraidoDentro);
                }
                else
                {
                    encolher = true;
                }
            }

            if (encolher)
            {
                for (var j = 1; j <= n; j++)
                {
                    simplex[j] = Enumerable.Range(0, n)
                        .Select(k => simplex[0][k] + (encolhimento * (simplex[j][k] - simplex[0][k])))
                        .ToArray();
                    valores[j] = Calcular(simplex[j]);
                }
            }

            Ordenar(simplex, valores);
        }

        return new Minimo(simplex[0], valores[0], avaliacoes);
    }

    private static void Ordenar(double[][] simplex, double[] valores)
    {
        var ordem = Enumerable.Range(0, valores.Length).OrderBy(i => valores[i]).ToArray();
        var pontos = ordem.Select(i => simplex[i]).ToArray();
        var ordenados = ordem.Select(i => valores[i]).ToArray();
        pontos.CopyTo(simplex, 0);
        ordenados.CopyTo(valores, 0);
    }

    /// <summary>
    /// Mínimo de uma função de uma variável no intervalo [<paramref name="a"/>, <paramref name="b"/>], pelo
    /// método de Brent (seção áurea + parábolas), com as regras do scipy.optimize.minimize_scalar(method="bounded").
    /// </summary>
    public static Minimo MinimizarNoIntervalo(Func<double, double> f, double a, double b, double toleranciaX = 1e-5,
        int maximo = 500)
    {
        var raizEps = Math.Sqrt(2.2e-16);
        var aurea = 0.5 * (3.0 - Math.Sqrt(5.0));
        var fulc = a + (aurea * (b - a));
        double nfc = fulc, xf = fulc;
        double rat = 0, e = 0;
        var fx = f(xf);
        var avaliacoes = 1;
        double ffulc = fx, fnfc = fx;
        var xm = 0.5 * (a + b);
        var tol1 = (raizEps * Math.Abs(xf)) + (toleranciaX / 3.0);
        var tol2 = 2.0 * tol1;

        while (Math.Abs(xf - xm) > (tol2 - (0.5 * (b - a))))
        {
            var dourado = true;
            double x;
            if (Math.Abs(e) > tol1)
            {
                dourado = false;
                var r = (xf - nfc) * (fx - ffulc);
                var q = (xf - fulc) * (fx - fnfc);
                var p = ((xf - fulc) * q) - ((xf - nfc) * r);
                q = 2.0 * (q - r);
                if (q > 0.0)
                {
                    p = -p;
                }

                q = Math.Abs(q);
                r = e;
                e = rat;
                if (Math.Abs(p) < Math.Abs(0.5 * q * r) && p > q * (a - xf) && p < q * (b - xf))
                {
                    rat = p / q;
                    x = xf + rat;
                    if ((x - a) < tol2 || (b - x) < tol2)
                    {
                        rat = tol1 * Sinal(xm - xf);
                    }
                }
                else
                {
                    dourado = true;
                }
            }

            if (dourado)
            {
                e = xf >= xm ? a - xf : b - xf;
                rat = aurea * e;
            }

            x = xf + (Sinal(rat) * Math.Max(Math.Abs(rat), tol1));
            var fu = f(x);
            avaliacoes++;
            if (fu <= fx)
            {
                if (x >= xf)
                {
                    a = xf;
                }
                else
                {
                    b = xf;
                }

                (fulc, ffulc) = (nfc, fnfc);
                (nfc, fnfc) = (xf, fx);
                (xf, fx) = (x, fu);
            }
            else
            {
                if (x < xf)
                {
                    a = x;
                }
                else
                {
                    b = x;
                }

                if (fu <= fnfc || nfc == xf)
                {
                    (fulc, ffulc) = (nfc, fnfc);
                    (nfc, fnfc) = (x, fu);
                }
                else if (fu <= ffulc || fulc == xf || fulc == nfc)
                {
                    (fulc, ffulc) = (x, fu);
                }
            }

            xm = 0.5 * (a + b);
            tol1 = (raizEps * Math.Abs(xf)) + (toleranciaX / 3.0);
            tol2 = 2.0 * tol1;
            if (avaliacoes >= maximo)
            {
                break;
            }
        }

        return new Minimo([xf], fx, avaliacoes);
    }

    // sinal com sign(0) = +1, como em scipy (np.sign(x) + (x == 0))
    private static double Sinal(double x) => x >= 0 ? 1 : -1;
}
