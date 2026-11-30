using SkiaSharp;

namespace Hubble.Graficos;

public enum Horizontal
{
    Esquerda,
    Centro,
    Direita,
}

/// <summary>Alinhamento vertical, com os mesmos nomes do Matplotlib (top, center, bottom, baseline, center_baseline).</summary>
public enum Vertical
{
    Topo,
    Centro,
    Base,
    LinhaDeBase,

    /// <summary>O meio entre a linha de base e o topo da caixa (usado nos rótulos do eixo y).</summary>
    CentroDaLinhaDeBase,
}

/// <summary>A fonte Inter que vem no repositório (fontes/, licença OFL), para as figuras saírem iguais em qualquer máquina.</summary>
internal static class Fontes
{
    private static readonly SKFontManager Gerente = SKFontManager.CreateDefault();
    private static readonly Lazy<SKTypeface> Regular = new(() => Carregar("Inter-Regular.ttf"));
    private static readonly Lazy<SKTypeface> Negrito = new(() => Carregar("Inter-Bold.ttf"));

    public static SKFont Nova(double pontos, bool negrito = false) =>
        new(negrito ? Negrito.Value : Regular.Value, Figura.Pt(pontos))
        {
            Edging = SKFontEdging.Antialias,
            Subpixel = true,
            Hinting = SKFontHinting.None,
            LinearMetrics = true,
        };

    private static SKTypeface Carregar(string arquivo)
    {
        var caminho = Path.Combine(Caminhos.Fontes, arquivo);
        return Gerente.CreateTypeface(caminho, 0)
               ?? throw new FileNotFoundException($"Fonte não encontrada: {caminho}");
    }
}

/// <summary>
/// Uma figura: uma tela em pixels a 160 dpi, com o fundo do tema, título, subtítulo e linha de fonte.
/// Tamanhos de texto e de traço são dados em pontos tipográficos (1/72 de polegada), como no Matplotlib.
/// </summary>
public sealed class Figura : IDisposable
{
    public const float Dpi = 160f;

    /// <summary>Margem externa: 0,3 polegada.</summary>
    public static readonly float Margem = 0.3f * Dpi;

    private readonly SKSurface _superficie;

    public Figura(int largura, int altura, Tema tema)
    {
        Largura = largura;
        Altura = altura;
        Tema = tema;
        _superficie = SKSurface.Create(new SKImageInfo(largura, altura, SKColorType.Rgba8888, SKAlphaType.Premul))
                      ?? throw new InvalidOperationException("Não foi possível criar a superfície de desenho.");
        Canvas.Clear(tema.Fundo);
    }

    public int Largura { get; }
    public int Altura { get; }
    public Tema Tema { get; }
    public SKCanvas Canvas => _superficie.Canvas;

    /// <summary>Converte pontos tipográficos em pixels.</summary>
    public static float Pt(double pontos) => (float)(pontos * Dpi / 72.0);

    /// <summary>Título em negrito à esquerda, com subtítulo opcional, acima de uma área que começa em <paramref name="topoDaArea"/>.</summary>
    public void Titulo(float x, float topoDaArea, string titulo, string? subtitulo = null)
    {
        Texto(titulo, x, topoDaArea - Pt(30), 15, Tema.Texto, negrito: true);
        if (subtitulo is not null)
        {
            Texto(subtitulo, x, topoDaArea - Pt(10), 10.5, Tema.Texto2, va: Vertical.Base);
        }
    }

    /// <summary>Linha de crédito dos dados, no rodapé, à esquerda (a margem conta a partir da caixa do texto).</summary>
    public void Fonte(string texto) =>
        Texto(texto, Margem, Altura - Margem - (Descendente * Pt(9)), 9, Tema.Texto2);

    /// <summary>Escreve um texto (pode ter várias linhas, separadas por \n).</summary>
    public void Texto(string texto, float x, float y, double tamanho, SKColor cor, bool negrito = false,
        Horizontal ha = Horizontal.Esquerda, Vertical va = Vertical.LinhaDeBase, float rotacao = 0)
    {
        using var fonte = Fontes.Nova(tamanho, negrito);
        using var pincel = new SKPaint { Color = cor, IsAntialias = true };
        var linhas = texto.Split('\n');
        var (primeiraBase, entrelinha) = Bases(linhas.Length, fonte.Size, y, va);
        var alinhamento = ha switch
        {
            Horizontal.Centro => SKTextAlign.Center,
            Horizontal.Direita => SKTextAlign.Right,
            _ => SKTextAlign.Left,
        };

        Canvas.Save();
        if (rotacao != 0)
        {
            Canvas.RotateDegrees(rotacao, x, y);
        }

        for (var i = 0; i < linhas.Length; i++)
        {
            Canvas.DrawText(linhas[i], x, primeiraBase + (i * entrelinha), alinhamento, fonte, pincel);
        }

        Canvas.Restore();
    }

    /// <summary>Retângulo ocupado por um texto escrito com <see cref="Texto"/> (sem rotação).</summary>
    public static SKRect Caixa(string texto, float x, float y, double tamanho, bool negrito = false,
        Horizontal ha = Horizontal.Esquerda, Vertical va = Vertical.LinhaDeBase)
    {
        using var fonte = Fontes.Nova(tamanho, negrito);
        var linhas = texto.Split('\n');
        var largura = linhas.Max(l => fonte.MeasureText(l));
        var (primeiraBase, entrelinha) = Bases(linhas.Length, fonte.Size, y, va);
        var topo = primeiraBase - (Ascendente * fonte.Size);
        var baixo = primeiraBase + ((linhas.Length - 1) * entrelinha) + (Descendente * fonte.Size);
        var esquerda = ha switch
        {
            Horizontal.Centro => x - (largura / 2),
            Horizontal.Direita => x - largura,
            _ => x,
        };
        return new SKRect(esquerda, topo, esquerda + largura, baixo);
    }

    public static float LarguraDoTexto(string texto, double tamanho, bool negrito = false)
    {
        using var fonte = Fontes.Nova(tamanho, negrito);
        return texto.Split('\n').Max(l => fonte.MeasureText(l));
    }

    /// <summary>
    /// Caixa de uma linha de texto, em múltiplos do tamanho da fonte: quanto ela sobe e desce a partir da
    /// linha de base. Medidas nas figuras originais do Matplotlib com a fonte Inter.
    /// </summary>
    public const float Ascendente = 0.97f, Descendente = 0.25f;

    /// <summary>Linha de base da primeira linha e distância entre linhas (1,2 vez o tamanho, como no Matplotlib).</summary>
    private static (float PrimeiraBase, float Entrelinha) Bases(int linhas, float tamanho, float y, Vertical va)
    {
        var entrelinha = 1.2f * tamanho;
        var ascendente = Ascendente * tamanho;
        var altura = ((linhas - 1) * entrelinha) + ascendente + (Descendente * tamanho);
        var primeira = va switch
        {
            Vertical.Topo => y + ascendente,
            Vertical.Centro => y - (altura / 2) + ascendente,
            Vertical.Base => y - altura + ascendente,
            Vertical.CentroDaLinhaDeBase => y + (ascendente / 2),
            _ => y,
        };
        return (primeira, entrelinha);
    }

    public void Salvar(string caminho)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(caminho)!);
        using var imagem = _superficie.Snapshot();
        using var dados = imagem.Encode(SKEncodedImageFormat.Png, 100);
        using var arquivo = File.Create(caminho);
        dados.SaveTo(arquivo);
    }

    public void Dispose() => _superficie.Dispose();
}
