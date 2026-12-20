# Tick da simulação

## Objetivo
Mostrar o que acontece a cada frame e a cada tick: como o tempo vira lógica e como a lógica vira imagem.

## Descrição

### A cada frame (`GameBootstrap.Update`)
1. `FixedTickRunner.Advance(Time.deltaTime)` soma o tempo do frame (já multiplicado pela [velocidade do jogo](../regras/velocidade-do-jogo.md), via `Time.timeScale`) e devolve quantos ticks rodar (0, 1 ou mais; no máximo `MaxTicksPerFrame`).
2. Roda `GameSimulation.Tick(passoFixo)` essa quantidade de vezes.
3. `WorldPresenter.Render(alpha)` posiciona herói, monstros e flechas, interpolando entre a posição anterior e a atual.
4. Conta o tempo do autosave.
5. No `LateUpdate`, a `SideScrollCamera` segue o herói e manda o `ParallaxBackground` reposicionar o cenário (ver [cenário](../regras/cenario.md)).

### A cada tick (`GameSimulation.Tick`)
A ordem é fixa e importa:

| # | Sistema | O que faz |
|---|---|---|
| 1 | `EnemySpawnSystem` | Faz nascer um inimigo, se for a hora e houver vaga; com a meta da fase cumprida, faz nascer o chefe (e ninguém mais enquanto ele luta) |
| 2 | `MovementSystem` | Guarda as posições anteriores; herói corre para a direita (ou até o monstro entrar no alcance), inimigos andam até o herói |
| 3 | `SkillSystem` | Desconta as recargas e o Foco do caçador; com o automático ligado, usa as habilidades prontas (ver [habilidades](../regras/habilidades.md)) |
| 4 | `CombatSystem` | Herói dispara (flecha ou golpe instantâneo); depois os inimigos atacam (os de perto acertam na hora; os atiradores arremessam um projétil) |
| 5 | `ProjectileSystem` | Flechas voam; as que chegam aplicam o dano (e o fogo ou gelo da flecha de habilidade) |
| 6 | `EnemyShotSystem` | Projéteis dos monstros atiradores voam até o herói; os que chegam tiram vida (ver [inimigos](../regras/inimigos.md)) |
| 7 | `StatusEffectSystem` | Desconta a lentidão e aplica os pulsos da queimadura |
| 8 | `DeathSystem` | Remove inimigos mortos (ouro, XP — que pode subir o nível —, abate; chefe derrotado sobe a fase); se o herói caiu, cancela os projéteis dos monstros, e o chefe vence (treino) ou a fase recomeça |
| 9 | `BossSystem` | Desconta o prazo do chefe; se acabou, o chefe sai e a fase entra em treino |
| 10 | `WorldRecenterSystem` | Se o herói passou de 1000 unidades, desloca o mundo todo (inclusive flechas e projéteis) de volta para perto da origem |
| 11 | `AchievementSystem` | Confere as conquistas |

Motivos da ordem:
- Movimento antes do combate: quem acabou de chegar ao alcance já pode atacar.
- Habilidades antes do combate: o Foco do caçador usado neste tick já encurta a recarga do disparo deste tick, e a flecha de habilidade sai junto com as outras.
- Flechas depois do combate: a flecha disparada neste tick já começa a voar. O mesmo vale para os projéteis dos monstros, que voam logo depois das flechas; o herói que cai com eles é resolvido no `DeathSystem` do mesmo tick.
- Queimadura depois das flechas: a flecha de fogo que chegou neste tick já conta o tempo da queimadura; quem morre queimado é removido no mesmo tick pelo `DeathSystem`.
- Mortes depois das flechas: quem morreu neste tick some antes de a tela desenhar, e nenhum sistema precisa checar "morreu no meio do tick" além do próprio combate.
- Prazo do chefe depois das mortes: se o chefe morre no mesmo tick em que o prazo acaba, vale a vitória.
- Por último, `UpdateAchievements`: atualiza o recorde de nível e, só se algum contador mudou, confere as [conquistas](../regras/conquistas.md) (conquista nova recalcula o bônus permanente).

Durante o tick os sistemas disparam eventos em `GameEvents`; a Presentation e a UI reagem a eles (criar boneco, tocar animação, atualizar texto).

```mermaid
sequenceDiagram
    participant U as Unity (Update)
    participant B as GameBootstrap
    participant R as FixedTickRunner
    participant S as GameSimulation
    participant E as GameEvents
    participant P as WorldPresenter / HudPresenter

    U->>B: Update()
    B->>R: Advance(deltaTime)
    R-->>B: n ticks
    loop n vezes
        B->>S: Tick(passoFixo)
        S->>S: Spawn → Movement → Skills → Combat → Projectiles → EnemyShots → Status → Death → Boss → Recenter → Conquistas
        S-->>E: eventos (nasceu, acertou, morreu, ouro, XP…)
        E-->>P: reage (pool, animação, texto)
    end
    B->>P: Render(alpha)
```

### Interpolação
```
alpha = tempoAcumulado / passoFixo            (0 a 1)
posiçãoNaTela = anterior + (atual − anterior) × alpha
```
Com 30 ticks por segundo e a tela a 60 fps, cada tick é desenhado em dois frames, e a interpolação evita o movimento "aos saltos".

## Onde está no código
- `App/GameBootstrap.cs` — `Update`.
- `Core/Simulation/FixedTickRunner.cs` — contagem de ticks e `Alpha`.
- `Core/Simulation/GameSimulation.cs` — ordem dos sistemas.
- `Presentation/WorldPresenter.cs` — `Render`.
- Decisão: [tick fixo próprio](../decisoes/2026-12-18-tick-fixo-proprio.md).
- Testes: `Tests/EditMode/Simulation/`.

## Casos especiais
- **Frame muito longo** (travada, volta do segundo plano): roda no máximo `MaxTicksPerFrame` ticks e descarta o resto; o tempo fora de verdade é pago pelo [ganho offline](../regras/ganho-offline.md).
- **Novo sistema** (ex.: habilidades, regeneração): criar a classe na pasta do assunto dentro do Core e chamá-la em `GameSimulation.Tick` na posição certa, atualizando a tabela acima.
- **Desempenho**: nenhum sistema aloca memória no tick. Inimigos e flechas ficam em arrays fixos de structs, alterados por `ref`; eventos usam structs; a UI só atualiza texto quando recebe evento; bonecos e flechas vêm de pools.
