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
- Cada bioma tem **de 2 a 7 camadas**, do fundo para a frente (céu, montanhas, nuvens, árvores, chão). A imagem inteira tem **9 unidades de altura** (16 de largura, o dobro da tela) e a **linha dos pés** dela fica no Y do chão do Core.
- Cada camada tem 4 cópias da imagem lado a lado, reposicionadas a cada frame conforme a câmera anda. Nada é criado durante o jogo. Todas ficam atrás dos bonecos (ordem de desenho −35 a −29).
- Cada camada anda numa fração da velocidade do chão (**paralaxe**): 0 = parada com a câmera (céu), 1 = junto com o mundo (chão). Ex. da floresta: céu 0, fundo 0,15, meio 0,35, árvores da frente 0,7, chão 1.
- Imagens que emendam dos lados (os cenários da CraftPix) repetem normais. As que não emendam (`Mirror`, cenários antigos) alternam **normal e espelhada** (A, A invertida, A…): a borda de uma é igual à da vizinha e a emenda some.
```
ciclo = larguraDaImagem × (espelhada ? 2 : 1)
rolagem = (rolagem + Δcâmera × fatorParalaxe) mod ciclo
cópia k (−1, 0, 1, 2) em x = xCâmera − rolagem + k × largura;  espelhada se Mirror e k ímpar
topoDaImagem = yPés + linhaDosPés × alturaDaImagem
y da camada (pivô no meio de cima) = topoDaImagem − topoDaCamada × alturaDaImagem
```
- Acima da imagem, o fundo da câmera tem a **cor do céu** (média da primeira linha da primeira camada); abaixo dela, um retângulo com a **cor da terra** (média da última linha opaca da última camada) preenche até a borda da tela.

### Biomas
Quatro biomas em camadas (CraftPix, ver [arte de terceiros](arte-de-terceiros.md)), na ordem: **floresta**, **campo com castelo**, **deserto**, **floresta mágica**. Se os arquivos da CraftPix não estiverem na máquina (não vão para o Git), a cena usa os três antigos (**campo**, **montanhas**, **deserto**, com 2 camadas cada). Mudam com a fase e repetem depois do último:
```
bioma = piso((fase − 1) / fasesPorBioma) mod quantidadeDeBiomas        fasesPorBioma = 5
```
A troca é imediata ao mudar de fase.

### Clima (partículas de ambiente)
Partículas que flutuam no ar, na frente do cenário e atrás dos bonecos (ordem de desenho −20), com cor, vento e gravidade de cada bioma:

| Bioma | Partícula | Cor | Vento | Gravidade |
|---|---|---|---|---|
| Floresta | vaga-lumes | verde-amarelo | 0,15 | sobe de leve |
| Campo com castelo | brasas | laranja | 0,3 | sobe |
| Deserto | areia ao vento | bege, fraca | −1,2 (para a esquerda) | cai de leve |
| Floresta mágica | faíscas | lilás | 0,1 | sobe |

Uma caixa de 10 × 15 unidades presa à câmera solta ~6 partículas por segundo, que vivem 7 s (no máximo 40 no ar), aparecem e somem devagar (alfa 0 → 1 → 0) e balançam com ruído. Elas ficam no mundo: quando o herói corre, ficam para trás, o que reforça a sensação de movimento. Na troca de bioma as que já estão no ar mudam de cor junto. Com os cenários antigos (3 biomas), usa os três primeiros climas.

## Onde está no código
- `Core/Formulas/BiomeFormula.cs` — qual bioma em cada fase (`StageConfig.StagesPerBiome`).
- `Presentation/SideScrollCamera.cs` — largura fixa, seguir o herói, área livre.
- `Presentation/ParallaxBackground.cs` — camadas, espelhamento, céu e terra, troca de bioma.
- `Presentation/WorldPresenter.cs` — troca o bioma quando a fase muda.
- `Presentation/AmbientParticles.cs` — clima por bioma (um `ParticleSystem` preso à câmera); valores no `TestSceneBuilder` (`AmbientWeathers`).
- `EditorTools/TestSceneBuilder.cs` — monta as 7 × 4 cópias e escolhe entre os cenários em camadas e os antigos.
- `EditorTools/ThirdPartyArtImporter.cs` — lê os manifestos dos cenários (camadas, paralaxe, pés, espelhar) e calcula as cores de céu e terra.
- `tools/art/ThirdPartyArtProcessor.cs` — reduz e corta as camadas e mede a linha dos pés e a emenda.
- Arte: ver [arte](arte.md).
- Testes: `Tests/EditMode/Formulas/BiomeFormulaTests.cs`.

## Casos especiais
- **Recentralização do mundo** (ver [movimentação](movimentacao.md)): a câmera pula junto com o mundo; o cenário desconta esse pulo para não "rolar" de repente.
- **Tela muito alta** (celular 9:19,5): a largura continua 8; sobra mais céu e terra acima e abaixo.
- **Janela larga no PC**: o `CameraAspectFitter` limita a área a 9:16 e põe faixas pretas nos lados.
- **Imagem mais estreita que a tela**: as 4 cópias deixariam buraco; aumentar a quantidade de cópias no `TestSceneBuilder`.
- **Clima e recentralização**: as partículas no ar andam junto com o mundo (`AmbientParticles.ShiftWorld`).
- **Mais biomas que climas**: os climas repetem em ciclo.
- **Bioma com mais de 7 camadas**: as que passarem não aparecem; aumentar `MaxBackgroundLayers`.
