using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json.Nodes;

namespace Hubble.Dados;

/// <summary>Uma linha do catálogo Pantheon+SH0ES (uma medição de uma supernova).</summary>
/// <param name="Cid">Nome da supernova (a mesma pode aparecer em mais de uma linha, medida por levantamentos diferentes).</param>
/// <param name="Z">Redshift zHD (corrigido para o referencial da radiação de fundo e pelos fluxos de velocidade).</param>
/// <param name="Mu">Módulo de distância MU_SH0ES.</param>
/// <param name="ErroMu">Incerteza de μ (MU_SH0ES_ERR_DIAG).</param>
/// <param name="Calibradora">IS_CALIBRATOR: a galáxia também tem distância medida por cefeidas.</param>
/// <param name="NoFluxoDeHubble">USED_IN_SH0ES_HF: entra no cálculo de H₀ da equipe SH0ES.</param>
public sealed record Supernova(string Cid, double Z, double Mu, double ErroMu, bool Calibradora, bool NoFluxoDeHubble);

/// <summary>
/// O catálogo Pantheon+SH0ES (Scolnic et al. 2022; Brout et al. 2022).
/// </summary>
/// <remarks>
/// A análise lê a cópia congelada em dados/, que está no Git, e cada leitura confere o hash do
/// manifesto. <see cref="AtualizarAsync"/> baixa o arquivo de novo e regrava a cópia e o manifesto.
/// O endereço aponta para um commit fixo do repositório oficial, para o arquivo não mudar sem aviso.
/// </remarks>
public static class Pantheon
{
    public const string Agente = "lei-de-hubble-supernovas/0.2 (.NET HttpClient)";

    /// <summary>Commit do repositório PantheonPlusSH0ES/DataRelease de onde vem o arquivo.</summary>
    public const string Commit = "c447f0fea703fcd0fff57de5000947b5ca81286b";

    public const string Url = "https://raw.githubusercontent.com/PantheonPlusSH0ES/DataRelease/" + Commit +
                              "/Pantheon%2B_Data/4_DISTANCES_AND_COVAR/Pantheon%2BSH0ES.dat";

    public const string Arquivo = "PantheonPlusSH0ES.dat.gz";

    public const string Fonte =
        "Pantheon+SH0ES (Scolnic et al. 2022; Brout et al. 2022), github.com/PantheonPlusSH0ES/DataRelease";

    /// <summary>Todas as medições, como estão na cópia congelada.</summary>
    public static IReadOnlyList<Supernova> Carregar() =>
        Ler(Encoding.UTF8.GetString(Manifesto.Descomprimir(File.ReadAllBytes(Conferir(Arquivo)))));

    /// <summary>Lê o texto do catálogo: colunas separadas por espaços, com uma linha de cabeçalho.</summary>
    public static IReadOnlyList<Supernova> Ler(string texto)
    {
        var linhas = texto.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var cabecalho = Campos(linhas[0]);
        int Coluna(string nome) => Array.IndexOf(cabecalho, nome) is var i and >= 0
            ? i
            : throw new FormatException($"O catálogo não tem a coluna {nome}");

        int cid = Coluna("CID"), z = Coluna("zHD"), mu = Coluna("MU_SH0ES"), erro = Coluna("MU_SH0ES_ERR_DIAG"),
            calibradora = Coluna("IS_CALIBRATOR"), fluxo = Coluna("USED_IN_SH0ES_HF");

        return linhas.Skip(1).Select(linha =>
        {
            var c = Campos(linha);
            if (c.Length != cabecalho.Length)
            {
                throw new FormatException($"Linha com {c.Length} colunas em vez de {cabecalho.Length}: {linha[..20]}…");
            }

            return new Supernova(c[cid], Numero(c[z]), Numero(c[mu]), Numero(c[erro]), Numero(c[calibradora]) == 1,
                Numero(c[fluxo]) == 1);
        }).ToArray();
    }

    private static string[] Campos(string linha) =>
        linha.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);

    private static double Numero(string texto) => double.Parse(texto, NumberStyles.Float, CultureInfo.InvariantCulture);

    private static string Conferir(string nome)
    {
        var caminho = Path.Combine(Caminhos.Dados, nome);
        if (!File.Exists(caminho))
        {
            throw new FileNotFoundException(
                $"{caminho} não existe. Rode `dotnet run --project src/Hubble.Cli -- atualizar` para baixar o catálogo.");
        }

        var info = Manifesto.Arquivos(Manifesto.Ler())[nome];
        if (info is null)
        {
            Avisos.Emitir($"{nome} não está no manifesto; não dá para garantir que é a cópia original.");
        }
        else if (Manifesto.HashDoArquivo(caminho) != info["sha256"]!.GetValue<string>())
        {
            Avisos.Emitir($"{nome} mudou desde o manifesto: os números podem não bater com o README.");
        }

        return caminho;
    }

    // ---------- Download ----------

    public static HttpClient NovoCliente()
    {
        var cliente = new HttpClient { Timeout = TimeSpan.FromSeconds(120) };
        cliente.DefaultRequestHeaders.UserAgent.ParseAdd(Agente);
        return cliente;
    }

    /// <summary>Baixa uma URL, tentando de novo com espera crescente (5, 10, 20 s) se o servidor falhar.</summary>
    /// <remarks>Erros 4xx (endereço errado) não melhoram tentando de novo, exceto o 429 (muitos pedidos).</remarks>
    public static async Task<byte[]> BaixarAsync(HttpClient cliente, string url, int tentativas = 4,
        TimeSpan? espera = null, CancellationToken cancelar = default)
    {
        var intervalo = espera ?? TimeSpan.FromSeconds(5);
        for (var tentativa = 1; ; tentativa++)
        {
            try
            {
                using var resposta = await cliente.GetAsync(url, cancelar);
                var codigo = (int)resposta.StatusCode;
                if (codigo is >= 400 and < 500 && resposta.StatusCode != HttpStatusCode.TooManyRequests)
                {
                    throw new InvalidOperationException($"O servidor recusou o pedido ({codigo}): {url}");
                }

                resposta.EnsureSuccessStatusCode();
                return await resposta.Content.ReadAsByteArrayAsync(cancelar);
            }
            catch (Exception erro) when (erro is HttpRequestException or TaskCanceledException &&
                                         !cancelar.IsCancellationRequested)
            {
                if (tentativa >= tentativas)
                {
                    throw new InvalidOperationException(
                        $"Não foi possível baixar depois de {tentativas} tentativas: {url}", erro);
                }

                await Task.Delay(intervalo * Math.Pow(2, tentativa - 1), cancelar);
            }
        }
    }

    internal static int ContarLinhas(byte[] conteudo) =>
        Math.Max(0, Encoding.UTF8.GetString(conteudo).Split('\n').Count(l => l.Trim().Length > 0) - 1);

    /// <summary>Baixa o catálogo de novo, regrava dados/ e o manifesto e devolve o manifesto novo.</summary>
    public static async Task<JsonObject> AtualizarAsync(TextWriter? saida = null, CancellationToken cancelar = default)
    {
        var anterior = Manifesto.Arquivos(Manifesto.Ler())[Arquivo];
        using var cliente = NovoCliente();
        var conteudo = await BaixarAsync(cliente, Url, cancelar: cancelar);
        Ler(Encoding.UTF8.GetString(conteudo)); // confere se o arquivo tem o formato esperado antes de gravar

        Directory.CreateDirectory(Caminhos.Dados);
        await File.WriteAllBytesAsync(Path.Combine(Caminhos.Dados, Arquivo), Manifesto.Comprimir(conteudo), cancelar);
        var info = new JsonObject
        {
            ["fonte"] = Fonte,
            ["baixado_em"] = DateTimeOffset.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
            ["url"] = Url,
            ["linhas"] = ContarLinhas(conteudo),
            ["sha256"] = Manifesto.Sha256(conteudo),
        };
        var manifesto = new JsonObject
        {
            ["descricao"] =
                "Cópia congelada dos dados usados na análise. O SHA-256 dos .gz é o do conteúdo descomprimido.",
            ["arquivos"] = new JsonObject { [Arquivo] = info },
        };
        Manifesto.Gravar(manifesto);
        saida?.WriteLine($"{Arquivo}: {ContarLinhas(conteudo)} medições");

        if (anterior is not null && anterior["sha256"]!.GetValue<string>() != info["sha256"]!.GetValue<string>())
        {
            saida?.WriteLine($"Atenção: {Arquivo} mudou desde a última cópia.");
        }

        return manifesto;
    }
}

/// <summary>Avisos de integridade dos dados. Por padrão vão para a saída de erro.</summary>
public static class Avisos
{
    public static Action<string> Emitir { get; set; } = mensagem => Console.Error.WriteLine($"Aviso: {mensagem}");
}
