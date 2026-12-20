# Efeitos de combate

## Objetivo
Dar peso a cada golpe, no estilo dos idle RPG 2D de anime: o jogador sente o acerto, vê quanto tirou e reconhece o crítico de longe. São só desenho: nenhum efeito muda regra de jogo.

## Descrição

| Efeito | Quando | Como fica |
|---|---|---|
| **Número de dano** | A flecha acerta um monstro (`EnemyHit`) | Branco, "estoura" (cresce 35% além e volta), sobe ~110 px desacelerando, escorrega para um lado e some no último terço de 0,8 s |
| **Número crítico** | Golpe crítico do herói | Igual, 45% maior, dourado e com `!` (`123!`) |
| **Dano no herói** | Um monstro acerta o herói (`HeroHit`) | Vermelho, com `-` na frente, 15% menor, sai de cima da cabeça |
| **Faíscas** | Acerto no monstro | 6 riscos claros (14 dourados no crítico) que voam do meio do corpo, caem com gravidade e encolhem em 0,2 a 0,4 s |
| **Clarão** | Acerto no monstro | Estrela de 4 pontas que cresce e some em 0,14 s; 0,9 unidade (1,8 dourada no crítico) |
| **Faíscas vermelhas** | Herói apanha | 5 riscos vermelhos na altura do peito |
| **Nuvem da morte** | Monstro morre (`EnemyDied`) | 10 bolas brancas macias que se espalham devagar e sobem, mais 8 brilhos dourados |
| **Rastro da flecha** | Flecha em voo | Faixa de luz de 0,12 s atrás da flecha, afinando até sumir |
| **Tremida da câmera** | Crítico (força 0,35) e herói apanhando (0,25) | Ver fórmula abaixo |
| **Moedas** | Monstro morre com ouro (`EnemyDied`) | 2 moedas (8 no chefe, pelo `EnemyDiedEvent.IsBoss`) saltam de ~0,9 unidade acima dos pés, se espalham 90 px para cima em 0,3 s e voam em arco até o ouro do topo em 0,5 s, girando de lado (largura = |cos| do giro) e encolhendo até 60%. Cada moeda que chega faz o número do ouro pular |
| **Pulo do número** | Moeda chega ao ouro; herói sobe de nível | O texto cresce até 15% e volta numa meia senoide em 0,22 s (`UiPunch`) |
| **Anúncio de fase** | A fase sobe (`StageChanged`) | "Fase N" dourado e grande no meio do campo; embaixo, "Novo monstro: Ogro (tanque)" se algum tipo começa nesta fase, senão "Novo cenário" se o cenário troca, senão nada |
| **Anúncio do chefe** | O chefe entra (`EnemySpawned` com `IsBoss`) | "CHEFE!" vermelho e "Derrote em 30 s" (o prazo do balanceamento) |
| **Subida de nível** | O nível sobe (`HeroLevelChanged`) | 28 estrelinhas douradas nascem numa faixa em volta dos pés e sobem acelerando por 0,7 a 1,1 s, mais um clarão dourado de 2,8 unidades no peito |

**Tremida da câmera** (modelo de "trauma"):
```
força   = mín(1, força + pedido)                 cada pedido soma
efeito  = força²                                 golpes fracos quase não tremem; fortes marcam
desvio  = (ruídoX, ruídoY) × 0,18 unidade × efeito   ruído de Perlin em [−1, 1], 22 ciclos/s
força  -= 2,2 × segundos                         some em menos de meio segundo
```
A câmera só desloca, não gira: a HUD (Canvas *Screen Space - Camera*) acompanha a câmera e giraria junto. Assim o mundo treme e a HUD fica parada.

**Anúncios**: entram crescendo de 160% até 100% em 0,25 s (`escala = 1,6 → 1` com `1 − (1 − t)²`), ficam 1,3 s e somem em 0,35 s. Chegando outro no meio, entra numa fila de 4 e aparece em seguida; com a fila cheia (muitas fases seguidas no 3x), o novo é descartado. Só anuncia fase **maior** que a última vista: carregar o save e Renascer (volta à fase 1) não anunciam, e o nível que o jogo já começa não dispara brilho nem pulo. Monstro novo ganha do cenário novo quando os dois caem na mesma fase.

**Moedas**: o ângulo do salto da n-ésima moeda é `frac(n × 0,618034) × 180°`, a mesma razão áurea dos números, para as moedas de uma morte não saírem juntas. O ouro já entrou na carteira na hora da morte; as moedas são só desenho.

**Espalhamento dos números**: o desvio lateral do n-ésimo número é `(frac(n × 0,618034) × 2 − 1) × 60 px` (sequência da razão áurea), que alterna os lados sem repetir e sem sortear.

**Valor mostrado**: o dano é arredondado para cima (`0,4` aparece como `1`, nunca `0`) e abreviado como os outros números do jogo (ver [numeros-na-tela.md](numeros-na-tela.md)).

**Efeitos das habilidades** (detalhes em [habilidades](habilidades.md)): o `SkillEffectPlayer` toca animações quadro a quadro de um pool fixo de sprites (24, o mais antigo é cortado se faltar) e some com transparência no último terço de cada animação. As explosões de fogo e gelo (3 unidades, 12 fps) usam só os 8 primeiros quadros da folha: o resto é fumaça escura que cobria o monstro. A queimadura mostra número laranja e menor (`_burnColor`, `_burnScale` no `DamageNumbers`) e só uma faísca de fogo, sem tranco, clarão ou tremida. Flechas de fogo e gelo trocam a cor do desenho e do rastro (gradientes criados uma vez no `Awake`); monstros queimando ou lentos e o herói no Foco ganham uma cor por cima (`CharacterView.SetStatusTint`, que só repinta quando a cor muda).

Todos os valores acima são campos ajustáveis no Inspector (`DamageNumbers` na HUD, `CombatEffects` e `SkillEffectPlayer` em *World*, `SideScrollCamera` na câmera, `TrailRenderer` no prefab `Arrow`).

## Onde está no código
- `Core/Simulation/GameEventData.cs` — `EnemyHitEvent` e `HeroHitEvent` levam a posição (X, Y dos pés) de quem apanhou, para a UI saber onde mostrar o número.
- `UI/DamageNumbers.cs` — números de dano (pool de textos, Canvas próprio).
- `UI/GoldFlyout.cs` — moedas que voam até o ouro (pool de imagens, Canvas próprio).
- `UI/AnnouncementBanner.cs` — anúncio de fase e de chefe (fila fixa, Canvas próprio); textos em `UI/Formatting/AnnouncementText.cs` e nomes dos monstros em `UI/Formatting/MonsterNames.cs` (os mesmos da tela "Como jogar").
- `UI/UiPunch.cs` — pulo dos textos do ouro e do nível.
- `UI/HudPresenter.cs` — liga moedas e anúncios à simulação e faz o nível pular.
- `Presentation/CombatEffects.cs` — faíscas, clarão, nuvem e brilhos da subida de nível (quatro `ParticleSystem`), pede a tremida.
- `Presentation/WorldPresenter.cs` — chama os efeitos a partir dos eventos, no meio do corpo do monstro (`HitHeight`).
- `Presentation/SideScrollCamera.cs` — `AddShake` e a tremida.
- `Presentation/ArrowView.cs` — liga e apaga o rastro.
- `Core/Simulation/GameEventData.cs` — `EnemyDiedEvent.IsBoss` diz se quem morreu era o chefe.
- `EditorTools/TestSceneBuilder.cs` — gera as texturas `Spark.png` e `Star.png`, `Coin.png`, os materiais `SparkEffect`, `StarEffect`, `PuffEffect` e `TrailEffect` em `Art/Generated/` e monta tudo na cena.
- Testes: `Tests/EditMode/UI/AnnouncementTextTests.cs` (textos dos anúncios) e `Tests/EditMode/Simulation/BossFightTests.cs` (`IsBoss` na morte do chefe).

## Desempenho
- Cada tipo de partícula é **um só** `ParticleSystem` em espaço do mundo, sem emissão própria: o código move o emissor até o golpe e chama `Emit`. Todos os golpes saem na mesma chamada de desenho e nada é criado durante o jogo.
- Limite de partículas por sistema (faíscas 240, clarões 40, nuvens 120, brilhos de nível 60) segura os picos de muitos ataques por segundo.
- Os números de dano usam um pool fixo de 24 textos; se todos estiverem no ar, o mais antigo é reaproveitado. A camada tem **Canvas próprio**: os números se mexem todo quadro e só ela é refeita, não a HUD inteira.
- Moedas (18 imagens) e anúncios (4 vagas com `StringBuilder` próprio) são pools fixos criados no `Awake`; sem moeda livre, a morte não solta moeda. Os dois têm **Canvas próprio** e desligam o `Update` quando não há nada na tela.
- Materiais com os shaders nativos de partícula (aditivo para brilho, alfa para a nuvem); funcionam no celular.

## Casos especiais
- **Recentralização do mundo**: o `CombatEffects` move as partículas no ar junto (`GetParticles`/`SetParticles` com um buffer criado uma vez) e as flechas em voo apagam o rastro, para nada dar um salto na tela.
- **Flecha saindo do pool**: o rastro fica desligado até a flecha ser colocada na saída do arco; senão desenharia uma risca do lugar do voo anterior.
- **Golpe em monstro que já sumiu da tela** (raro): sem boneco, não há faíscas; o número de dano ainda aparece na posição dada pelo Core.
- **Muitos golpes por segundo**: o número mais antigo é trocado; faíscas além do limite simplesmente não nascem.
- **Velocidade 2x/3x**: moedas, anúncios e pulos usam o tempo sem escala; continuam com a mesma duração na tela.
- **Janela redimensionada / entalhe**: o alvo das moedas (o ouro) é lido a cada quadro, como o das XP.
- **Janela sem foco no PC**: os efeitos seguem o mesmo ritmo reduzido do resto do jogo.
