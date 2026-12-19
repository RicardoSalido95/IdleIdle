# Arte: personagens, monstros e cenário

## Objetivo
Registrar de onde vem a arte, como ela é preparada para o Unity e como trocar por arte nova (inclusive modelos 3D).

## Descrição

### Origem
Três imagens enviadas, guardadas intocadas em `Assets/_Project/Art/Source/`:
| Arquivo | Conteúdo |
|---|---|
| `Archer.png` | Herói arqueiro (render 3D, pose de tiro), fundo branco |
| `Landscapes.png` | Três paisagens empilhadas: campo, montanhas, deserto |
| `Monsters.png` | Folha com 6 monstros (Freepik), fundo branco e crédito no rodapé |

> A folha de monstros é do Freepik ("designed by freepik.com"): a licença gratuita deles exige dar o crédito no jogo (ex.: na tela de créditos). Verificar a licença de cada imagem antes de publicar.

### Preparação (`tools/art/ProcessArt.ps1`)
Roda no Windows PowerShell, sem instalar nada:
```powershell
powershell -ExecutionPolicy Bypass -File tools/art/ProcessArt.ps1
```
1. **Fundo branco → transparente**: inunda a partir das bordas tudo que é quase branco (os três canais ≥ 228). Áreas brancas grandes presas dentro do desenho (ex.: entre a corda e o arco) também saem; olhos e dentes, que são pequenos, ficam. As bordas claras viram semitransparentes, sem halo branco.
2. **Monstros**: cada monstro é um conjunto de manchas ligadas; as 6 maiores são os corpos e os pedaços soltos vão para o mais próximo. O crédito do rodapé é descartado.
3. **Paisagens**: separadas pelas faixas brancas e cortadas em **fundo** e **chão** (corte logo acima da faixa onde os bonecos pisam: 74%, 80% e 84% da altura).

Saída: `Art/Characters/Archer.png`, `Art/Monsters/Monster1..6.png`, `Art/Backgrounds/{Meadow,Mountains,Desert}{Far,Ground}.png`.

### Importação (`IdleIdle → Teste → 2. Criar cena do jogo`)
O `TestSceneBuilder` configura cada imagem como sprite e monta prefabs e cena:
| | Tamanho no mundo | Pivô |
|---|---|---|
| Arqueiro | 2,4 de altura | nos pés (33% da largura) |
| Monstros | 125 px por unidade (mantém a proporção da folha) | base, no centro |
| Paisagens | 26 px por unidade (~8,6 de altura) | centro |

Também gera, em `Art/Generated/`: flecha, seta da aba e quadrados de cor (barra de vida, terra).

### Animação
A arte atual é **uma imagem por personagem**, então as animações são feitas por código (`CharacterView` e filhas):
- **Arqueiro**: pulinho e inclinação ao correr, respiração parado, recuo e achatamento ao disparar, flecha saindo da ponta do arco.
- **Monstros**: gingado ao andar, flutuação do que voa (monstro 4), bote ao atacar, piscar vermelho ao levar flecha, barra de vida e encolher/sumir ao morrer.

### Trocar por modelo 3D
O pedido é herói e monstros em 3D. As imagens recebidas são 2D (o arqueiro é um render de um modelo 3D), por isso entram como sprites por enquanto. Para usar modelos 3D com animação de verdade:
1. Importar o modelo (FBX) com as animações (correr, atirar, levar dano).
2. No prefab, trocar o sprite do filho `Visual` pelo modelo e adicionar um `Animator` com o trigger `Attack`, o trigger `Hit` e o bool `Running`.
3. Ligar o Animator no campo `_animator` do `HeroView`/`EnemyView`. Os mesmos eventos do Core passam a acionar o Animator; o resto (Core, câmera, cenário) não muda.
4. Câmera ortográfica continua funcionando com 3D; luz direcional simples basta.

## Onde está no código
- `tools/art/ProcessArt.ps1`, `tools/art/ArtProcessor.cs` — preparação.
- `EditorTools/TestSceneBuilder.cs` — importação, prefabs, cena.
- `Presentation/CharacterView.cs`, `HeroView.cs`, `EnemyView.cs`, `ArrowView.cs` — animações.

## Casos especiais
- **Resolução baixa**: as paisagens têm ~350 px de largura e aparecem ampliadas (ficam suaves). Substituir por versões maiores com o mesmo nome e rodar de novo o passo de importação; se a proporção mudar, rever os cortes (`GroundCut`) e a linha dos pés (`BiomeFeetLine`).
- **Arte nova com fundo transparente**: o recorte de branco não estraga (não há branco ligado à borda).
- **Monstros encostando no arco**: o alcance dos monstros (2) foi escolhido para não sobrepor o desenho do arco.
