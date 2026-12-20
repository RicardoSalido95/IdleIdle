# Chefes de fase e modo treino

## Objetivo
Dar a cada fase um momento de tensão (o chefe) e um alvo claro, sem prender o jogador numa parede: se o chefe vence, o herói **treina** na mesma fase, ganhando ouro e XP, e tenta de novo quando ficar mais forte. É o padrão que jogadores de idle RPG mais pedem (ver a [decisão](../decisoes/2026-12-20-recursos-pedidos-pelos-jogadores.md)).

## Descrição

### Quando o chefe aparece
- Cada fase pede `KillsToAdvance` monstros comuns (10). O contador **para na meta**: a fase não avança sozinha.
- Com a meta cumprida, o próximo nascimento é o **chefe**. Enquanto ele luta, ninguém mais nasce (os monstros que já estavam vivos continuam).
- O chefe usa o desenho de um monstro comum sorteado, **60% maior** na tela.

### Força e recompensa
```
vidaChefe       = vidaMonstro(fase)   × multiplicadorVida
ataqueChefe     = ataqueMonstro(fase) × multiplicadorAtaque
ouroChefe       = ouroMonstro(fase)   × multiplicadorRecompensa × bônusPermanente
xpChefe         = xpMonstro(fase)     × multiplicadorRecompensa
```
Velocidade, alcance e defesa são os do monstro comum. O bônus permanente vem do [Renascer](renascer.md) e das [conquistas](conquistas.md).

### Prazo e resultado
O herói tem `TimeLimitSeconds` (30 s) contados a partir do nascimento do chefe.

| Resultado | O que acontece |
|---|---|
| **Chefe derrotado** | ouro e XP do chefe; a fase sobe 1, os abates zeram, o recorde da jornada sobe |
| **Tempo esgotado** | o chefe vai embora (sem recompensa) e a fase entra em **treino** |
| **Herói caiu** na luta | todos os inimigos saem, a vida enche e a fase entra em **treino** |

### Modo treino
- O herói continua derrotando **monstros comuns da mesma fase** (ouro e XP normais). O chefe não é chamado.
- A faixa abaixo do topo mostra **"Treinando"** e o botão **Enfrentar chefe**.
- O treino termina (e o chefe volta a ser chamado) quando:
  1. o jogador toca em **Enfrentar chefe**; ou
  2. o herói **fica mais forte**: sobe de nível, compra ponto de atributo, ou o bônus permanente aumenta (conquista nova).

O item 2 mantém o jogo avançando sozinho, que é o que se espera de um idle, sem repetir o chefe sem parar: só tenta de novo quando algo mudou.

### Herói caído para monstros comuns
Fora da luta contra o chefe, cair só **zera os abates** da fase (a fase continua a mesma, como antes dos chefes). Em treino a meta continua cumprida. Ver [progressão](progressao.md).

Foi testado também "voltar uma fase" nesse caso, mas no começo do jogo o herói cai com frequência e o recuo travava o avanço (o bot não passava da fase 1 no primeiro minuto); por isso o treino ficou só para quando o chefe vence.

```mermaid
flowchart TD
    A[Monstros comuns<br/>abates 0..meta] -->|meta cumprida| B[Chefe nasce<br/>prazo começa]
    B -->|chefe derrotado| C[Fase + 1] --> A
    B -->|prazo acabou ou herói caiu| D[Treino na mesma fase]
    D -->|Enfrentar chefe<br/>ou herói mais forte| B
    A -->|herói caiu: abates zeram| A
```

### Na tela
- **Faixa da fase** (abaixo da barra do topo): "Monstros 7/10", **"CHEFE! 23s"** em vermelho durante a luta (o texto só é refeito quando o segundo muda), ou "Treinando".
- **Enfrentar chefe**: botão vermelho logo abaixo da faixa, só em treino. Toque e clique pelo uGUI, igual no celular e no PC.

### Valores iniciais (GameBalance)
| Campo | Valor |
|---|---|
| Vida do chefe | ×6 o monstro da fase |
| Ataque do chefe | ×1,5 |
| Ouro e XP do chefe | ×5 |
| Prazo | 30 s |

## Onde está no código
- `Core/Progression/StageProgress.cs` — meta, chefe (`IsBossReady`, `StartBoss`, `TickBossTimer`, `CompleteBoss`, `FailBoss`), treino (`IsFarming`, `SetFarming`) e `ResetKills`.
- `Core/Progression/BossSystem.cs` — relógio do chefe e saída dele quando o prazo acaba.
- `Core/Enemies/EnemySpawnSystem.cs` — chama o chefe no lugar do próximo monstro.
- `Core/Formulas/BossFormula.cs` — atributos e recompensa.
- `Core/Combat/DeathSystem.cs` — chefe derrotado avança; herói caído põe em treino (chefe) ou zera os abates (monstros comuns).
- `Core/Simulation/GameSimulation.cs` — `ChallengeBoss` e a volta automática quando o herói fica mais forte.
- `Core/Config/BossConfig.cs` e `Data/GameBalance.cs` — os valores.
- `UI/StageStatusBar.cs` + `UI/Formatting/ProgressText.BuildStageStatus` — faixa e botão; `Presentation/EnemyView` (`_bossScale`) — chefe maior.
- Testes: `Tests/EditMode/Progression/StageProgressTests.cs`, `Tests/EditMode/Simulation/BossFightTests.cs`, `Tests/EditMode/Formulas/BossFormulaTests.cs`.

## Casos especiais
- **Buffer de inimigos lotado** quando é hora do chefe: ele espera uma vaga, como um monstro comum.
- **Fase máxima** (maior `int`): o chefe morre, mas a fase não avança. Ver [números grandes](numeros-grandes.md).
- **Fase gigante**: vida e ataque do chefe saturam no maior `float` em vez de virar infinito.
- **Save no meio da luta**: o chefe não é salvo; ao carregar, a fase volta com os abates zerados (ou com a meta cumprida, se estava em treino).
- **Ganho offline** não simula chefes: usa só os monstros comuns da fase atual (ver [ganho offline](ganho-offline.md)).
- **Flechas a caminho** de um chefe que foi embora erram sem causar dano.
