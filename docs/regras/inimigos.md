# Inimigos

## Objetivo
Definir como os inimigos nascem, quão fortes são em cada fase, quanto ouro e XP dão e o que acontece quando morrem.

## Descrição

### Nascimento
- A cada `SpawnIntervalSeconds` nasce um inimigo, desde que haja menos de `MaxAliveEnemies` vivos.
- Se estiver lotado, o próximo nasce assim que uma vaga abrir.
- Posição: **à frente do herói** (à direita, fora da tela), na linha do chão: `x = xHerói + SpawnDistance + sorteio(0, SpawnSpread)`, `y = 0`. A variação evita monstros empilhados.
- **Tipo**: cada inimigo recebe um tipo sorteado entre os liberados na fase (`EnemyState.Kind`); o tipo muda a força, o jeito de lutar e a aparência. Ver [Tipos de monstro](#tipos-de-monstro).
- Cada inimigo recebe um **Id único** (a Presentation usa o Id para achar o boneco certo).
- O inimigo nasce com os atributos, o ouro e o XP **da fase atual** e com a recarga de ataque cheia.

### Força por fase
Crescimento exponencial:
```
vida(fase)   = vidaBase   × crescimentoVida^(fase − 1)
ataque(fase) = ataqueBase × crescimentoAtaque^(fase − 1)
ouro(fase)   = ouroBase   × crescimentoOuro^(fase − 1)
xp(fase)     = xpBase     × crescimentoXp^(fase − 1)
```
Velocidade, alcance, defesa e crítico não mudam com a fase.

### Começo mais leve (fases 1 a 7)
Para as primeiras fases não travarem o jogador novo, vida e ataque dos monstros (e dos chefes, que partem deles) são multiplicados por um fator que começa em 0,6 e sobe em linha reta até 1 na fase 8:
```
fator(fase) = 1 − fraqueza × (fim − fase) / (fim − 1)     se fase < fim
fator(fase) = 1                                            se fase ≥ fim
vida  = vida(fase)   × fator(fase)
ataque = ataque(fase) × fator(fase)
```
Com `fraqueza = 0,4` e `fim = 8`:

| Fase | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8+ |
|---|---|---|---|---|---|---|---|---|
| Fator | 0,60 | 0,66 | 0,71 | 0,77 | 0,83 | 0,89 | 0,94 | 1,00 |

- Ouro e XP **não** caem: o começo fica mais rápido sem render menos.
- O ganho offline usa os mesmos números (mesma fórmula).
- `EarlyStagesEnd` ≤ 1 ou `EarlyStageWeakness` = 0 desliga. A fraqueza é limitada a 90% no `GameBalance` (100% deixaria a vida zero).
- Ritmo no teste de 1 h / 24 h: fase 29 e 87 (antes 29 e 86); aos 10 min o jogo já chega à fase 11.

### Tipos de monstro
Quatro tipos, liberados aos poucos para o começo ficar simples e o meio do jogo ganhar variedade. Cada tipo parte do monstro comum da fase (força da fase e começo mais leve já aplicados) e multiplica alguns valores:

| Tipo (`EnemyKind`) | Aparência | Aparece a partir da fase | Peso no sorteio | Vida | Ataque | Andar | Ritmo de ataque | Alcance | Ouro e XP |
|---|---|---|---|---|---|---|---|---|---|
| Comum (`Common`) | Orc | 1 | 4 | ×1 | ×1 | ×1 | ×1 | 2 (de perto) | ×1 |
| Tanque (`Tank`) | Ogro | 5 | 2 | ×2,5 | ×1,3 | ×0,6 | ×0,7 | 2 (de perto) | ×2 |
| Rápido (`Fast`) | Goblin | 10 | 2 | ×0,6 | ×0,7 | ×2 | ×1,6 | 2 (de perto) | ×0,8 |
| Atirador (`Ranged`) | Orc lançador (Orc menor e arroxeado) | 15 | 2 | ×0,7 | ×0,9 | ×0,9 | ×0,8 | 4,5 (de longe) | ×1,3 |

Fórmulas (`Core/Formulas/EnemyKindFormula.cs`):
```
chance(tipo)     = peso(tipo) ÷ soma dos pesos dos tipos liberados na fase
vida             = vida(fase) × fator(fase) × multVida
ataque           = ataque(fase) × fator(fase) × multAtaque
andar            = andarBase × multAndar
ataquesPorSegundo = ataquesBase × multRitmo
alcance          = alcance do tipo (se maior que zero; senão o do monstro comum)
ouro e XP        = ouro(fase) e xp(fase) × multRecompensa
```
- Liberado = peso maior que zero e fase ≥ fase do tipo. Até a fase 4 só existe o comum; tanque entra na 5, rápido na 10 e atirador na 15. Da fase 15 em diante, 40% comuns e 20% de cada um dos outros. Cada tipo novo chega como um marco, no lugar de mudar o começo do jogo.
- Multiplicador zero ou negativo vale 1 (campo esquecido no asset não cria monstro de vida zero).
- Valores no `GameBalance`, campo `_enemyVariety` (lista na ordem do `EnemyKind`). Lista vazia = o comportamento antigo: o tipo é só visual, sorteado entre `KindCount`.

### Atirador
- Para a 4,5 unidades do herói (que alcança 5,5), então os dois trocam tiros de longe; o herói fica parado mirando o monstro mais próximo.
- Quando o ataque fica pronto, em vez de dano na hora ele **arremessa um projétil** (`EnemyShotSystem`, velocidade 9 unidades/s). O dano (com crítico e a defesa do herói) é sorteado no arremesso e entra **quando o projétil chega**, perseguindo o herói como as flechas perseguem os monstros.
- O projétil segue voando mesmo se o atirador morrer.
- Se o herói cair ou o jogador renascer, os projéteis no ar somem sem dano.
- Lentidão (Flecha de gelo) também atrasa os arremessos.
- Sem espaço para mais projéteis (32 no ar), o golpe entra na hora.

### Chefe
O chefe sorteia só a **aparência** entre os tipos de perto (nunca é atirador) e mantém a força de chefe, sem os multiplicadores do tipo: um chefe tanque ou rápido mudaria demais a dificuldade da fase (ver [chefes](chefes.md)).

### Morte
Depois do combate, no mesmo tick, cada inimigo com vida ≤ 0:
1. é removido;
2. dá o seu ouro à carteira e avisa a morte (`EnemyDied`, com ouro, XP e a posição do monstro, para a tela soltar o "+X XP");
3. dá o seu XP ao herói, que pode subir de nível (ver [progressão](progressao.md));
4. conta um abate para a fase.

### Valores iniciais (GameBalance)
| Campo | Valor |
|---|---|
| Intervalo de nascimento | 1,5 s |
| Máximo de vivos | 5 |
| Distância de nascimento (à frente) | 8,5 |
| Variação da distância | 0 a 2 |
| Tipos de monstro | 4, ver [Tipos de monstro](#tipos-de-monstro) (`KindCount` = 3 só vale com a lista de tipos vazia) |
| Crescimento da vida por fase | ×1,17 (era ×1,16 até as passivas; ver [decisão](../decisoes/2026-12-20-passivas-do-arqueiro.md)) |
| Crescimento do ataque por fase | ×1,10 |
| Ouro na fase 1 | 1 |
| Crescimento do ouro por fase | ×1,12 |
| XP na fase 1 | 2 |
| Crescimento do XP por fase | ×1,10 |
| Começo mais leve: fase em que acaba (`EarlyStagesEnd`) | 8 |
| Começo mais leve: queda na fase 1 (`EarlyStageWeakness`) | 40% |

Atributos base: ver tabela em [combate](combate.md).

## Onde está no código
- `Core/Enemies/EnemySpawnSystem.cs` — nascimento.
- `Core/Enemies/EnemyState.cs` e `Core/Enemies/EnemyBuffer.cs` — estado e armazenamento (array fixo, sem alocação).
- `Core/Formulas/EnemyScalingFormula.cs` — força, ouro e XP por fase.
- `Core/Enemies/EnemyKind.cs`, `Core/Config/EnemyVarietyConfig.cs`, `Core/Formulas/EnemyKindFormula.cs` — tipos de monstro, sorteio e multiplicadores; `EnemySpawnSystem.ApplyKind` aplica o tipo ao nascer.
- `Core/Combat/EnemyShotSystem.cs` + `EnemyShotState.cs` — projéteis dos atiradores (buffer `GameWorld.EnemyShots`, um `Common/FixedBuffer`); `CombatSystem.EnemiesAttack` decide entre golpe e arremesso.
- `Presentation/WorldPresenter.cs` (`RenderEnemyShots`) e `ArrowView.BindHostile` — o projétil é a flecha desenhada em roxo; `EnemyView.EnemyLook.Tint` pinta o Orc lançador; a quarta aparência é montada no `EditorTools/TestSceneBuilder`.
- `UI/Formatting/RulesText.cs` — seção "Monstros" da tela "Como jogar", gerada da lista de tipos.
- `Core/Combat/DeathSystem.cs` — morte e recompensa.
- `Presentation/EnemyView.cs`, `Presentation/EnemyViewPool.cs` — bonecos reaproveitados; a aparência de cada tipo (sprite, escala, altura de voo) fica no prefab `Enemy` (lista `_looks`).
- Ao morrer, o boneco encolhe e some (0,35 s) antes de voltar ao pool; os removidos sem morrer (derrota do herói) somem na hora.
- Testes: `Tests/EditMode/Enemies/` (inclui `EnemySpawnSystemTests`), `Tests/EditMode/Formulas/EnemyScalingFormulaTests.cs`.

## Casos especiais
- **Mudança de fase com inimigos vivos**: os que já estavam vivos continuam com a força da fase em que nasceram; só os novos nascem mais fortes.
- **Ordem no buffer**: remover um inimigo traz o último para o lugar dele, então a ordem não é preservada. Nada no jogo depende dessa ordem.
- **Mais tipos no Core do que na arte**: a Presentation usa `tipo % quantidadeDeAparências`, sem erro. A ordem das aparências no prefab segue o `EnemyKind`.
- **Nenhum tipo liberado na fase** (todos com peso zero ou fase maior): nasce o tipo 0.
- **Ganho offline**: usa o monstro "médio" da fase: vida e recompensa médias ponderadas pelos pesos dos tipos liberados (ver [ganho offline](ganho-offline.md)).
- **Save**: nada novo; monstros e projéteis em campo não vão para o save.
- **Ritmo**: com os tipos de monstro, o teste de ritmo chegava à fase 28 em 1 h e 88 em 24 h. Com as passivas e a vida crescendo ×1,17, chega à 27 em 1 h e 82 em 24 h, dentro dos limites (12–35 e 45–90).
