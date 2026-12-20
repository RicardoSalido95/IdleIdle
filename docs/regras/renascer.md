# Renascer (prestígio)

## Objetivo
Dar uma saída quando o herói empaca: trocar a jornada atual por **Almas**, que deixam a próxima jornada mais rápida e mais longa. É opcional (o jogador escolhe quando), e cada Renascer rende mais quanto mais longe ele chegou.

## Descrição

### Quando pode renascer
A partir da fase `UnlockStage` (25), contando a **maior fase da jornada**.

### Almas ganhas
```
almas = piso(almasNaFaseMínima × (maiorFase ÷ faseMínima)^expoente)    se maiorFase ≥ faseMínima
almas = 0                                                               caso contrário
```
Com os valores iniciais (3 Almas na fase 25, expoente 2): fase 25 → 3, fase 35 → 5, fase 50 → 12, fase 75 → 27, fase 100 → 48. O expoente maior que 1 recompensa ir mais longe antes de renascer.

### Bônus das Almas
```
multiplicadorAlmas = 1 + almas × bônusPorAlma
bônusPermanente    = multiplicadorAlmas × (1 + somaBônusConquistas)
ataqueHerói        = ataque (pontos e nível) × bônusPermanente
ouroDoMonstro      = ouro(fase) × bônusPermanente
```
- Soma por Alma (não juros compostos), para crescer de forma previsível: 10 Almas = +100%.
- Multiplica o bônus das [conquistas](conquistas.md), para as duas fontes valerem a pena juntas.
- O bônus entra no ataque (e por ele no dano offline) e no ouro dos monstros, chefes e do ganho offline. Não entra no XP.

### O que zera e o que fica
| Zera | Fica |
|---|---|
| Fase (volta à 1) e maior fase da jornada | Almas e número de renascimentos |
| Nível e XP | Conquistas e o bônus delas |
| Ouro | Recordes da conta (maior fase, maior nível, monstros e chefes) |
| Pontos de atributo | |
| Modo treino, chefe e monstros em campo | |

### Na tela
- Botão **Renascer** na faixa da fase abre a janela: Almas e o bônus delas, renascimentos, maior fase da jornada e quanto renascer agora rende (ou a fase que falta).
- O botão da janela pede **dois toques** ("Tocar de novo para confirmar"), porque renascer zera a jornada. Fechar a janela cancela a confirmação.
- Fecha pelo X, tocando fora, ou com Esc (PC) / Voltar (Android).

### Valores iniciais (GameBalance)
| Campo | Valor |
|---|---|
| Fase mínima | 25 |
| Almas na fase mínima | 3 |
| Expoente | 2 |
| Bônus por Alma | +10% dano e ouro |

## Onde está no código
- `Core/Formulas/PrestigeFormula.cs` — Almas e multiplicador; `Core/Formulas/BonusFormula.cs` — bônus total e onde ele entra.
- `Core/Prestige/PrestigeState.cs` — Almas e renascimentos.
- `Core/Simulation/GameSimulation.cs` — `SoulsForRebirth`, `CanRebirth`, `TryRebirth`, recálculo do bônus.
- `Core/Hero/HeroProgression.cs` — `ResetForRebirth`, `SetBonusMultiplier`.
- `Core/Progression/StageProgress.cs` — `HighestStage`, `ResetForRebirth`.
- `Core/Config/PrestigeConfig.cs` e `Data/GameBalance.cs` — os valores.
- `UI/RebirthPanel.cs` + `UI/Formatting/ProgressText.BuildRebirthInfo` — a janela.
- Fluxo em [renascer](../fluxos/renascer.md).
- Testes: `Tests/EditMode/Prestige/RebirthTests.cs`, `Tests/EditMode/Formulas/PrestigeFormulaTests.cs`.

## Casos especiais
- **Abaixo da fase mínima**: `TryRebirth` não faz nada e o botão fica desligado ("Ainda não").
- **Fase gigante**: as Almas saturam no maior `double` finito.
- **Save antigo** (antes do Renascer): carrega com 0 Almas; a maior fase da jornada vira a fase atual.
- **Almas negativas ou inválidas no save**: viram 0.
- **Flechas no ar** ao renascer seguem até sumir; os alvos já foram removidos, então erram.
