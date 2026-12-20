# Progressão: fases, XP e nível do herói

## Objetivo
Definir como o jogador avança: as fases (inimigos mais fortes, mais ouro e XP, cada uma fechada por um [chefe](chefes.md)) e o nível do herói, que sobe sozinho com o XP dos abates. O ouro fica todo para os [atributos](atributos.md). Quando o herói empaca, o [Renascer](renascer.md) troca a jornada por bônus permanente.

## Descrição

### Fases
- O jogo começa na **fase 1**.
- Cada monstro comum derrotado conta um abate, até a meta `KillsToAdvance`. Com a meta cumprida aparece o **chefe**; derrotá-lo sobe a fase e zera o contador. Se o chefe vence, a fase entra em **modo treino**. Ver [chefes e modo treino](chefes.md).
- Inimigos que nascem depois disso usam a força, o ouro e o XP da nova fase (ver [inimigos](inimigos.md)).

### Derrota do herói
Quando a vida do herói chega a zero:
1. todos os inimigos são removidos (sem dar ouro nem XP);
2. se era a luta contra o chefe, a fase entra em **modo treino** ([chefes](chefes.md)); senão, os abates da fase zeram — **a fase continua a mesma**;
3. o herói volta com a vida cheia e o ataque pronto.

O ouro, o XP e o nível já ganhos não são perdidos.

### Ritmo esperado
Ritmo escolhido: **lento**. Cada fase pesa, e o avanço vai ficando mais devagar sem parede dura.
Medido com um bot que compra o ponto de atributo mais barato a cada 5 segundos, sem ganho offline e **sem renascer** (com chefes e conquistas; medido em 20/12/2026):

| Tempo de jogo | Fase | Chefes vencidos / tentados | Bônus das conquistas |
|---|---|---|---|
| 1 min | 2 | 1 / 1 | +2% |
| 10 min | 8 | 7 / 13 | +6% |
| 30 min | 16 | 15 / 35 | +11% |
| 1 h | 24 | 23 / 65 | +11% |
| 8 h | 47 | 46 / 228 | +20% |
| 24 h | 61 | 60 / 334 | +40% |
| 72 h | 72 | 71 / 432 | +40% |

Os chefes quase não mudaram o ritmo de antes (que era 2, 8, 16, 23, 50, 64 e 77): o herói perde muitas lutas, treina, fica mais forte e vence. O Renascer libera na fase 25, por volta da primeira hora, e é ele que tira o jogador do ritmo cada vez mais lento das fases altas.

- O começo é rápido de propósito: o jogador novo passa da fase 1 no primeiro minuto e vê o herói ficar mais forte. Depois o ritmo cai.
- O herói morre com frequência e repete a fase ou perde para o chefe; isso faz parte do ritmo (o ouro continua entrando e compra mais pontos, e herói mais forte tenta o chefe de novo sozinho).
- O teste `Tests/EditMode/Stress/BalancePaceStressTests.cs` falha se o ritmo sair da faixa (fase 12–35 em 1 h, 45–90 em 24 h). Mudou o ritmo de propósito? Atualize as faixas e esta tabela. Medida mais recente (com passivas e vida ×1,17): fase 3 em 1 min, 27 em 1 h e 82 em 24 h; herói no nível 5, 25 e 62. O teste também escreve esses números no resultado.

### XP e nível do herói
Cada inimigo derrotado dá XP (ver [inimigos](inimigos.md)). Quando o XP acumulado chega ao necessário, o herói sobe de nível **sozinho**; a sobra passa para o nível seguinte.
```
xpNecessário(nível) = xpBase × crescimentoXp^(nível − 1)
```
- Um XP grande pode subir vários níveis de uma vez (a sobra é descontada nível a nível).
- Não existe compra de nível com ouro.

### Bônus de cada nível
O nível dá uma porcentagem pequena de ataque e vida, aplicada **depois** dos pontos de atributo:
```
ataque  = (ataqueBase + pontosDeForça × ataquePorForça) × (1 + bônusAtaque × (nível − 1))
vidaMáx = (vidaBase   + pontosDeVida  × vidaPorPonto)   × (1 + bônusVida   × (nível − 1))
```
- Porcentagens somadas, não juros compostos: no nível 11 com 2% por nível, o bônus é +20%.
- Ao subir de nível, a vida ganha entra também na vida atual (ajuda na hora, no meio da luta).

### Barra de XP na tela
- Fica no pé da barra do topo, de ponta a ponta, com o texto **"12 / 30 XP"** (XP no nível atual / necessário).
- Cada monstro derrotado solta um número **"+X XP"** azul acima dele: o número sobe um pouco, faz um arco e voa até a barra, encolhendo.
- A barra **espera o número chegar** para encher (animada) e dá um pulinho. Se o nível subiu, ela enche até o fim, volta a zero e continua até o XP atual.
- Até 12 números no ar ao mesmo tempo; se passar disso, o XP entra na barra direto, sem número.
- O texto "Nível N" no canto do topo muda na hora em que o nível sobe.

### Valores iniciais (GameBalance)
| Campo | Valor |
|---|---|
| Abates para chamar o chefe | 10 |
| XP do nível 1 → 2 | 10 |
| Crescimento do XP necessário | ×1,25 por nível |
| Bônus de ataque por nível | +2% |
| Bônus de vida por nível | +2% |
| XP por inimigo (fase 1) | 2 (ver [inimigos](inimigos.md)) |

## Onde está no código
- `Core/Progression/StageProgress.cs` — fase, abates, chefe e modo treino; `Core/Progression/BossSystem.cs` — prazo do chefe.
- `Core/Hero/HeroProgression.cs` — `AddExperience` (sobe de nível), `ExperienceToNextLevel`, `ExperienceFraction`, recálculo dos atributos.
- `Core/Hero/HeroState.cs` — `Level` e `Experience`.
- `Core/Formulas/HeroLevelFormula.cs` — XP necessário e bônus por nível.
- `Core/Combat/DeathSystem.cs` — conta abates, dá ouro e XP e trata a derrota do herói.
- `Core/Simulation/GameEvents.cs` — `EnemyDied` (traz o XP e a posição do monstro), `ExperienceChanged`, `HeroLevelChanged`.
- `UI/ExperienceBar.cs` — a barra; `UI/ExperienceFlyout.cs` — os números "+X XP"; `UI/HudPresenter.cs` — fase, nível, vida e liga os dois.
- Testes: `Tests/EditMode/Formulas/HeroLevelFormulaTests.cs`, `Tests/EditMode/Hero/HeroExperienceTests.cs`, `Tests/EditMode/Simulation/GameSimulationTests.cs`.

## Casos especiais
- **Save com valores inválidos** (nível ou fase menor que 1): viram 1 ao carregar. XP negativo vira 0.
- **Save antigo** (antes do XP): carrega com o nível que tinha e XP 0.
- **XP zero, negativo ou inválido**: ignorado.
- **XP necessário zerado no balanceamento**: o nível não sobe (sem laço infinito); o `GameBalance` não deixa o crescimento abaixo de 1.
- **XP gigante**: o XP acumulado satura no maior `double`. Quando o XP necessário passa do que o `double` aguenta (nível 3 172 com o balanceamento atual), a barra para de encher e o nível para ali. O nível também nunca passa de `HeroLevelFormula.MaxLevel`.
- **Fase máxima**: na maior fase possível (maior `int`) os abates contam e o chefe aparece, mas a fase não avança. Ver [números grandes](numeros-grandes.md).
- **Offline**: dá ouro e XP (pode subir de nível), mas não muda a fase (ver [ganho offline](ganho-offline.md)).
- **Fase muito alta**: com crescimento exponencial, a vida dos inimigos acaba passando do herói; é o "muro" natural que pede comprar atributos e, mais tarde, [renascer](renascer.md).
