# Habilidades ativas do arqueiro

## Objetivo
Dar ao jogador momentos de impacto além do tiro normal e uma escolha a mais: deixar o herói usar as habilidades sozinho (padrão, combina com idle) ou usar na mão, guardando para o chefe. São quatro habilidades ativas, liberadas pelo nível do herói. As passivas (Tiro múltiplo, Flecha perfurante, Ricochete) ficam para depois.

## Descrição

### As quatro habilidades
| # | Habilidade | Libera no nível | Recarga | Efeito |
|---|---|---|---|---|
| 1 | **Chuva de flechas** | 3 | 15 s | Acerta na hora **todos** os monstros vivos a até 2,5 unidades do alvo, com 1,2× o ataque |
| 2 | **Flecha de fogo** | 6 | 12 s | Flecha de 1,5× o ataque que **queima**: 0,3× o ataque por segundo durante 4 s, em pulsos de 0,5 s |
| 3 | **Flecha de gelo** | 10 | 16 s | Flecha de 1,2× o ataque que deixa o alvo **50% mais lento** (andar e atacar) por 4 s |
| 4 | **Foco do caçador** | 15 | 40 s | Durante 6 s: +50% de velocidade de ataque e +20 pontos percentuais de chance de crítico |

Os valores ficam em `GameBalance` (campo `_skills`, tipo `SkillConfig`) e podem ser mudados no Inspector.

### Fórmulas (`Core/Formulas/SkillFormula.cs`)
```
ataqueDaHabilidade = ataqueDoHerói × multiplicador        (satura em vez de virar infinito)
danoNoMonstro      = DamageFormula(ataqueDaHabilidade, defesaDoMonstro)   (sem crítico)
intervaloNoFoco    = intervaloDeAtaque / (1 + bônusDeVelocidade)
críticoNoFoco      = mín(1, chanceDeCrítico + bônusDeCrítico)
fatorDeLentidão    = 1 − lentidão                         (limitado entre 0 e 1)
danoPorPulso       = danoPorSegundoDaQueimadura × intervaloDoPulso
fraçãoDaRecarga    = restante / recarga                   (para o relógio do botão)
```
- O dano por segundo da queimadura passa pela defesa do monstro uma vez, quando ela é aplicada.
- Roubo de vida vale no impacto das habilidades (Chuva, Fogo, Gelo), não nos pulsos da queimadura.
- Monstro lento: passo = velocidade × fator × tempo; a recarga do ataque dele também anda no ritmo do fator.

### Quando uma habilidade pode ser usada
1. Está **ligada**: a recarga configurada é maior que zero (recarga zero desliga a habilidade; a configuração padrão do Core, sem `GameBalance`, deixa todas desligadas).
2. Está **liberada**: nível do herói ≥ nível que libera.
3. Está **pronta**: recarga zerada.
4. O herói está vivo e há um monstro vivo **dentro do alcance** dele (o mais próximo vira o alvo).

Se faltar alvo, nada é gasto: a recarga não começa. Usar começa a recarga e dispara `SkillCast` (habilidade, alvo, posição).

### Automático e manual
- **Automático (padrão)**: a cada tick, o `SkillSystem` usa cada habilidade que estiver pronta, na ordem 1 a 4.
- **Manual**: botão **Auto** desligado; a habilidade só sai pelo toque/clique no botão ou, no PC, pelas teclas **1 a 4** (fileira de cima ou teclado numérico).
- A escolha vai para o save (`SaveData.SkillsManual`). Save antigo, sem o campo, carrega no automático.

### Flechas de fogo e gelo
Com flechas ligadas (`ProjectileSpeed` > 0), fogo e gelo saem como flecha de verdade (`ProjectileState.Effect`); dano e efeito entram quando ela chega. Sem flechas, entram na hora. Se o alvo morrer antes da chegada, a flecha some sem efeito.

### Estados no monstro
- **Queimando**: renovar a queimadura reinicia o tempo e fica com o maior dano por segundo (não soma).
- **Lento**: renovar reinicia o tempo e fica com a lentidão mais forte.
- Os pulsos da queimadura disparam `EnemyHit` com `IsBurn = true`; podem matar, e a morte rende ouro e XP normalmente.

### Na tela
- **Barra de habilidades** na direita do cabeçalho da aba de atributos: ícone, sombra de relógio da recarga, segundos restantes, "Nv X" enquanto bloqueada, tecla do atalho no canto (só no PC) e moldura dourada enquanto o Foco vale. Ao lado, o botão **Auto** (verde ligado, marrom desligado).
- **Efeitos** (`SkillEffectPlayer`): faíscas caindo na Chuva, explosão laranja/azul na chegada das flechas de fogo/gelo, círculo dourado no herói no Foco, faísca pequena de fogo a cada pulso.
- Flechas de fogo e gelo pintadas de laranja/azul (desenho e rastro); monstro queimando fica alaranjado, lento fica azulado; herói dourado durante o Foco.
- Número da queimadura laranja e menor, sem o tranco e o clarão de um golpe.

## Onde está no código
- `Core/Skills/` — `SkillId`, `ArrowEffect`, `SkillState` (recargas, Foco, automático), `SkillSystem` (quando e como usar), `SkillEffects` (aplica fogo/gelo), `StatusEffectSystem` (pulsos e lentidão).
- `Core/Config/SkillConfig.cs` — valores; `Core/Formulas/SkillFormula.cs` — fórmulas.
- `Core/Combat/CombatSystem.cs` (Foco no intervalo e no crítico, monstro lento atacando), `Core/Movement/MovementSystem.cs` (monstro lento andando), `Core/Combat/ProjectileSystem.cs` (flecha com efeito).
- `Core/Simulation/GameSimulation.cs` — `TryCastSkill`, `SetSkillAutoCast`, ordem do tick.
- `Data/GameBalance.cs` — valores de produção; `Save/SaveData.cs` + `SaveMapper.cs` — `SkillsManual`.
- `UI/SkillBar.cs` — botões, teclas 1 a 4 e Auto; `UI/DamageNumbers.cs` — cor da queimadura.
- `Presentation/SkillEffectPlayer.cs`, `WorldPresenter.cs`, `ArrowView.cs`, `CharacterView.SetStatusTint`.
- Testes: `Tests/EditMode/Skills/SkillSystemTests.cs`, `Tests/EditMode/Formulas/SkillFormulaTests.cs`, `Tests/EditMode/Save/SaveMapperTests.cs`.

## Casos especiais
- **Renascer**: zera as recargas e o Foco; a escolha automático/manual fica.
- **Carregar save**: recargas começam zeradas (não vão para o save).
- **Ganho offline**: as habilidades **não** entram na estimativa offline (estimativa conservadora).
- **Herói caído**: nenhuma habilidade sai até ele voltar; as recargas continuam correndo.
- **Teclas 1 a 4** são atalho extra do PC; tudo também funciona por toque/clique (regra das duas plataformas).
- **Ritmo**: com as habilidades o jogo de teste do ritmo chega à fase 29 em 1 h e 86 em 24 h (antes: 22 e 80); com o começo mais leve dos monstros, 29 e 87, dentro dos limites do teste (12–35 e 45–90).
