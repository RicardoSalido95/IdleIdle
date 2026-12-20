# IdleIdle

Jogo idle para **celular (Android primeiro, iOS depois) e PC (Steam, Windows)**, feito em **Unity 6.7 LTS** com **C#**.

> As regras de código e de documentação do projeto estão em [CLAUDE.md](CLAUDE.md). Leia antes de contribuir. Tudo precisa funcionar nas duas plataformas.

## Plataformas

| | Celular (Android) | PC (Steam, Windows) |
|---|---|---|
| Entrada | Toque | Mouse e teclado |
| Tela | Retrato, tela cheia | Janela vertical 9:16 (540×960), redimensionável |
| Sem foco / segundo plano | Pausa; salva ao sair | Continua rodando (15 fps); salva ao perder o foco |
| Build | IL2CPP, ARM64, Android 8.0+ | Mono, x64 |

As configurações de build ficam em código e são aplicadas pelo menu **IdleIdle → Configurar plataformas (Android e PC)**. Detalhes em [docs/plataformas/](docs/plataformas/): [Android](docs/plataformas/android.md), [PC/Steam](docs/plataformas/pc-steam.md), [tela e entrada](docs/plataformas/tela-e-entrada.md).

## Requisitos

- Unity 6.7 LTS (`6000.7.1f1`) com Android Build Support (OpenJDK, SDK e NDK) e Windows Build Support (Mono, já vem com o editor)
- Visual Studio Community 2026 com o pacote "Desenvolvimento de jogos com Unity"
- Git e Git LFS (`git lfs install` antes de clonar)

## Como abrir

1. Clone o repositório: `git clone https://github.com/RicardoSalido95/IdleIdle.git`
2. No Unity Hub, clique em **Adicionar** e escolha a pasta clonada.
3. Abra com a versão `6000.7.1f1`.

## Arquitetura

O jogo é um **idle RPG de corrida lateral**: numa tela em retrato, o herói arqueiro corre sozinho para a direita, o cenário rola sem fim e monstros aleatórios aparecem à frente; ele para, atira flechas, ganha ouro e XP e avança de fase. O XP enche uma barra e sobe o nível sozinho; o ouro compra pontos de atributo (Força, Vida, Defesa, Velocidade de ataque) numa aba que abre até a metade da tela. A regra fica separada da tela: **o Core calcula, o resto só mostra ou guarda.**

### Camadas

Cada camada é um *assembly* próprio (`.asmdef`). Assim o compilador **impede** dependência na direção errada: o Core não consegue nem enxergar o Unity, a UI ou o Save. Ver a [decisão](docs/decisoes/2026-12-18-arquitetura-em-camadas.md).

| Camada | Assembly | Responsabilidade | Depende de |
|---|---|---|---|
| Core | `IdleIdle.Core` | Todas as regras: tick, movimento, combate e flechas, inimigos, atributos, fórmulas, ouro, fases, ganho offline. **C# puro, sem Unity.** | nada |
| Data | `IdleIdle.Data` | Balanceamento editável no Inspector (`GameBalance`, ScriptableObject). Converte para a config do Core. | Core |
| Save | `IdleIdle.Save` | Formato do save, conversão de/para o Core e gravação em JSON local. | Core |
| Presentation | `IdleIdle.Presentation` | O mundo na tela: bonecos do herói e dos inimigos, pool, animações, interpolação. | Core |
| UI | `IdleIdle.UI` | HUD e telas: textos e botões. Mostra valores e repassa ações do jogador. | Core |
| Platform | `IdleIdle.Platform` | O que muda entre celular e PC em execução: qual é a plataforma, fps, VSync, comportamento sem foco. Futuro lugar do Steamworks. | nada |
| App | `IdleIdle.App` | Inicialização (`GameBootstrap`): liga as camadas, roda o relógio, salva e carrega. Pergunta à Platform só o que a UI precisa saber (ex.: mostrar as teclas 1 a 4 no PC). | Core, Data, Save, Presentation, UI, Platform |
| EditorTools | `IdleIdle.EditorTools` | Só no editor: configuração de build das plataformas (`PlatformSetup`) e geração da cena do jogo (`TestSceneBuilder`). Não entra no jogo. | App, Core, Data, Platform, Presentation, UI |

```mermaid
graph TD
    App --> Data
    App --> Save
    App --> Presentation
    App --> UI
    App --> Platform
    Data --> Core
    Save --> Core
    Presentation --> Core
    UI --> Core
```

Como o Core conversa com o resto:
- **Entrada**: só pela `GameSimulation` (`Tick`, `TryBuyAttributePoints`, `ChallengeBoss`, `TryRebirth`, `TryCastSkill`, `SetSkillAutoCast`, `SetGameSpeed`, `CycleGameSpeed`, `ApplyOfflineProgress`, `Restore`, `CreateSnapshot`).
- **Saída**: só pelos eventos de `GameEvents` (inimigo nasceu, flecha disparada, morreu, ouro mudou, mundo recentralizado…). Presentation e UI escutam.
- **Leitura**: Presentation e UI podem ler `GameWorld`, nunca alterar.

### Dentro do Core

| Pasta | O que tem |
|---|---|
| `Simulation/` | `GameSimulation` (ponto de entrada e ordem do tick), `GameWorld` (estado), `GameEvents`, `FixedTickRunner` (tick fixo), `GameSnapshot` (o que é salvo) |
| `Movement/` | `MovementSystem`: herói corre para a direita até ter um monstro no alcance, inimigos andam até o herói; `WorldRecenterSystem`: traz o mundo de volta à origem em corridas longas |
| `Combat/` | `CombatSystem` (recarga, alvo, alcance, disparo), `ProjectileSystem` + `ProjectileState` + `ProjectileBuffer` (flechas em voo), `EnemyShotSystem` + `EnemyShotState` (projéteis dos monstros atiradores), `DeathSystem` (recompensa, remoção, derrota do herói), `CombatRules` |
| `Enemies/` | `EnemyState`, `EnemyBuffer` (array fixo), `EnemyKind` (comum, tanque, rápido, atirador), `EnemySpawnSystem` (nascimento à frente do herói, tipo sorteado pela fase), `EnemyQueries` (mais próximo, alvo válido, por id) |
| `Hero/` | `HeroState`, `HeroProgression` (XP e nível, compra de pontos de atributo com ouro) |
| `Attributes/` | `HeroAttribute` (Força, Vida, Defesa, Velocidade), `AttributePoints` (pontos comprados), `AttributeSpendAmounts` |
| `Formulas/` | **Todos os cálculos**, como funções puras: dano, escala dos inimigos, XP e nível do herói, atributos e preço dos atributos, roubo de vida, ouro da Ganância, tipos de monstro, bioma por fase, ganho offline, chefe, Almas e bônus permanente, habilidades, passivas |
| `Economy/` | `Wallet` (ouro) |
| `Progression/` | `StageProgress` (fase atual, abates, chefe e modo treino), `BossSystem` (tempo do chefe) |
| `Prestige/` | `PrestigeState` (Almas e quantas vezes renasceu) |
| `Skills/` | `SkillState` (recargas, Foco, automático), `SkillSystem` (usa as habilidades ativas), `StatusEffectSystem` (queimadura e lentidão), `SkillEffects`; ver [habilidades](docs/regras/habilidades.md) |
| `Achievements/` | `LifetimeStats` (estatísticas de todas as jornadas), `AchievementProgress`, `AchievementSystem` (conclui conquistas quando algo muda) |
| `Offline/` | `OfflineProgressCalculator` (junta o estado atual e aplica a fórmula offline), `OfflineReport` (o que a tela Bem-vindo de volta mostra), `RealTimeGapDetector` (detecta tempo parado: celular em segundo plano, PC suspenso) |
| `Config/` | Structs de balanceamento que o Core recebe (preenchidos pelo `GameBalance`) |
| `Stats/` | `CombatStats` (vida, ataque, velocidade, alcance, defesa, crítico) |
| `Common/` | `DeterministicRandom` (sorteio reproduzível), `SaturatingMath`, `FixedBuffer` (lista de tamanho fixo de structs) |

### Onde fica cada coisa

| Quero mudar… | Onde |
|---|---|
| Um número de balanceamento (vida, custo, velocidade) | Asset `GameBalance` no Inspector, sem código |
| Uma fórmula (dano, custo, crescimento) | `Core/Formulas/` + teste + `docs/regras/` |
| Como o boneco anda | `Core/Movement/MovementSystem` |
| Como o boneco ataca | `Core/Combat/CombatSystem` |
| Como a flecha voa | `Core/Combat/ProjectileSystem` (desenho da trajetória: `Presentation/WorldPresenter`) |
| O que cada ponto de atributo dá | `Core/Formulas/AttributeFormula` + asset `GameBalance` |
| Câmera, cenário, paralaxe, biomas | `Presentation/SideScrollCamera`, `Presentation/ParallaxBackground`, `Core/Formulas/BiomeFormula` |
| Arte (recorte, importação, trocar por 3D, boneco com ossos) | `tools/art/` + `EditorTools/TestSceneBuilder` + `EditorTools/CharacterAnimatorBuilder` + [docs/regras/arte.md](docs/regras/arte.md), [docs/fluxos/boneco-com-ossos.md](docs/fluxos/boneco-com-ossos.md) e o pedido para IA [docs/regras/arte-pedido-gpt.md](docs/regras/arte-pedido-gpt.md) |
| O que acontece quando alguém morre | `Core/Combat/DeathSystem` |
| Como os inimigos nascem | `Core/Enemies/EnemySpawnSystem` |
| Tipos de monstro (tanque, rápido, atirador: força, fase em que aparecem, projétil) | Asset `GameBalance` (`_enemyVariety`) + `Core/Formulas/EnemyKindFormula` + `Core/Combat/EnemyShotSystem` + [docs/regras/inimigos.md](docs/regras/inimigos.md) |
| Chefe da fase, tempo e modo treino | `Core/Progression/StageProgress` + `BossSystem` + `Core/Formulas/BossFormula` + [docs/regras/chefes.md](docs/regras/chefes.md) |
| Renascer e Almas | `Core/Simulation/GameSimulation.TryRebirth` + `Core/Formulas/PrestigeFormula` + `UI/RebirthPanel` + [docs/regras/renascer.md](docs/regras/renascer.md) |
| Conquistas (lista, metas, bônus) | Asset `GameBalance` + `Core/Achievements/` + `UI/AchievementsPanel` + [docs/regras/conquistas.md](docs/regras/conquistas.md) |
| Habilidades ativas (valores, botões, efeitos) | Asset `GameBalance` (`_skills`) + `Core/Skills/` + `Core/Formulas/SkillFormula` + `UI/SkillBar` + `Presentation/SkillEffectPlayer` + [docs/regras/habilidades.md](docs/regras/habilidades.md) |
| Passivas do arqueiro (Tiro múltiplo, Flecha perfurante, Ricochete) | Asset `GameBalance` (`_passives`) + `Core/Formulas/PassiveFormula` + `Core/Combat/CombatSystem` e `ProjectileSystem` + `UI/AttributePanel` + [docs/regras/passivas.md](docs/regras/passivas.md) |
| Velocidade do jogo (1x, 2x, 3x) | `Core/Simulation/GameSpeed` + `App/GameBootstrap.ApplyGameSpeed` + `UI/SpeedButton` + [docs/regras/velocidade-do-jogo.md](docs/regras/velocidade-do-jogo.md) |
| Força dos monstros nas primeiras fases | Asset `GameBalance` (`EarlyStagesEnd`, `EarlyStageWeakness`) + `Core/Formulas/EnemyScalingFormula.EarlyStageFactor` + [docs/regras/inimigos.md](docs/regras/inimigos.md) |
| Tela Bem-vindo de volta | `UI/OfflinePanel` + `Core/Offline/OfflineReport` + [docs/regras/ganho-offline.md](docs/regras/ganho-offline.md) |
| A ordem das coisas em cada tick | `Core/Simulation/GameSimulation.Tick` |
| Aparência, animação, efeitos | `Presentation/` (prefabs em `Assets/_Project/Prefabs`, gerados pelo `TestSceneBuilder`); volume "3D" dos bonecos em `Shaders/Character3D.shader`; faíscas, clarões, rastro, subida de nível e tremida em `Presentation/CombatEffects`; clima por bioma em `Presentation/AmbientParticles`; moedas, anúncios de fase/chefe e pulo dos números em `UI/GoldFlyout`, `UI/AnnouncementBanner` e `UI/UiPunch` ([docs/regras/efeitos-de-combate.md](docs/regras/efeitos-de-combate.md)) |
| Tela "Como jogar" (ícone ⓘ) | `UI/RulesPanel` + `UI/Formatting/RulesText` (texto gerado do balanceamento) + [docs/regras/tela-de-regras.md](docs/regras/tela-de-regras.md) |
| Textos, botões, telas, aba de atributos, barra de XP, números "+X XP" e números de dano | `UI/` |
| O que vai no save | `Core/Simulation/GameSnapshot` + `Save/SaveData` + `Save/SaveMapper` |
| Configuração de build (Android, PC) | `EditorTools/PlatformSetup` + menu *IdleIdle → Configurar plataformas* |
| Algo que muda entre celular e PC em execução | `Platform/` (`PlatformInfo`, `PlatformSettings`) |
| Proporção da tela, entalhe do celular | `Presentation/CameraAspectFitter`, `UI/SafeAreaFitter` |

### Princípios

- **Tick fixo**: a lógica roda em passos fixos (30 por segundo); a tela desenha a cada frame interpolando as posições. Ver a [decisão](docs/decisoes/2026-12-18-tick-fixo-proprio.md) e o [fluxo](docs/fluxos/tick-da-simulacao.md).
- **Zero alocação no tick**: inimigos em array fixo de structs, alterados por `ref`; eventos com structs; a UI escreve números sem criar strings; bonecos de inimigo reaproveitados por pool.
- **Core testável**: tudo do Core tem teste em `Tests/EditMode`, rodando sem abrir cena.
- **Balanceamento em dados**: ajustar números não exige mexer em código.
- **Números grandes**: o ouro é `double`, mostrado abreviado (1.23K, 4.56M, 7.89aa); ver [números na tela](docs/regras/numeros-na-tela.md). Contas que crescem sem fim saturam no maior valor finito em vez de virar infinito ou NaN (`Core/Common/SaturatingMath`). Os limites de hoje e os resultados dos testes de estresse estão em [números grandes](docs/regras/numeros-grandes.md).
- **Ganho offline**: ao abrir ou voltar ao jogo, o tempo desde o último save vira ouro e XP, mostrados na tela Bem-vindo de volta ([regra](docs/regras/ganho-offline.md)).
- **Metas de longo prazo**: chefe a cada fase com modo treino ([chefes](docs/regras/chefes.md)), Renascer com Almas ([renascer](docs/regras/renascer.md)) e conquistas com bônus permanente ([conquistas](docs/regras/conquistas.md)).

## Estrutura de pastas

```
Assets/_Project/
  Art/            imagens e sprites (Git LFS): Source/ (originais), Characters/, Monsters/,
                  Backgrounds/ (preparadas por tools/art), Generated/ (geradas pela cena),
                  Animation/ (Animator padrão dos bonecos com ossos),
                  ThirdParty/ (pacotes baixados: OpenGameArt/ no Git, CraftPix/ fora dele)
  Audio/          sons e músicas (Git LFS)
  Data/           GameBalance.asset e PlatformSettings.asset
  Prefabs/        Enemy.prefab e Arrow.prefab (herói, cenário e HUD ficam na cena)
  Scenes/         Game.unity (cena do jogo, gerada)
  Shaders/        Character3D.shader (volume "3D" dos bonecos)
  Scripts/
    Core/         IdleIdle.Core — regras (C# puro)
      Achievements/ Attributes/ Combat/ Common/ Config/ Economy/ Enemies/ Formulas/
      Hero/ Movement/ Offline/ Prestige/ Progression/ Simulation/ Skills/ Stats/
    Data/         IdleIdle.Data — GameBalance
    Save/         IdleIdle.Save — save em JSON
    Presentation/ IdleIdle.Presentation — bonecos e animação
    UI/           IdleIdle.UI — HUD e telas
    Platform/     IdleIdle.Platform — diferenças entre celular e PC
    App/          IdleIdle.App — GameBootstrap
    EditorTools/  IdleIdle.EditorTools — build das plataformas e cena do jogo (só editor)
  Tests/
    EditMode/     IdleIdle.Tests.EditMode — mesma divisão de pastas do Core
```

## Rodar a cena

A cena `Game.unity` é jogável com a arte enviada: o **arqueiro** corre para a direita, o cenário (campo, montanhas, deserto, trocando a cada 5 fases) rola com paralaxe, e 4 tipos de **monstro** aparecem à frente (Orc comum, Ogro tanque, Goblin rápido e Orc lançador, que arremessa projéteis de longe), liberados conforme a fase avança. Os bonecos têm animação com volume "3D" feita por código (luz de borda, sombra no chão, giro em Y, achatar e esticar). O arqueiro para e atira flechas com o tranco da corda; os monstros dão o bote, piscam e tremem ao serem atingidos, mostram barra de vida, pulam girando ao morrer e dão ouro e XP; um número "+X XP" voa do monstro até a **barra de XP** no topo, que enche e sobe o nível sozinha; a fase avança a cada 10 abates. Embaixo, a aba **Atributos** (toque ou clique no título) abre até a metade da tela com oito atributos comprados com ouro (Força, Vida, Defesa, Velocidade de ataque, Precisão, Golpe fatal, Roubo de vida e Ganância) e as três passivas do arqueiro (Tiro múltiplo, Flecha perfurante e Ricochete, liberadas nos níveis 10, 20 e 30), numa lista que rola, e a escolha de quantos pontos cada botão compra (+1, +10, +100 ou Máx). A câmera sobe quando a aba abre, para a batalha nunca ficar coberta.

**No editor (Play):** abra `Assets/_Project/Scenes/Game.unity` e aperte **Play**. Para ver como no celular ou no PC, escolha no Game view uma resolução retrato (1080×2340 ou 540×960).

**No PC, como o jogador vai ver:** rode o `Builds/Windows/IdleIdle.exe` (gerado pelo menu abaixo; a pasta `Builds/` fica fora do Git).

**Testar do zero:** no editor, o Play começa sempre de um jogo novo, sem o último save (o menu *IdleIdle → Teste → Começar do zero ao dar Play* liga e desliga). No executável, abra com `IdleIdle.exe -fresh`. Ver [inicialização e save](docs/fluxos/inicializacao-e-save.md).

A arte é preparada uma vez por `tools/art/ProcessArt.ps1` (herói, arte antiga) e `tools/art/ProcessThirdPartyArt.ps1` (folhas dos monstros animados e cenários em camadas, a partir dos pacotes em `ThirdPartyArt/`; ver [arte](docs/regras/arte.md) e [arte de terceiros](docs/regras/arte-de-terceiros.md)). A cena e o build são gerados pelo `EditorTools/TestSceneBuilder.cs`, no menu **IdleIdle → Teste**:

1. **Importar fontes do TextMeshPro** — uma vez por projeto (cria `Assets/TextMesh Pro/`).
2. **Criar cena do jogo** — configura a importação dos sprites, gera `Art/Generated`, os prefabs `Enemy` e `Arrow`, a cena `Scenes/Game.unity` e, se não existirem, `Data/GameBalance` e `Data/PlatformSettings` (um balanceamento já ajustado é mantido).
3. **Gerar build de PC (Windows)** — gera `Builds/Windows/IdleIdle.exe`.

> A cena é gerada: para mudar a montagem, mude o script e recrie, em vez de editar a cena à mão.

O que a cena contém:
- **Câmera** ortográfica com `CameraAspectFitter` (área 9:16) e `SideScrollCamera` (largura fixa de mundo, segue o herói, encaixa o chão no espaço livre). Ver [cenário](docs/regras/cenario.md).
- **Cenário**: `ParallaxBackground` com 4 cópias de fundo e 4 de chão por bioma, mais o preenchimento de terra.
- **Plataforma**: `PlatformRuntime` apontando para o `PlatformSettings`.
- **Herói** com `HeroView` (filho `Visual` com o sprite); **monstro** e **flecha** como prefabs (`EnemyView`, `ArrowView`), reaproveitados pelo `EnemyViewPool` e `ArrowViewPool`; `WorldPresenter` ligando tudo.
- **HUD**: Canvas *Screen Space - Camera*, Canvas Scaler 1080×1920 com *Match* 0, painel com `SafeAreaFitter`, barra do topo (`HudPresenter`) e a aba `AttributePanel`, cada uma com um `ViewportInsetProbe`. Ver [tela e entrada](docs/plataformas/tela-e-entrada.md).
- **GameBootstrap** ligando `GameBalance`, `WorldPresenter`, `HudPresenter`, `AttributePanel`, a câmera e as medidas da UI.

No editor, com o perfil de build **Android** ativo o jogo se comporta como celular; com **Windows**, como PC.

## Testes

No Unity: *Window → General → Test Runner → EditMode → Run All*.

Os testes de estresse (`Tests/EditMode/Stress`, categoria **Stress**) simulam horas de jogo e números gigantes e levam alguns segundos. Ver [números grandes](docs/regras/numeros-grandes.md).

Pela linha de comando (com o editor fechado):

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults TestResults.xml
```

## Documentação

```
docs/
  regras/       regras de jogo e fórmulas
  fluxos/       fluxos passo a passo (com diagramas)
  decisoes/     decisões de projeto e o motivo
  plataformas/  configuração e particularidades do celular e do PC
```

| Regras | Fluxos | Decisões | Plataformas |
|---|---|---|---|
| [Combate](docs/regras/combate.md) | [Tick da simulação](docs/fluxos/tick-da-simulacao.md) | [Unity, C#, Android](docs/decisoes/2026-12-18-unity-csharp-android.md) | [Android](docs/plataformas/android.md) |
| [Movimentação](docs/regras/movimentacao.md) | [Inicialização e save](docs/fluxos/inicializacao-e-save.md) | [Arquitetura em camadas](docs/decisoes/2026-12-18-arquitetura-em-camadas.md) | [PC / Steam](docs/plataformas/pc-steam.md) |
| [Inimigos](docs/regras/inimigos.md) | [Renascer](docs/fluxos/renascer.md) | [Tick fixo próprio](docs/decisoes/2026-12-18-tick-fixo-proprio.md) | [Tela e entrada](docs/plataformas/tela-e-entrada.md) |
| [Progressão](docs/regras/progressao.md) | | [Celular e PC (Steam)](docs/decisoes/2026-12-19-celular-e-pc-steam.md) | |
| [Ganho offline](docs/regras/ganho-offline.md) | | [Mundo horizontal e flechas](docs/decisoes/2026-12-19-mundo-horizontal-e-flechas.md) | |
| [Números na tela](docs/regras/numeros-na-tela.md) | [Boneco com ossos](docs/fluxos/boneco-com-ossos.md) | [Animação 2D com ossos](docs/decisoes/2026-12-19-animacao-2d-com-ossos.md) | |
| [Atributos](docs/regras/atributos.md) | | [Saturar números grandes](docs/decisoes/2026-12-19-saturar-numeros-grandes.md) | |
| [Chefes e treino](docs/regras/chefes.md) | | [Pontos multiplicam](docs/decisoes/2026-12-19-pontos-multiplicam.md) | |
| [Cenário](docs/regras/cenario.md) | | [Recursos pedidos pelos jogadores](docs/decisoes/2026-12-20-recursos-pedidos-pelos-jogadores.md) | |
| [Renascer](docs/regras/renascer.md) | | [Atributos de crítico, roubo e ganância](docs/decisoes/2026-12-20-atributos-de-critico-roubo-e-ganancia.md) | |
| [Conquistas](docs/regras/conquistas.md) | | [Habilidades ativas](docs/decisoes/2026-12-20-habilidades-ativas.md) | |
| [Habilidades](docs/regras/habilidades.md) | | [Velocidade e começo mais leve](docs/decisoes/2026-12-20-velocidade-e-comeco-mais-leve.md) | |
| [Passivas](docs/regras/passivas.md) | | [Passivas do arqueiro e vida ×1,17](docs/decisoes/2026-12-20-passivas-do-arqueiro.md) | |
| [Velocidade do jogo](docs/regras/velocidade-do-jogo.md) | | [Monstros com comportamento](docs/decisoes/2026-12-20-monstros-com-comportamento.md) | |
| [Arte](docs/regras/arte.md), [Pedido de arte para IA](docs/regras/arte-pedido-gpt.md), [Monstros e cenário animados](docs/regras/arte-pedido-monstros-cenario.md), [Arte de terceiros](docs/regras/arte-de-terceiros.md) | | | |
| [Efeitos de combate](docs/regras/efeitos-de-combate.md) | | | |
| [Números grandes e estresse](docs/regras/numeros-grandes.md) | | | |
| [Tela "Como jogar"](docs/regras/tela-de-regras.md) | | | |

Os arquivos são criados conforme cada assunto surge (ver [CLAUDE.md](CLAUDE.md)).

## Configurações do projeto

- Plataformas: Android (`com.idleidle.game`) e Windows x64 (Steam) — ver [Plataformas](#plataformas)
- Editor em modo 2D, pipeline gráfico padrão (built-in), assets serializados em texto
