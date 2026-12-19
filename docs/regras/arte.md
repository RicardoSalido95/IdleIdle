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

Também gera, em `Art/Generated/`: flecha, seta da aba, quadrados de cor (barra de vida, terra) e as texturas e materiais dos efeitos de combate (faísca, estrela).

### Animação com volume "3D"
A arte atual é **uma imagem por personagem**, então as animações são feitas por código (`CharacterView` e filhas) e o volume vem de um shader próprio. Nenhum pacote extra.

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
| Parado | Respira, muda o peso de perna e gira um pouco em Y | Respira e gira em Y; o que voa (monstro 4) flutua, balança e gira mais |
| Ataque | Tranco da corda: o corpo vai para trás e volta em mola | Bote esticado, inclinado à frente (começa já no avanço, porque o dano chega junto com o evento) |
| Golpe | Flash branco, cor vermelha, tremida em mola empurrada para trás e achatamento | Igual, empurrado para a direita |
| Entrada / volta | Depois de ser derrotado, reaparece girando em Y e "estoura" no tamanho | Aparece "estourando" do chão com um pulinho |
| Morte | — | Pula, gira em Y mostrando o verso, tomba, encolhe e some |

- Cada monstro começa num ponto diferente do ciclo (fase pelo Id × razão áurea), para não andarem todos no mesmo passo.
- As curvas (mola amortecida, entrada com sobra, pulo) ficam em `ProceduralMotion`, escritas por extenso.
- Todos os valores (alturas, graus, durações) são campos ajustáveis no Inspector dos prefabs `Hero` (na cena) e `Enemy`.
- Custo: um material só para todos os bonecos (valores por boneco via `MaterialPropertyBlock`, enviados só quando mudam); a cor do sprite só é reescrita durante o golpe e a morte.

Os efeitos do golpe (números de dano, faíscas, clarão, nuvem da morte, rastro da flecha e tremida da câmera) estão em [efeitos-de-combate.md](efeitos-de-combate.md).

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
