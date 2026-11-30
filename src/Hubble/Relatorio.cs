using System.Globalization;
using System.Text;
using static Hubble.Formatacao.NumeroBr;

namespace Hubble;

/// <summary>Os resultados da análise em texto, na ordem e com os números do README.</summary>
public static class Relatorio
{
    public static void Escrever(Analise a, TextWriter saida)
    {
        Secao(saida, "1. Os dados");
        if (LerDataDoDownload() is { } data)
        {
            saida.WriteLine($"Catálogo Pantheon+SH0ES baixado em {data:dd/MM/yyyy}");
        }

        saida.WriteLine($"{Br(a.Medicoes.Count)} medições de {Br(a.Supernovas)} supernovas");

        Secao(saida, "2. A lei de Hubble");
        saida.WriteLine($"{a.H0.Quantas} supernovas entre z = {Br(a.Fluxo.Min(s => s.Z), 3)} e " +
                        $"{Br(a.Fluxo.Max(s => s.Z), 3)}");
        saida.WriteLine($"H₀ = {Br(a.H0.H0, 1)} ± {Br(a.H0.Erro, 1)} km/s por megaparsec (só o erro estatístico)");
        saida.WriteLine($"Uma galáxia a 100 Mpc (326 milhões de anos-luz) se afasta a {Br(100 * a.H0.H0)} km/s");

        Secao(saida, "3. Quantos anos tem o universo?");
        saida.WriteLine($"Tempo de Hubble: {Br(a.TempoDeHubble, 1)} bilhões de anos");

        Secao(saida, "4. Freando ou acelerando?");
        saida.WriteLine($"{Br(a.Z.Length)} supernovas com z > 0,01");
        saida.WriteLine($"Fração de matéria: {Br(a.Plano.Materia, 2)} ± {Br(a.Plano.ErroMateria, 2)}  →  " +
                        $"energia escura: {Br(a.Plano.EnergiaEscura, 2)}");
        var melhor = a.Comparacoes.Min(c => c.Qui2);
        Tabela(saida, ["universo", "χ²", "H₀ que melhor se ajusta", "χ² a mais que o melhor"],
            a.Comparacoes.Select(c => new[] { c.Nome, Br(c.Qui2, 1), Br(c.H0, 1), Br(c.Qui2 - melhor, 1) }),
            [false, true, true, true]);

        Secao(saida, "5. A idade de verdade e a história da expansão");
        saida.WriteLine($"Idade do universo (matéria + energia escura): {Br(a.Idade, 1)} bilhões de anos");
        saida.WriteLine($"Idade se só houvesse matéria:               {Br(a.IdadeSoMateria, 1)} bilhões de anos");
        saida.WriteLine($"Parâmetro de desaceleração hoje: q₀ = {Br(a.Desaceleracao, 2)} (negativo = acelerando)");
        saida.WriteLine($"A aceleração começou em z = {Br(a.ZDaVirada, 2)}, há {Br(a.AceleraHa, 1)} bilhões de anos");
        saida.WriteLine($"A supernova mais distante (z = {Br(a.ZMaisDistante, 2)}) explodiu há " +
                        $"{Br(a.LuzMaisAntiga, 1)} bilhões de anos");
    }

    public static string Texto(Analise a)
    {
        var saida = new StringWriter(CultureInfo.InvariantCulture);
        Escrever(a, saida);
        return saida.ToString();
    }

    private static DateTimeOffset? LerDataDoDownload()
    {
        try
        {
            return Dados.Manifesto.BaixadoEm(Dados.Pantheon.Arquivo);
        }
        catch (Exception erro) when (erro is KeyNotFoundException or NullReferenceException or FormatException
                                         or InvalidOperationException)
        {
            return null;
        }
    }

    private static void Secao(TextWriter saida, string titulo)
    {
        saida.WriteLine();
        saida.WriteLine(titulo);
        saida.WriteLine(new string('─', titulo.Length));
    }

    private static void Tabela(TextWriter saida, string[] cabecalho, IEnumerable<string[]> linhas, bool[] aDireita)
    {
        var todas = new List<string[]> { cabecalho };
        todas.AddRange(linhas);
        var larguras = Enumerable.Range(0, cabecalho.Length).Select(c => todas.Max(l => l[c].Length)).ToArray();
        foreach (var linha in todas)
        {
            var texto = new StringBuilder();
            for (var c = 0; c < linha.Length; c++)
            {
                if (c > 0)
                {
                    texto.Append("   ");
                }

                texto.Append(aDireita[c] ? linha[c].PadLeft(larguras[c]) : linha[c].PadRight(larguras[c]));
            }

            saida.WriteLine(texto.ToString().TrimEnd());
        }
    }
}
