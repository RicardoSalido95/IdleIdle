# Cenário: mundo horizontal, paralaxe e biomas

## Objetivo
Mostrar a batalha como um jogo de corrida lateral (o herói corre para a direita e os monstros vêm ao encontro dele) dentro de uma tela em **retrato**, com o cenário se gerando sem fim.

## Descrição

### Câmera
- Mostra sempre **8 unidades de largura de mundo**, em qualquer celular ou janela de PC: o alcance do arco (5,5) cabe na tela e os monstros nascem fora dela, à direita.
- Segue o herói em X **rigidamente**: o herói fica parado a 22% da largura da tela, a partir da esquerda; o cenário é que corre.
- Na vertical, o **chão** fica a 22% da área livre (entre a barra do topo e a aba de baixo). Quando a aba de atributos abre, a área livre diminui e a câmera sobe suavemente com ela.
```
tamanhoOrtográfico = larguraVisível / aspecto / 2
xCâmera = xHerói + (0,5 − 0,22) × larguraVisível
fraçãoDoChão = baseLivre + (topoLivre − baseLivre) × 0,22
yCâmera = yChão − (fraçãoDoChão − 0,5) × alturaVisível
```

### Cenário infinito com paralaxe
- Cada bioma tem **duas camadas** cortadas da paisagem original: **fundo** (céu, montanhas) e **chão** (onde os pés pisam).
- Cada camada tem 4 cópias da imagem lado a lado, reposicionadas a cada frame conforme a câmera anda. Nada é criado durante o jogo.
- O chão anda junto com o mundo; o fundo anda a **35%** da velocidade: dá sensação de profundidade.
- As imagens não emendam dos lados, então as cópias se alternam **normal e espelhada** (A, A invertida, A…): a borda de uma é igual à da vizinha e a emenda some.
```
rolagem = (rolagem + Δcâmera × fatorParalaxe) mod (2 × larguraDaImagem)
cópia k (−1, 0, 1, 2) em x = xCâmera − rolagem + k × largura;  espelhada se k for ímpar
```
- Acima da imagem, o fundo da câmera tem a **cor do céu** (média da primeira linha da camada de fundo); abaixo do chão, um retângulo com a **cor da terra** (média da última linha) preenche até a borda da tela.

### Biomas
Três biomas, na ordem da arte: **campo**, **montanhas**, **deserto**. Mudam com a fase e repetem depois do último:
```
bioma = piso((fase − 1) / fasesPorBioma) mod quantidadeDeBiomas        fasesPorBioma = 5
```
A troca é imediata ao mudar de fase.

## Onde está no código
- `Core/Formulas/BiomeFormula.cs` — qual bioma em cada fase (`StageConfig.StagesPerBiome`).
- `Presentation/SideScrollCamera.cs` — largura fixa, seguir o herói, área livre.
- `Presentation/ParallaxBackground.cs` — camadas, espelhamento, céu e terra, troca de bioma.
- `Presentation/WorldPresenter.cs` — troca o bioma quando a fase muda.
- `EditorTools/TestSceneBuilder.cs` — monta as camadas e calcula as cores de céu e terra.
- Arte: ver [arte](arte.md).
- Testes: `Tests/EditMode/Formulas/BiomeFormulaTests.cs`.

## Casos especiais
- **Recentralização do mundo** (ver [movimentação](movimentacao.md)): a câmera pula junto com o mundo; o cenário desconta esse pulo para não "rolar" de repente.
- **Tela muito alta** (celular 9:19,5): a largura continua 8; sobra mais céu e terra acima e abaixo.
- **Janela larga no PC**: o `CameraAspectFitter` limita a área a 9:16 e põe faixas pretas nos lados.
- **Imagem mais estreita que metade da tela**: as 4 cópias deixariam buraco; aumentar a quantidade de cópias no `TestSceneBuilder`.
