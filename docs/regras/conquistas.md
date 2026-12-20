# Conquistas

## Objetivo
Dar metas claras de curto e longo prazo (um dos pedidos mais comuns em idle games) e recompensar cada uma com um **bônus permanente** de dano e ouro, que vale também depois de renascer.

## Descrição

### O que é medido
| Tipo (`AchievementKind`) | Contador | Zera ao renascer? |
|---|---|---|
| `MonstersDefeated` | monstros derrotados (inclui chefes e abates do ganho offline) | não |
| `BossesDefeated` | chefes derrotados | não |
| `StageReached` | maior fase de todas as jornadas | não |
| `HeroLevel` | maior nível de todas as jornadas | não |
| `Rebirths` | renascimentos | não |

### Desbloqueio
- A conquista desbloqueia quando o contador chega à meta (`Target`). Não volta a bloquear.
- A checagem roda no fim do tick **só quando algum contador mudou** (marca de "sujo"), percorrendo a lista sem alocar.
- Desbloquear dispara `AchievementUnlocked`, recalcula o bônus permanente e mostra o aviso **"Conquista! …"** por alguns segundos.

### Bônus
```
somaBônusConquistas = soma dos bônus das conquistas desbloqueadas
bônusPermanente     = (1 + almas × bônusPorAlma) × (1 + somaBônusConquistas)
```
O bônus entra no ataque do herói e no ouro dos monstros (ver [Renascer](renascer.md)). Herói mais forte também tira a fase do [modo treino](chefes.md).

### Lista inicial (GameBalance)
A ordem é a do save: **acrescentar sempre no fim**, nunca reordenar ou remover do meio.

| # | Conquista | Bônus |
|---|---|---|
| 0–3 | Derrote 100 / 1 000 / 10 000 / 100 000 monstros | +2% / +3% / +5% / +10% |
| 4–7 | Derrote 1 / 10 / 50 / 200 chefes | +2% / +3% / +5% / +10% |
| 8–11 | Chegue à fase 10 / 25 / 50 / 100 | +2% / +3% / +5% / +10% |
| 12–15 | Herói no nível 10 / 25 / 50 / 100 | +2% / +3% / +5% / +10% |
| 16–18 | Renasça 1 / 5 / 20 vezes | +5% / +10% / +20% |

Tudo desbloqueado: +100% de dano e ouro.

### Na tela
- Botão **Conquistas** na faixa da fase abre a lista com rolagem: total desbloqueado e bônus somado no topo; cada conquista com o bônus e, se bloqueada, o progresso ("37/100").
- A lista é refeita ao abrir e quando uma conquista sai com a janela aberta.
- Fecha pelo X, tocando fora, ou com Esc (PC) / Voltar (Android).

## Onde está no código
- `Core/Achievements/AchievementKind.cs`, `LifetimeStats.cs` (contadores), `AchievementProgress.cs` (desbloqueadas e bônus), `AchievementSystem.cs` (checagem).
- `Core/Config/AchievementConfig.cs` e `Data/GameBalance.cs` — a lista.
- `Core/Simulation/GameSimulation.cs` — checa no tick, no offline, ao renascer e ao carregar.
- `UI/AchievementsPanel.cs`, `UI/AchievementToast.cs`, `UI/Formatting/ProgressText` — telas e textos.
- Testes: `Tests/EditMode/Achievements/AchievementTests.cs`.

## Casos especiais
- **Save antigo** (sem conquistas): os recordes vêm da fase e do nível atuais, e as conquistas que eles já batem desbloqueiam ao carregar (com o aviso).
- **Save com mais conquistas que o balanceamento** (alguma removida): o excesso é ignorado. Com menos (conquista nova): as novas começam bloqueadas.
- **Várias conquistas de uma vez**: todas desbloqueiam; o aviso mostra a última.
- **Contadores gigantes**: saturam no maior valor finito.
