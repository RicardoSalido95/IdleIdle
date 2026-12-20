# Arte: personagens, monstros e cenário

## Objetivo
Registrar de onde vem a arte, como ela é preparada para o Unity e como trocar por arte nova (inclusive modelos 3D).

## Descrição

### Origem
Imagens enviadas, guardadas intocadas em `Assets/_Project/Art/Source/`:
| Arquivo | Conteúdo |
|---|---|
| `Hero/Hero_{Idle,Run,Shoot,Hit,Down}.png` | Herói arqueiro em 5 poses (parado, correndo, atirando, levando golpe, caído), geradas por IA com fundo transparente ([pedido](arte-pedido-gpt.md)). As 4 primeiras vieram em `.webp` e foram convertidas para PNG sem perda |
| `Landscapes.png` | Três paisagens empilhadas: campo, montanhas, deserto |
| `Monsters.png` | Folha com 6 monstros (Freepik), fundo branco e crédito no rodapé |

> A folha de monstros é do Freepik ("designed by freepik.com"): a licença gratuita deles exige dar o crédito no jogo (ex.: na tela de créditos). Verificar a licença de cada imagem antes de publicar.

### Preparação (`tools/art/ProcessArt.ps1`)
Roda no Windows PowerShell, sem instalar nada:
```powershell
powershell -ExecutionPolicy Bypass -File tools/art/ProcessArt.ps1
```
1. **Herói**: cada pose fica só com o boneco (a maior mancha e os pedaços cujo centro cai dentro dela; somem restos que tocam a borda e traços de efeito soltos). Corta justo e deixa o pivô no meio de baixo: nas poses em pé (parado, atirando) é o meio dos pés; nas outras (correndo, no ar, caído), o meio do desenho. Todas são reduzidas pela mesma escala, que deixa a pose parada com 512 px de altura, para o boneco não mudar de tamanho ao trocar de pose.
2. **Fundo branco → transparente** (monstros e arte antiga): inunda a partir das bordas tudo que é quase branco (os três canais ≥ 228). Áreas brancas grandes presas dentro do desenho (ex.: entre a corda e o arco) também saem; olhos e dentes, que são pequenos, ficam. As bordas claras viram semitransparentes, sem halo branco.
3. **Monstros**: cada monstro é um conjunto de manchas ligadas; as 6 maiores são os corpos e os pedaços soltos vão para o mais próximo. O crédito do rodapé é descartado.
4. **Paisagens**: separadas pelas faixas brancas e cortadas em **fundo** e **chão** (corte logo acima da faixa onde os bonecos pisam: 74%, 80% e 84% da altura).

Saída: `Art/Characters/Hero_{Idle,Run,Shoot,Hit,Down}.png`, `Art/Monsters/Monster1..6.png`, `Art/Backgrounds/{Meadow,Mountains,Desert}{Far,Ground}.png`.

> Os monstros (`Monster1..6`) e as paisagens antigas continuam sendo gerados, mas a cena agora usa a arte de terceiros abaixo. As paisagens antigas só voltam se os cenários da CraftPix não estiverem na máquina.

### Arte de terceiros (`tools/art/ProcessThirdPartyArt.ps1`)
Pacotes baixados em `ThirdPartyArt/` (licenças em [arte-de-terceiros.md](arte-de-terceiros.md)):
```powershell
powershell -ExecutionPolicy Bypass -File tools/art/ProcessThirdPartyArt.ps1
```
1. **Monstros** (Orc, Ogre, Goblin): de cada um entram 5 animações do pacote, **81 quadros** no total: andar (*Walking*, 24), parado (*Idle*, 18), golpe (*Slashing*, 12), dano (*Hurt*, 12) e morte (*Dying*, 15). O script mede a caixa que contém o boneco em **todos** os quadros e recorta todos nela, com os pés no meio. Assim o boneco não "pula" ao trocar de quadro. Depois reduz tudo pela escala que deixa o boneco parado com 240 px e cola numa folha só (~3300×2900, perto de quadrada). Grava ao lado um manifesto `.txt` com a célula, as colunas, o pivô dos pés e onde começa cada animação.
2. **Cenários** (floresta, campo com castelo, deserto, floresta mágica): reduz cada camada para 75% (1440×810) e corta as faixas transparentes de cima e de baixo (altura em múltiplo de 4, exigido pela compressão). Grava um manifesto por cenário com:
   - a ordem das camadas, a paralaxe e o topo de cada uma;
   - a **linha dos pés**: a primeira linha da camada do chão com 90% dos pixels opacos, mais 1,2%;
   - se precisa **espelhar**: só quando as bordas esquerda e direita diferem; nenhum dos 4 precisou.

Saída: `Art/ThirdParty/OpenGameArt/Monsters/{Orc,Ogre,Goblin}.{png,txt}` (no Git) e `Art/ThirdParty/CraftPix/Backgrounds/` (fora do Git).

### Importação (`IdleIdle → Teste → 2. Criar cena do jogo`)
O `TestSceneBuilder` configura cada imagem como sprite e monta prefabs e cena:
| | Tamanho no mundo | Pivô |
|---|---|---|
| Herói (5 poses) | pose parada com 2,4 de altura; as outras na mesma densidade | meio de baixo (0,5; 0) |
| Monstros (folha fatiada em quadros pelo `ThirdPartyArtImporter`) | corpo parado com 1,7 (Orc), 1,9 (Ogre) e 1,5 (Goblin); o Orc lançador (atirador) é a folha do Orc a 94% e arroxeada (`EnemyLook.Tint`), montada no `TestSceneBuilder` | pés, do manifesto |
| Cenários em camadas | imagem inteira com 9 de altura | meio de cima de cada camada |
| Paisagens antigas | 26 px por unidade (~8,6 de altura) | meio de cima |

A arte de terceiros é importada **comprimida**, com cerca de 1 byte por pixel: DXT5 no PC, ASTC ou ETC2 no Android. As folhas dos monstros aceitam até 4096 px. A arte antiga continua sem compressão.

Também gera, em `Art/Generated/`: flecha, seta da aba, quadrados de cor (barra de vida, terra) e as texturas e materiais dos efeitos de combate (faísca, estrela).

### Animação com volume "3D"
O herói e os monstros têm **animação quadro a quadro** (o herói só volta às poses soltas se a folha de pixel art não estiver na máquina). Os movimentos por código (`CharacterView` e filhas) somam-se ao desenho, e o volume vem de um shader próprio. Nenhum pacote extra.

**Quadros dos monstros** (`EnemyView` + `FrameClip`):
- **Prioridade**: golpe > dano > andar/parado. O dano chega a cada flecha; se ele mandasse, o golpe quase não apareceria.
- **Velocidades**:
  | Animação | Quadros por segundo | Duração | Repete |
  |---|---|---|---|
  | Andar | 30 | 0,8 s | sim |
  | Parado | 20 | — | sim |
  | Golpe | 24 | 0,5 s | não |
  | Dano | 30 | 0,4 s | não |
  | Morte | 20 | 0,75 s | não; fica no último quadro e some em 0,35 s |
- **Movimento por código**: com quadros desenhados, fica só 25% dele (passos, respiração e bote), para não brigar com o desenho. A morte não gira nem pula. Entrada, flash e tremida do golpe ficam inteiros.
- **Direção**: o desenho olha para a direita, então é espelhado com escala X negativa para encarar o herói. A inclinação e o empurrão do golpe trocam de sinal para continuar certos na tela.
- **Custo**: todos os quadros têm o mesmo tamanho, então trocar de quadro é só trocar o sprite, sem recalcular sombra nem sombreado. O sombreado leva em conta que o quadro ocupa só um pedaço da folha.
- **Sem quadros**: uma aparência sem quadros (`Idle` vazio) volta ao comportamento antigo, com imagem única e movimento todo por código.

**Quadros do herói** (`HeroView.HeroClips`, folha GandalfHardcore Archer, ver [arte de terceiros](arte-de-terceiros.md)):
- **Prioridade**: mira > golpe > corrida > parado. A mira vem antes do golpe porque os monstros batem a toda hora; se o golpe mandasse, o arco travaria no meio.
- **Disparo no ritmo do ataque**: a View mede o tempo entre um disparo e o seguinte (não conhece a velocidade de ataque). A cada flecha mostra o quadro 8 (a flecha saindo) e o acompanhamento até o fim do disparo. Depois puxa a corda de novo (quadros 1 a 7) em 80% do tempo que falta até o próximo disparo e segura a mira no quadro 7. Com ataque muito rápido, os quadros aceleram para o ciclo caber no intervalo. Intervalos acima de 3 s não contam (foi uma pausa).
- **Fim do combate**: sem disparo por 1,6 intervalo, ou andando, volta a ficar parado ou a correr.
- **Velocidades**:
  | Animação | Quadros | Quadros por segundo | Repete |
  |---|---|---|---|
  | Parado | 5 | 6 | sim |
  | Correr | 8 | 12 | sim |
  | Atirar | 11 | até 16 (segue o ritmo do ataque) | ciclo de mira |
  | Golpe | 5 | 16 | não |
  | Morte | 6 | 10 | não; fica no último quadro durante o tempo caído |
- **Pixel art**: importada com filtro Point e sem compressão, para os pixels ficarem nítidos. O corpo parado mede 2 unidades. Os balanços por código ficam bem leves (pulinho de 0,03, respiração de 0,8%, recuo pequeno, sem giro nem inclinação), porque esticar ou girar pixel art fica feio.
- **Flecha**: sai do pixel (50, 37) da célula, a ponta da flecha no quadro de mira (`HeroSheetArrowLaunchPixel` no `TestSceneBuilder`).
- **Custo**: os quadros têm o mesmo tamanho e os pés no mesmo ponto, então a troca é só do sprite, sem recalcular sombra nem sombreado.

**Poses do herói** (sem a folha, `HeroView` com desenhos soltos): o desenho troca conforme a ação, com prioridade golpe > disparo > corrida > parado:
| Pose | Quando aparece |
|---|---|
| Parado | Sem andar nem atirar |
| Correndo | Enquanto anda (peso de movimento > 0,5) |
| Atirando | 0,25 s depois de cada flecha |
| Golpe | 0,3 s depois de levar dano |
| Caído | Ao ser derrotado: fica 0,8 s no chão, some no último terço e então volta girando |

O sprite só é trocado quando a pose muda (sombra e sombreado são recalculados para o novo desenho). Pose sem desenho usa a seguinte; sem nenhum, fica o desenho atual. Os tempos são campos do `HeroView`. A flecha sai da mão do arco medida no desenho de disparo (`HeroArrowLaunchFraction` no `TestSceneBuilder`).

**Volume (shader `IdleIdle/Character3D`)**, aplicado a todos os bonecos:
- **Luz de borda** no lado da luz (de cima e da esquerda) e sombra na borda oposta: compara o alfa do pixel com o vizinho na direção da luz.
- **Mais escuro perto dos pés** e um pouco mais claro no alto, como luz vinda de cima.
- **Inclinação com os pés parados**: os vértices andam em X proporcional à altura (`desvio = inclinação × altura`).
- **Giro em Y**: a largura do desenho vira `cos(ângulo)` e o lado que se afasta escurece por `sen(ângulo)`. Passando de 90° aparece o verso (espelhado). Com câmera ortográfica é o mesmo que girar um cartão 3D.
- **Flash branco** no golpe.
- **Sombra no chão**: elipse suave nos pés, que encolhe quando o boneco sobe (`escala = máx(45%, 1 − altura × 0,35)`) e some junto com ele.

**Movimentos**:
| | Arqueiro | Monstros |
|---|---|---|
| Andar | Passada com pulinho, achata no apoio e estica no alto, corpo inclinado para frente | Passos com pulinho e gingado, achata no apoio, corpo inclinado rumo ao herói |
| Parado | Respira, muda o peso de perna e gira um pouco em Y | Quadros desenhados (parado), com um pouco de respiração por código |
| Ataque | Tranco da corda: o corpo vai para trás e volta em mola | Bote esticado, inclinado à frente (começa já no avanço, porque o dano chega junto com o evento) |
| Golpe | Flash branco, cor vermelha, tremida em mola empurrada para trás e achatamento | Igual, empurrado para a direita |
| Entrada / volta | Depois de ser derrotado, reaparece girando em Y e "estoura" no tamanho | Aparece "estourando" do chão com um pulinho |
| Morte | — | Quadros desenhados da queda; fica no último e some (sem quadros: pula, gira em Y, encolhe e some) |

- Cada monstro começa num ponto diferente do ciclo (fase pelo Id × razão áurea), para não andarem todos no mesmo passo.
- As curvas (mola amortecida, entrada com sobra, pulo) ficam em `ProceduralMotion`, escritas por extenso.
- Todos os valores (alturas, graus, durações) são campos ajustáveis no Inspector dos prefabs `Hero` (na cena) e `Enemy`.
- Custo: um material só para todos os bonecos (valores por boneco via `MaterialPropertyBlock`, enviados só quando mudam); a cor do sprite só é reescrita durante o golpe e a morte.

Os efeitos do golpe (números de dano, faíscas, clarão, nuvem da morte, rastro da flecha e tremida da câmera) estão em [efeitos-de-combate.md](efeitos-de-combate.md).

### Arte nova
O pedido pronto para gerar a arte final numa IA de imagem (herói, monstros, paisagens e ícones, com tamanhos e nomes de arquivo) está em [arte-pedido-gpt.md](arte-pedido-gpt.md) (herói e ícones) e em [arte-pedido-monstros-cenario.md](arte-pedido-monstros-cenario.md) (monstros e cenário animados, em folhas de quadros).

### Trocar por boneco com ossos ou modelo 3D
O caminho escolhido para o visual final é o **boneco 2D com ossos** (pacote 2D Animation; ver a [decisão](../decisoes/2026-12-19-animacao-2d-com-ossos.md)). O passo a passo está em [boneco-com-ossos.md](../fluxos/boneco-com-ossos.md). Em resumo, vale também para um modelo 3D (FBX):
1. Pôr o boneco (ou modelo) **dentro** do filho `Visual`, com o `Animator` nele (nunca no `Visual`, que recebe a pose por código).
2. Usar um *Animator Override Controller* do `Art/Animation/CharacterBase.controller` (menu *IdleIdle → Arte → Criar Animator padrão de personagem*): triggers `Attack`, `Hit`, `Die`, `Respawn` e bool `Running`.
3. Ligar o Animator no campo `_animator` do `HeroView`/`EnemyView` e baixar `_proceduralWeight`. Os mesmos eventos do Core passam a acionar o Animator; o resto (Core, câmera, cenário, efeitos) não muda.
4. Câmera ortográfica continua funcionando com 3D; luz direcional simples basta.

## Onde está no código
- `tools/art/ProcessArt.ps1`, `tools/art/ArtProcessor.cs` — preparação.
- `EditorTools/TestSceneBuilder.cs` — importação, prefabs, cena.
- `EditorTools/CharacterAnimatorBuilder.cs` — Animator padrão dos bonecos com ossos (`Art/Animation/`).
- `Presentation/CharacterView.cs` (pose, golpe, sombra, Animator e peso do movimento por código), `HeroView.cs`, `EnemyView.cs`, `ArrowView.cs` — animações.
- `Presentation/CharacterShading.cs` — envia inclinação, giro e flash ao shader; `Presentation/ProceduralMotion.cs` — curvas das animações.
- `Shaders/Character3D.shader` — volume "3D"; o material `Art/Generated/Character3D.mat` e a sombra `Art/Generated/Shadow.png` são gerados pelo `TestSceneBuilder`.

## Casos especiais
- **Material sem o shader dos bonecos** (ex.: trocado à mão por um de sprite comum): as animações continuam; só o volume (luz de borda, inclinação, sombreado de giro, flash branco) deixa de aparecer.
- **Modelo 3D no lugar do sprite**: os campos de sprite e sombra continuam opcionais; a pose (posição, giro, escala) segue valendo para o modelo.
- **Resolução baixa**: as paisagens têm ~350 px de largura e aparecem ampliadas (ficam suaves). Substituir por versões maiores com o mesmo nome e rodar de novo o passo de importação; se a proporção mudar, rever os cortes (`GroundCut`) e a linha dos pés (`BiomeFeetLine`).
- **Arte nova com fundo transparente**: o recorte de branco não estraga (não há branco ligado à borda).
- **Monstros encostando no arco**: o alcance dos monstros (2) foi escolhido para não sobrepor o desenho do arco.
