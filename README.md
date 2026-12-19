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

O jogo é um **idle RPG 2D**: o herói anda sozinho até o inimigo mais próximo, ataca, ganha ouro e avança de fase; o jogador gasta o ouro para fortalecer o herói. A regra fica separada da tela: **o Core calcula, o resto só mostra ou guarda.**

### Camadas

Cada camada é um *assembly* próprio (`.asmdef`). Assim o compilador **impede** dependência na direção errada: o Core não consegue nem enxergar o Unity, a UI ou o Save. Ver a [decisão](docs/decisoes/2026-12-18-arquitetura-em-camadas.md).

| Camada | Assembly | Responsabilidade | Depende de |
|---|---|---|---|
| Core | `IdleIdle.Core` | Todas as regras: tick, movimento, combate, inimigos, fórmulas, ouro, fases, ganho offline. **C# puro, sem Unity.** | nada |
| Data | `IdleIdle.Data` | Balanceamento editável no Inspector (`GameBalance`, ScriptableObject). Converte para a config do Core. | Core |
| Save | `IdleIdle.Save` | Formato do save, conversão de/para o Core e gravação em JSON local. | Core |
| Presentation | `IdleIdle.Presentation` | O mundo na tela: bonecos do herói e dos inimigos, pool, animações, interpolação. | Core |
| UI | `IdleIdle.UI` | HUD e telas: textos e botões. Mostra valores e repassa ações do jogador. | Core |
| Platform | `IdleIdle.Platform` | O que muda entre celular e PC em execução: qual é a plataforma, fps, VSync, comportamento sem foco. Futuro lugar do Steamworks. | nada |
| App | `IdleIdle.App` | Inicialização (`GameBootstrap`): liga as camadas, roda o relógio, salva e carrega. | Core, Data, Save, Presentation, UI |
| EditorTools | `IdleIdle.EditorTools` | Só no editor: configuração de build das plataformas (`PlatformSetup`) e geração da cena de teste (`TestSceneBuilder`). Não entra no jogo. | App, Data, Platform, Presentation, UI |

```mermaid
graph TD
    App --> Data
    App --> Save
    App --> Presentation
    App --> UI
    Data --> Core
    Save --> Core
    Presentation --> Core
    UI --> Core
```

Como o Core conversa com o resto:
- **Entrada**: só pela `GameSimulation` (`Tick`, `TryLevelUpHero`, `ApplyOfflineProgress`, `Restore`, `CreateSnapshot`).
- **Saída**: só pelos eventos de `GameEvents` (inimigo nasceu, morreu, ouro mudou…). Presentation e UI escutam.
- **Leitura**: Presentation e UI podem ler `GameWorld`, nunca alterar.

### Dentro do Core

| Pasta | O que tem |
|---|---|
| `Simulation/` | `GameSimulation` (ponto de entrada e ordem do tick), `GameWorld` (estado), `GameEvents`, `FixedTickRunner` (tick fixo), `GameSnapshot` (o que é salvo) |
| `Movement/` | `MovementSystem`: herói anda até o inimigo, inimigos andam até o herói |
| `Combat/` | `CombatSystem` (recarga, alcance, dano), `DeathSystem` (recompensa, remoção, derrota do herói), `CombatRules` |
| `Enemies/` | `EnemyState`, `EnemyBuffer` (array fixo), `EnemySpawnSystem` (nascimento), `EnemyQueries` (inimigo mais próximo) |
| `Hero/` | `HeroState`, `HeroProgression` (comprar níveis) |
| `Formulas/` | **Todos os cálculos**, como funções puras: dano, escala dos inimigos, nível do herói, ganho offline |
| `Economy/` | `Wallet` (ouro) |
| `Progression/` | `StageProgress` (fase atual e abates) |
| `Offline/` | `OfflineProgressCalculator` (junta o estado atual e aplica a fórmula offline), `RealTimeGapDetector` (detecta tempo parado: celular em segundo plano, PC suspenso) |
| `Config/` | Structs de balanceamento que o Core recebe (preenchidos pelo `GameBalance`) |
| `Stats/` | `CombatStats` (vida, ataque, velocidade, alcance, defesa, crítico) |
| `Common/` | `DeterministicRandom` (sorteio reproduzível) |

### Onde fica cada coisa

| Quero mudar… | Onde |
|---|---|
| Um número de balanceamento (vida, custo, velocidade) | Asset `GameBalance` no Inspector, sem código |
| Uma fórmula (dano, custo, crescimento) | `Core/Formulas/` + teste + `docs/regras/` |
| Como o boneco anda | `Core/Movement/MovementSystem` |
| Como o boneco ataca | `Core/Combat/CombatSystem` |
| O que acontece quando alguém morre | `Core/Combat/DeathSystem` |
| Como os inimigos nascem | `Core/Enemies/EnemySpawnSystem` |
| A ordem das coisas em cada tick | `Core/Simulation/GameSimulation.Tick` |
| Aparência, animação, efeitos | `Presentation/` (prefabs em `Assets/_Project/Prefabs`) |
| Textos, botões, telas | `UI/` |
| O que vai no save | `Core/Simulation/GameSnapshot` + `Save/SaveData` + `Save/SaveMapper` |
| Configuração de build (Android, PC) | `EditorTools/PlatformSetup` + menu *IdleIdle → Configurar plataformas* |
| Algo que muda entre celular e PC em execução | `Platform/` (`PlatformInfo`, `PlatformSettings`) |
| Proporção da tela, entalhe do celular | `Presentation/CameraAspectFitter`, `UI/SafeAreaFitter` |

### Princípios

- **Tick fixo**: a lógica roda em passos fixos (30 por segundo); a tela desenha a cada frame interpolando as posições. Ver a [decisão](docs/decisoes/2026-12-18-tick-fixo-proprio.md) e o [fluxo](docs/fluxos/tick-da-simulacao.md).
- **Zero alocação no tick**: inimigos em array fixo de structs, alterados por `ref`; eventos com structs; a UI escreve números sem criar strings; bonecos de inimigo reaproveitados por pool.
- **Core testável**: tudo do Core tem teste em `Tests/EditMode`, rodando sem abrir cena.
- **Balanceamento em dados**: ajustar números não exige mexer em código.
- **Números grandes**: hoje o ouro é `double`, mostrado abreviado (1.23K, 4.56M, 7.89aa) — ver [regra](docs/regras/numeros-na-tela.md). Um tipo próprio de número grande fica para quando os valores passarem do que `double` aguenta.
- **Ganho offline**: ao abrir ou voltar ao jogo, o tempo desde o último save vira ouro ([regra](docs/regras/ganho-offline.md)).

## Estrutura de pastas

```
Assets/_Project/
  Art/            imagens e sprites (Git LFS); Placeholder/ = arte provisória gerada
  Audio/          sons e músicas (Git LFS)
  Data/           GameBalance.asset e PlatformSettings.asset
  Prefabs/        Enemy.prefab (herói e HUD ficam na cena)
  Scenes/         Game.unity (cena de teste gerada)
  Scripts/
    Core/         IdleIdle.Core — regras (C# puro)
      Combat/ Common/ Config/ Economy/ Enemies/ Formulas/
      Hero/ Movement/ Offline/ Progression/ Simulation/ Stats/
    Data/         IdleIdle.Data — GameBalance
    Save/         IdleIdle.Save — save em JSON
    Presentation/ IdleIdle.Presentation — bonecos e animação
    UI/           IdleIdle.UI — HUD e telas
    Platform/     IdleIdle.Platform — diferenças entre celular e PC
    App/          IdleIdle.App — GameBootstrap
    EditorTools/  IdleIdle.EditorTools — build das plataformas e cena de teste (só editor)
  Tests/
    EditMode/     IdleIdle.Tests.EditMode — mesma divisão de pastas do Core
```

## Rodar a cena de teste

Existe uma cena de teste jogável com **arte provisória gerada por código**: herói = círculo azul, monstro = quadrado vermelho, chão xadrez verde. O herói anda até os monstros, ataca (cresce um pouco no golpe), os monstros piscam em vermelho ao apanhar, dão ouro ao morrer e a fase avança a cada 10 abates. O botão amarelo sobe o nível do herói.

**No editor (Play):** abra `Assets/_Project/Scenes/Game.unity` e aperte **Play**. Para ver como no celular ou no PC, escolha no Game view uma resolução retrato (1080×2340 ou 540×960).

**No PC, como o jogador vai ver:** rode o `Builds/Windows/IdleIdle.exe` (gerado pelo menu abaixo; a pasta `Builds/` fica fora do Git).

A cena, a arte provisória e o build são gerados pelo `EditorTools/TestSceneBuilder.cs`, no menu **IdleIdle → Teste**:

1. **Importar fontes do TextMeshPro** — uma vez por projeto (cria `Assets/TextMesh Pro/`).
2. **Criar cena de teste** — recria sprites em `Art/Placeholder`, o prefab `Prefabs/Enemy`, a cena `Scenes/Game.unity` e, se não existirem, `Data/GameBalance` e `Data/PlatformSettings` (um balanceamento já ajustado é mantido).
3. **Gerar build de PC (Windows)** — gera `Builds/Windows/IdleIdle.exe`.

> A cena é gerada: para mudar a montagem, mude o script e recrie, em vez de editar a cena à mão. Quando a arte de verdade chegar, os sprites provisórios são trocados nos prefabs.

O que a cena contém (e o que uma cena de verdade precisa ter):
- **Câmera** ortográfica com `CameraAspectFitter` (área 9:16) e `CameraFollow` (segue o herói).
- **Plataforma**: `PlatformRuntime` apontando para o `PlatformSettings`.
- **Herói** com `HeroView`; **monstro** como prefab com `EnemyView`, reaproveitado pelo `EnemyViewPool`; `WorldPresenter` ligando os dois.
- **HUD**: Canvas *Screen Space - Camera*, Canvas Scaler 1080×1920 com *Match* 0, painel com `SafeAreaFitter`, textos TextMeshPro e o `HudPresenter`. Ver [tela e entrada](docs/plataformas/tela-e-entrada.md).
- **GameBootstrap** ligando `GameBalance`, `WorldPresenter` e `HudPresenter`.

No editor, com o perfil de build **Android** ativo o jogo se comporta como celular; com **Windows**, como PC.

## Testes

No Unity: *Window → General → Test Runner → EditMode → Run All*.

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
| [Inimigos](docs/regras/inimigos.md) | | [Tick fixo próprio](docs/decisoes/2026-12-18-tick-fixo-proprio.md) | [Tela e entrada](docs/plataformas/tela-e-entrada.md) |
| [Progressão](docs/regras/progressao.md) | | [Celular e PC (Steam)](docs/decisoes/2026-12-19-celular-e-pc-steam.md) | |
| [Ganho offline](docs/regras/ganho-offline.md) | | | |
| [Números na tela](docs/regras/numeros-na-tela.md) | | | |

Os arquivos são criados conforme cada assunto surge (ver [CLAUDE.md](CLAUDE.md)).

## Configurações do projeto

- Plataformas: Android (`com.idleidle.game`) e Windows x64 (Steam) — ver [Plataformas](#plataformas)
- Editor em modo 2D, pipeline gráfico padrão (built-in), assets serializados em texto
