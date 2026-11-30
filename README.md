# A expansão do universo medida com supernovas

[![CI](https://github.com/ixdarlan/lei-de-hubble-supernovas/actions/workflows/ci.yml/badge.svg)](https://github.com/ixdarlan/lei-de-hubble-supernovas/actions/workflows/ci.yml)
![.NET 10](https://img.shields.io/badge/.NET-10%20LTS-512bd4)
[![Código: MIT](https://img.shields.io/badge/c%C3%B3digo-MIT-blue)](LICENSE)
[![Texto e figuras: CC BY 4.0](https://img.shields.io/badge/texto%20e%20figuras-CC%20BY%204.0-lightgrey)](LICENSE-CONTEUDO.md)

Com 1.701 medições públicas de supernovas dá para refazer três grandes descobertas da cosmologia: que o universo se expande, quantos anos ele tem e que a expansão está acelerando.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="figuras/lei-de-hubble-escuro.png">
  <img alt="Velocidade de afastamento contra distância de 277 supernovas, alinhadas numa reta com inclinação de 73,2 km/s por megaparsec" src="figuras/lei-de-hubble-claro.png">
</picture>

## O que os dados mostram

- **O universo se expande a 73,2 km/s por megaparsec.** Uma galáxia a 326 milhões de anos-luz se afasta de nós a cerca de 7.300 km/s.
- **A expansão está acelerando.** As supernovas distantes estão mais longe do que estariam num universo vazio, e um universo só com matéria não consegue explicar os dados.
- **A energia escura é cerca de 65% do universo**, e a aceleração começou há uns 5 bilhões de anos.
- **O universo tem cerca de 12,4 bilhões de anos.** Sem energia escura teria só 8,9 bilhões, menos que a idade das estrelas mais antigas que conhecemos.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="figuras/aceleracao-escuro.png">
  <img alt="Diferença de distância das supernovas em relação a um universo vazio: os dados acompanham o modelo com energia escura e se afastam do modelo só com matéria" src="figuras/aceleracao-claro.png">
</picture>

| Universo comparado às 1.590 supernovas | χ² (quanto menor, melhor) | H₀ que melhor se ajusta |
| --- | ---: | ---: |
| matéria + energia escura (35% e 65%) | 684,6 | 73,0 |
| vazio | 721,1 | 71,2 |
| só matéria | 1.336,9 | 67,4 |

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="figuras/historia-escuro.png">
  <img alt="Tamanho do universo ao longo do tempo: com energia escura o Big Bang foi há 12,4 bilhões de anos; só com matéria, há 8,9 bilhões" src="figuras/historia-claro.png">
</picture>

## A tensão de Hubble

O satélite Planck, que mediu a luz mais antiga do universo, chega a H₀ ≈ 67,4 e a uma idade de 13,8 bilhões de anos. As supernovas calibradas por estrelas cefeidas, como as daqui, dão H₀ ≈ 73. A diferença é grande demais para ser acaso e ainda não tem explicação aceita: é a chamada tensão de Hubble.

## Como foi feito

1. **Dados:** catálogo [Pantheon+](https://github.com/PantheonPlusSH0ES/DataRelease), com distâncias calibradas pelas cefeidas do projeto SH0ES. A análise usa uma cópia congelada do arquivo (veja [Reprodutibilidade](#reprodutibilidade)).
2. **H₀:** média ponderada de velocidade ÷ distância para as 277 supernovas do "fluxo de Hubble" (0,023 < z < 0,15), com a correção de distância usada pela equipe SH0ES (q₀ = −0,55, j₀ = 1).
3. **Aceleração:** ajuste de um universo plano com matéria e energia escura (modelo ΛCDM) às 1.590 supernovas com z > 0,01, por χ² com Nelder-Mead, comparado com um universo vazio e com um universo só de matéria.
4. **Idade:** integral do tempo de expansão no universo ajustado (Gauss-Kronrod adaptativo) e o momento em que a expansão passou de freada a acelerada.

O código está em C# (.NET 10). [`src/Hubble/Analise.cs`](src/Hubble/Analise.cs) segue a mesma ordem do texto acima, e as contas estão em [`src/Hubble/Cosmologia/`](src/Hubble/Cosmologia).

## Rodar no seu computador

É preciso o [SDK do .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0). Da raiz do repositório:

```bash
dotnet run --project src/Hubble.Cli -- tudo
```

| Comando | O que faz |
| --- | --- |
| `verificar` | confere o arquivo de `dados/` com o manifesto |
| `analisar` | mostra todos os resultados: a tabela e os números deste README |
| `figuras` | desenha as três figuras em `figuras/`, nos temas claro e escuro |
| `tudo` | `analisar` + `figuras` |
| `atualizar` | baixa o catálogo de novo (cerca de 0,6 MB) e regrava a cópia congelada |

Testes: `dotnet test`. Eles conferem as contas com universos de resposta conhecida (vazio, só matéria, dados sintéticos) e recalculam cada número deste README a partir da cópia congelada.

A primeira versão da análise foi um notebook em Python. Ela está na tag [`v1-python`](https://github.com/ixdarlan/lei-de-hubble-supernovas/tree/v1-python), e a versão em C# chega aos mesmos números.

## Reprodutibilidade

- **Dados congelados.** O catálogo está em `dados/` (0,2 MB comprimido), baixado de um commit fixo do repositório oficial. [`dados/manifesto.json`](dados/manifesto.json) guarda a URL, a data do download e o hash SHA-256. Toda leitura confere o hash e avisa se algo mudou.
- **Versões travadas.** O SDK está fixado em [`global.json`](global.json), e as versões dos pacotes em [`Directory.Packages.props`](Directory.Packages.props) e nos `packages.lock.json`.
- **Mesma aparência em qualquer máquina.** As figuras usam a fonte Inter, que vem no repositório (`fontes/`, licença OFL), e são desenhadas com SkiaSharp.
- **Conferência automática.** A cada envio ao GitHub, o [CI](.github/workflows/ci.yml) confere os dados, roda os testes, refaz a análise e as figuras e verifica a formatação.

## Estrutura

```
dados/                  cópia congelada do Pantheon+ + manifesto com o hash
figuras/                as figuras do README (claro e escuro)
fontes/                 Inter (OFL)
src/Hubble/             biblioteca: dados, cosmologia, figuras, relatório
src/Hubble.Cli/         linha de comando (verificar, analisar, figuras, atualizar)
testes/Hubble.Testes/   testes xUnit
```

## Limitações

- O ajuste usa só o erro individual de cada supernova, sem a matriz de covariância completa da análise oficial. Por isso a incerteza da fração de matéria sai subestimada (o resultado oficial do Pantheon+ é Ωm = 0,334 ± 0,018; aqui, 0,35 ± 0,02).
- O H₀ herda a calibração de distâncias do SH0ES: a conta final foi refeita, não a escada de distâncias inteira.
- O ajuste principal supõe um universo plano (sem curvatura).

## Como citar

Use o botão **Cite this repository** do GitHub (gerado a partir de [`CITATION.cff`](CITATION.cff)). As referências estão em BibTeX em [`referencias.bib`](referencias.bib).

## Licença

Código sob [MIT](LICENSE); texto e figuras sob [CC BY 4.0](LICENSE-CONTEUDO.md). Os dados são do Pantheon+ e devem ser citados pelos artigos abaixo.

## Fontes

- Scolnic, D. et al. (2022). *The Pantheon+ Analysis: The Full Data Set and Light-curve Release*. ApJ 938, 113. [doi:10.3847/1538-4357/ac8b7a](https://doi.org/10.3847/1538-4357/ac8b7a)
- Brout, D. et al. (2022). *The Pantheon+ Analysis: Cosmological Constraints*. ApJ 938, 110. [doi:10.3847/1538-4357/ac8e04](https://doi.org/10.3847/1538-4357/ac8e04)
- Riess, A. G. et al. (2022). *A Comprehensive Measurement of the Local Value of the Hubble Constant with 1 km/s/Mpc Uncertainty from the Hubble Space Telescope and the SH0ES Team*. ApJL 934, L7. [doi:10.3847/2041-8213/ac5c5b](https://doi.org/10.3847/2041-8213/ac5c5b)
- Planck Collaboration (2020). *Planck 2018 results. VI. Cosmological parameters*. A&A 641, A6. [doi:10.1051/0004-6361/201833910](https://doi.org/10.1051/0004-6361/201833910)
