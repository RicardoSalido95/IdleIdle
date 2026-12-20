# Inimigos

## Objetivo
Definir como os inimigos nascem, quão fortes são em cada fase, quanto ouro e XP dão e o que acontece quando morrem.

## Descrição

### Nascimento
- A cada `SpawnIntervalSeconds` nasce um inimigo, desde que haja menos de `MaxAliveEnemies` vivos.
- Se estiver lotado, o próximo nasce assim que uma vaga abrir.
- Posição: **à frente do herói** (à direita, fora da tela), na linha do chão: `x = xHerói + SpawnDistance + sorteio(0, SpawnSpread)`, `y = 0`. A variação evita monstros empilhados.
- **Tipo**: cada inimigo recebe um tipo sorteado de 0 a `KindCount − 1` (`EnemyState.Kind`). Hoje o tipo só muda a aparência (3 monstros animados: Orc, Ogre e Goblin); os atributos são os mesmos.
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
| Tipos de monstro | 3 |
| Crescimento da vida por fase | ×1,16 |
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
- `Core/Combat/DeathSystem.cs` — morte e recompensa.
- `Presentation/EnemyView.cs`, `Presentation/EnemyViewPool.cs` — bonecos reaproveitados; a aparência de cada tipo (sprite, escala, altura de voo) fica no prefab `Enemy` (lista `_looks`).
- Ao morrer, o boneco encolhe e some (0,35 s) antes de voltar ao pool; os removidos sem morrer (derrota do herói) somem na hora.
- Testes: `Tests/EditMode/Enemies/` (inclui `EnemySpawnSystemTests`), `Tests/EditMode/Formulas/EnemyScalingFormulaTests.cs`.

## Casos especiais
- **Mudança de fase com inimigos vivos**: os que já estavam vivos continuam com a força da fase em que nasceram; só os novos nascem mais fortes.
- **Ordem no buffer**: remover um inimigo traz o último para o lugar dele, então a ordem não é preservada. Nada no jogo depende dessa ordem.
- **Tipos com atributos diferentes**: hoje o tipo é só visual. Para monstros com força própria, transformar `EnemyConfig` em uma lista no `GameBalance` (um por tipo) e o `EnemySpawnSystem` usar a do tipo sorteado.
- **Mais tipos no Core do que na arte**: a Presentation usa `tipo % quantidadeDeAparências`, sem erro.
