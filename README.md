# A expansão do universo medida com supernovas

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

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="figuras/historia-escuro.png">
  <img alt="Tamanho do universo ao longo do tempo: com energia escura o Big Bang foi há 12,4 bilhões de anos; só com matéria, há 8,9 bilhões" src="figuras/historia-claro.png">
</picture>

## A tensão de Hubble

O satélite Planck, que mediu a luz mais antiga do universo, chega a H₀ ≈ 67,4 e a uma idade de 13,8 bilhões de anos. As supernovas calibradas por estrelas cefeidas, como as daqui, dão H₀ ≈ 73. A diferença é grande demais para ser acaso e ainda não tem explicação aceita: é a chamada tensão de Hubble.

## Como foi feito

1. **Dados:** catálogo [Pantheon+](https://github.com/PantheonPlusSH0ES/DataRelease), com distâncias calibradas pelas cefeidas do projeto SH0ES.
2. **H₀:** média ponderada de velocidade ÷ distância para as 277 supernovas do "fluxo de Hubble" (0,023 < z < 0,15), com a correção de distância usada pela equipe SH0ES.
3. **Aceleração:** ajuste de um universo plano com matéria e energia escura (modelo ΛCDM) às 1.590 supernovas com z > 0,01, comparado com um universo vazio e com um universo só de matéria.

O passo a passo, com as explicações, está em [`analise.ipynb`](analise.ipynb).

## Rodar no seu computador

```bash
pip install -r requirements.txt
jupyter lab analise.ipynb
```

Na primeira execução o notebook baixa o catálogo (cerca de 0,6 MB) para a pasta `dados/`.

## Limitações

- O ajuste usa só o erro individual de cada supernova, sem a matriz de covariância completa da análise oficial. Por isso a incerteza da fração de matéria sai subestimada (o resultado oficial do Pantheon+ é Ωm = 0,334 ± 0,018; aqui, 0,35).
- O H₀ herda a calibração de distâncias do SH0ES: a conta final foi refeita, não a escada de distâncias inteira.

## Fontes

- Scolnic, D. et al. (2022). *The Pantheon+ Analysis: The Full Data Set and Light-curve Release*. ApJ 938, 113.
- Brout, D. et al. (2022). *The Pantheon+ Analysis: Cosmological Constraints*. ApJ 938, 110.
- Riess, A. G. et al. (2022). *A Comprehensive Measurement of the Local Value of the Hubble Constant with 1 km/s/Mpc Uncertainty from the Hubble Space Telescope and the SH0ES Team*. ApJL 934, L7.
- Planck Collaboration (2020). *Planck 2018 results. VI. Cosmological parameters*. A&A 641, A6.
