# Renascer (fluxo)

## Objetivo
Mostrar, passo a passo, o que acontece quando o jogador renasce: da janela até a nova jornada começar com o bônus das Almas. A regra (quando pode, quantas Almas, quanto vale cada uma) está em [renascer](../regras/renascer.md).

## Descrição

1. O jogador toca/clica em **Renascer** na faixa da fase (`StageStatusBar`) e a janela (`RebirthPanel`) abre mostrando Almas, bônus e quanto renascer agora rende.
2. Primeiro toque no botão da janela: se `GameSimulation.CanRebirth` for falso, nada acontece ("Ainda não"). Se for verdadeiro, o botão passa a "Tocar de novo para confirmar".
3. Segundo toque: a UI chama `GameSimulation.TryRebirth()`. A UI só repassa a ação; toda a regra fica no Core.
4. No Core, `TryRebirth`:
   1. Calcula as Almas pela maior fase da jornada (`PrestigeFormula.SoulsForStage`).
   2. Remove chefe e monstros em campo (evento `EnemyDespawned` de cada um).
   3. Soma as Almas e conta mais um renascimento (`PrestigeState.RegisterRebirth`).
   4. Zera a jornada: fase 1, maior fase 1, sem treino (`StageProgress.ResetForRebirth`), ouro 0, nível 1, XP 0, sem pontos de atributo e vida cheia (`HeroProgression.ResetForRebirth`).
   5. Marca as estatísticas como mudadas e checa as conquistas (a de renascimentos pode concluir aqui).
   6. Recalcula o bônus permanente (`BonusFormula.Total`) e aplica no herói e no ouro.
   7. Dispara `StageChanged`, `StageProgressChanged` e `Reborn`.
5. HUD, faixa da fase, aba de atributos e janela se atualizam pelos eventos. O jogo salva no próximo autosave, ao perder o foco ou ao sair.

```mermaid
flowchart TD
    A[Toque em Renascer na faixa da fase] --> B[Janela Renascer abre]
    B --> C{CanRebirth?}
    C -- Não --> D[Botão: Ainda não]
    C -- Sim --> E[1º toque: Tocar de novo para confirmar]
    E --> F{2º toque?}
    F -- Fechou a janela --> G[Confirmação cancelada]
    F -- Sim --> H[TryRebirth no Core]
    H --> I[Almas = PrestigeFormula pela maior fase]
    I --> J[Remove inimigos em campo]
    J --> K[Zera fase, ouro, nível, XP e atributos]
    K --> L[Checa conquistas]
    L --> M[Recalcula bônus permanente]
    M --> N[Eventos: StageChanged, StageProgressChanged, Reborn]
    N --> O[UI se atualiza; nova jornada na fase 1]
```

## Onde está no código
- `UI/StageStatusBar.cs` (botão), `UI/RebirthPanel.cs` (janela e dois toques), `UI/OverlayWindow.cs` (abrir/fechar).
- `Core/Simulation/GameSimulation.cs` — `CanRebirth`, `SoulsForRebirth`, `TryRebirth`, `RefreshBonus`.
- `Core/Prestige/PrestigeState.cs`, `Core/Progression/StageProgress.cs`, `Core/Hero/HeroProgression.cs`.
- Testes: `Tests/EditMode/Prestige/RebirthTests.cs`.

## Casos especiais
- **Renascer antes da fase mínima**: `TryRebirth` devolve falso e não muda nada.
- **Fechar a janela no meio da confirmação**: volta ao primeiro passo; nunca renasce com um toque só.
- **App fechado logo depois de renascer**: o save seguinte já grava a jornada nova; se o app morrer antes do save, o jogador volta ao estado de antes de renascer (não perde nada).
- **Ganho offline depois de renascer**: usa o herói da jornada nova, já com o bônus das Almas.
