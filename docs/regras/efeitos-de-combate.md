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

**Tremida da câmera** (modelo de "trauma"):
```
força   = mín(1, força + pedido)                 cada pedido soma
efeito  = força²                                 golpes fracos quase não tremem; fortes marcam
desvio  = (ruídoX, ruídoY) × 0,18 unidade × efeito   ruído de Perlin em [−1, 1], 22 ciclos/s
força  -= 2,2 × segundos                         some em menos de meio segundo
```
A câmera só desloca, não gira: a HUD (Canvas *Screen Space - Camera*) acompanha a câmera e giraria junto. Assim o mundo treme e a HUD fica parada.

**Espalhamento dos números**: o desvio lateral do n-ésimo número é `(frac(n × 0,618034) × 2 − 1) × 60 px` (sequência da razão áurea), que alterna os lados sem repetir e sem sortear.

**Valor mostrado**: o dano é arredondado para cima (`0,4` aparece como `1`, nunca `0`) e abreviado como os outros números do jogo (ver [numeros-na-tela.md](numeros-na-tela.md)).

**Efeitos das habilidades** (detalhes em [habilidades](habilidades.md)): o `SkillEffectPlayer` toca animações quadro a quadro de um pool fixo de sprites (24, o mais antigo é cortado se faltar) e some com transparência no último terço de cada animação. As explosões de fogo e gelo (3 unidades, 12 fps) usam só os 8 primeiros quadros da folha: o resto é fumaça escura que cobria o monstro. A queimadura mostra número laranja e menor (`_burnColor`, `_burnScale` no `DamageNumbers`) e só uma faísca de fogo, sem tranco, clarão ou tremida. Flechas de fogo e gelo trocam a cor do desenho e do rastro (gradientes criados uma vez no `Awake`); monstros queimando ou lentos e o herói no Foco ganham uma cor por cima (`CharacterView.SetStatusTint`, que só repinta quando a cor muda).

Todos os valores acima são campos ajustáveis no Inspector (`DamageNumbers` na HUD, `CombatEffects` e `SkillEffectPlayer` em *World*, `SideScrollCamera` na câmera, `TrailRenderer` no prefab `Arrow`).

## Onde está no código
- `Core/Simulation/GameEventData.cs` — `EnemyHitEvent` e `HeroHitEvent` levam a posição (X, Y dos pés) de quem apanhou, para a UI saber onde mostrar o número.
- `UI/DamageNumbers.cs` — números de dano (pool de textos, Canvas próprio).
- `Presentation/CombatEffects.cs` — faíscas, clarão e nuvem (três `ParticleSystem`), pede a tremida.
- `Presentation/WorldPresenter.cs` — chama os efeitos a partir dos eventos, no meio do corpo do monstro (`HitHeight`).
- `Presentation/SideScrollCamera.cs` — `AddShake` e a tremida.
- `Presentation/ArrowView.cs` — liga e apaga o rastro.
- `EditorTools/TestSceneBuilder.cs` — gera as texturas `Spark.png` e `Star.png`, os materiais `SparkEffect`, `StarEffect`, `PuffEffect` e `TrailEffect` em `Art/Generated/` e monta tudo na cena.

## Desempenho
- Cada tipo de partícula é **um só** `ParticleSystem` em espaço do mundo, sem emissão própria: o código move o emissor até o golpe e chama `Emit`. Todos os golpes saem na mesma chamada de desenho e nada é criado durante o jogo.
- Limite de partículas por sistema (faíscas 240, clarões 40, nuvens 120) segura os picos de muitos ataques por segundo.
- Os números de dano usam um pool fixo de 24 textos; se todos estiverem no ar, o mais antigo é reaproveitado. A camada tem **Canvas próprio**: os números se mexem todo quadro e só ela é refeita, não a HUD inteira.
- Materiais com os shaders nativos de partícula (aditivo para brilho, alfa para a nuvem); funcionam no celular.

## Casos especiais
- **Recentralização do mundo**: o `CombatEffects` move as partículas no ar junto (`GetParticles`/`SetParticles` com um buffer criado uma vez) e as flechas em voo apagam o rastro, para nada dar um salto na tela.
- **Flecha saindo do pool**: o rastro fica desligado até a flecha ser colocada na saída do arco; senão desenharia uma risca do lugar do voo anterior.
- **Golpe em monstro que já sumiu da tela** (raro): sem boneco, não há faíscas; o número de dano ainda aparece na posição dada pelo Core.
- **Muitos golpes por segundo**: o número mais antigo é trocado; faíscas além do limite simplesmente não nascem.
- **Janela sem foco no PC**: os efeitos seguem o mesmo ritmo reduzido do resto do jogo.
