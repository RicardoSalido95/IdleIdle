# Progressão: fases e nível do herói

## Objetivo
Definir como o jogador avança: as fases (inimigos mais fortes, mais ouro) e a compra de níveis para o herói.

## Descrição

### Fases
- O jogo começa na **fase 1**.
- Cada inimigo derrotado conta um abate. Ao chegar a `KillsToAdvance` abates, a fase sobe 1 e o contador zera.
- Inimigos que nascem depois disso usam a força e o ouro da nova fase (ver [inimigos](inimigos.md)).

### Derrota do herói
Quando a vida do herói chega a zero:
1. todos os inimigos são removidos (sem dar ouro);
2. os abates da fase zeram — **a fase continua a mesma**;
3. o herói volta com a vida cheia e o ataque pronto.

O ouro já ganho não é perdido.

### Nível do herói
O jogador gasta ouro para subir o herói de nível.
```
custo(nível)  = custoBase × crescimentoCusto^(nível − 1)
ataque(nível) = ataqueBase + ataquePorNível × (nível − 1)
vidaMáx(nível)= vidaBase   + vidaPorNível   × (nível − 1)
```
- O custo cresce exponencialmente e os atributos linearmente: cada nível fica relativamente mais caro, o que pede avançar de fase para ganhar mais ouro.
- Ao subir de nível, a vida ganha entra também na vida atual (ajuda na hora, no meio da luta).
- Cada nível também dá **pontos de atributo** para o jogador distribuir (ver [atributos](atributos.md)).
- O botão de subir nível fica no cabeçalho da aba de atributos e é desabilitado quando falta ouro.

### Valores iniciais (GameBalance)
| Campo | Valor |
|---|---|
| Abates para avançar de fase | 10 |
| Custo do nível 1 → 2 | 10 |
| Crescimento do custo | ×1,15 |
| Ataque por nível | +2 |
| Vida por nível | +10 |

## Onde está no código
- `Core/Progression/StageProgress.cs` — fase e abates.
- `Core/Hero/HeroProgression.cs` — compra de nível.
- `Core/Formulas/HeroLevelFormula.cs` — custo e atributos por nível.
- `Core/Combat/DeathSystem.cs` — conta abates e trata a derrota do herói.
- `UI/HudPresenter.cs` — mostra fase, nível, custo e o botão (que fica no cabeçalho da aba de atributos).
- Testes: `Tests/EditMode/Formulas/HeroLevelFormulaTests.cs`, `Tests/EditMode/Simulation/GameSimulationTests.cs`.

## Casos especiais
- **Save com valores inválidos** (nível ou fase menor que 1): viram 1 ao carregar.
- **Fase muito alta**: com crescimento exponencial, a vida dos inimigos acaba passando do herói; é o "muro" natural que pede subir de nível. Quando existir prestígio, ele entra aqui.
