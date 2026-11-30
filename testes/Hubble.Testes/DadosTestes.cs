using System.Net;
using System.Text;
using Hubble.Dados;
using Hubble.Formatacao;

namespace Hubble.Testes;

public class DadosTestes
{
    [Fact]
    public void LeitorAchaAsColunasPeloNome()
    {
        const string texto = """
            CID IDSURVEY zHD MU_SH0ES MU_SH0ES_ERR_DIAG IS_CALIBRATOR USED_IN_SH0ES_HF
            2011fe 51 0.00122 28.9987 1.51645 1 0
            2005eq   65  0.0283   35.12   0.13   0   1

            """;
        var medicoes = Pantheon.Ler(texto);
        Assert.Equal(2, medicoes.Count);
        Assert.Equal(new Supernova("2011fe", 0.00122, 28.9987, 1.51645, true, false), medicoes[0]);
        Assert.Equal(new Supernova("2005eq", 0.0283, 35.12, 0.13, false, true), medicoes[1]);
    }

    [Fact]
    public void LeitorRecusaArquivoSemAColuna()
    {
        var erro = Assert.Throws<FormatException>(() => Pantheon.Ler("CID zHD\nx 0.1\n"));
        Assert.Contains("MU_SH0ES", erro.Message);
    }

    [Fact]
    public void LeitorRecusaLinhaIncompleta() =>
        Assert.Throws<FormatException>(() => Pantheon.Ler(
            "CID zHD MU_SH0ES MU_SH0ES_ERR_DIAG IS_CALIBRATOR USED_IN_SH0ES_HF\n2011fe 0.00122 28.9 1.5 1\n"));

    [Fact]
    public void HashDeGzNaoDependeDaCompressao()
    {
        var conteudo = Encoding.UTF8.GetBytes("CID zHD\n" + string.Concat(Enumerable.Repeat("a 0.1\n", 1000)));
        var pasta = Directory.CreateTempSubdirectory().FullName;
        var forte = Path.Combine(pasta, "a.dat.gz");
        var fraco = Path.Combine(pasta, "b.dat.gz");
        File.WriteAllBytes(forte, Manifesto.Comprimir(conteudo));
        using (var arquivo = File.Create(fraco))
        using (var gz = new System.IO.Compression.GZipStream(arquivo, System.IO.Compression.CompressionLevel.Fastest))
        {
            gz.Write(conteudo);
        }

        Assert.Equal(Manifesto.Sha256(conteudo), Manifesto.HashDoArquivo(forte));
        Assert.Equal(Manifesto.Sha256(conteudo), Manifesto.HashDoArquivo(fraco));
    }

    [Fact]
    public void UrlEhAMesmaDoManifestoEApontaParaUmCommitFixo()
    {
        var info = Manifesto.Arquivos(Manifesto.Ler())[Pantheon.Arquivo]!;
        Assert.Equal(Pantheon.Url, info["url"]!.GetValue<string>());
        Assert.Contains($"/{Pantheon.Commit}/", Pantheon.Url);
        Assert.Matches("^[0-9a-f]{40}$", Pantheon.Commit);
        Assert.Equal(1701, info["linhas"]!.GetValue<int>());
    }

    [Fact]
    public void ArquivosDeDadosBatemComOManifesto() => Assert.Empty(Manifesto.Verificar());

    [Fact]
    public async Task BaixarTentaDeNovoQuandoOServidorFalha()
    {
        var agentes = new List<string>();
        var servidor = new ServidorFalso(n =>
        {
            if (n < 3)
            {
                throw new HttpRequestException("fora do ar");
            }

            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent("ok"u8.ToArray()) };
        }, agentes);
        using var cliente = new HttpClient(servidor);
        cliente.DefaultRequestHeaders.UserAgent.ParseAdd(Pantheon.Agente);

        var resposta = await Pantheon.BaixarAsync(cliente, "https://exemplo.invalid", espera: TimeSpan.Zero);
        Assert.Equal("ok"u8.ToArray(), resposta);
        Assert.Equal(3, servidor.Chamadas);
        Assert.Equal(Pantheon.Agente, agentes[0]);
    }

    [Fact]
    public async Task BaixarNaoInsisteEmPedidoRecusado()
    {
        var servidor = new ServidorFalso(_ => new HttpResponseMessage(HttpStatusCode.NotFound));
        using var cliente = new HttpClient(servidor);
        var erro = await Assert.ThrowsAsync<InvalidOperationException>(
            () => Pantheon.BaixarAsync(cliente, "https://exemplo.invalid", espera: TimeSpan.Zero));
        Assert.Contains("recusou", erro.Message);
        Assert.Equal(1, servidor.Chamadas);
    }

    [Fact]
    public async Task ComandoVerificar()
    {
        var saida = new StringWriter();
        Assert.Equal(0, await Comandos.Executar(["verificar"], saida));
        Assert.Contains("conferido", saida.ToString());
    }

    [Fact]
    public async Task ComandoDesconhecidoMostraAAjuda()
    {
        var saida = new StringWriter();
        Assert.Equal(2, await Comandos.Executar(["xyz"], saida));
        Assert.Contains("Uso: hubble", saida.ToString());
    }

    [Theory]
    [InlineData(1701, 0, "1.701")]
    [InlineData(73.2449, 1, "73,2")]
    [InlineData(-0.4776, 2, "−0,48")]
    [InlineData(1336.94, 1, "1.336,9")]
    [InlineData(-0.0001, 1, "0,0")] // sem "−0,0"
    [InlineData(0.125, 2, "0,12")] // metade para o par, como o Python
    public void NumeroBrasileiro(double valor, int casas, string esperado) =>
        Assert.Equal(esperado, NumeroBr.Br(valor, casas));

    [Theory]
    [InlineData(0, "0")]
    [InlineData(40000, "40.000")]
    [InlineData(0.01, "0,01")]
    [InlineData(-0.6000000000000001, "−0,6")]
    [InlineData(-14, "−14")]
    public void RotulosDosEixos(double valor, string esperado) => Assert.Equal(esperado, NumeroBr.Automatico(valor));

    private sealed class ServidorFalso(Func<int, HttpResponseMessage> responder, List<string>? agentes = null)
        : HttpMessageHandler
    {
        public int Chamadas { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage pedido, CancellationToken cancelar)
        {
            agentes?.Add(pedido.Headers.UserAgent.ToString());
            return Task.FromResult(responder(++Chamadas));
        }
    }
}
