# Inimigos

## Objetivo
Definir como os inimigos nascem, quão fortes são em cada fase, quanto ouro dão e o que acontece quando morrem.

## Descrição

### Nascimento
- A cada `SpawnIntervalSeconds` nasce um inimigo, desde que haja menos de `MaxAliveEnemies` vivos.
- Se estiver lotado, o próximo nasce assim que uma vaga abrir.
- Posição: um ponto sorteado num círculo de raio `SpawnDistance` em volta do herói.
- Cada inimigo recebe um **Id único** (a Presentation usa o Id para achar o boneco certo).
- O inimigo nasce com os atributos e o ouro **da fase atual** e com a recarga de ataque cheia.

### Força por fase
Crescimento exponencial:
```
vida(fase)   = vidaBase   × crescimentoVida^(fase − 1)
ataque(fase) = ataqueBase × crescimentoAtaque^(fase − 1)
ouro(fase)   = ouroBase   × crescimentoOuro^(fase − 1)
```
Velocidade, alcance, defesa e crítico não mudam com a fase.

### Morte
Depois do combate, no mesmo tick, cada inimigo com vida ≤ 0:
1. é removido;
2. dá o seu ouro à carteira;
3. conta um abate para a fase (ver [progressão](progressao.md)).

### Valores iniciais (GameBalance)
| Campo | Valor |
|---|---|
| Intervalo de nascimento | 1,5 s |
| Máximo de vivos | 5 |
| Distância de nascimento | 6 |
| Crescimento da vida por fase | ×1,15 |
| Crescimento do ataque por fase | ×1,10 |
| Ouro na fase 1 | 2 |
| Crescimento do ouro por fase | ×1,12 |

Atributos base: ver tabela em [combate](combate.md).

## Onde está no código
- `Core/Enemies/EnemySpawnSystem.cs` — nascimento.
- `Core/Enemies/EnemyState.cs` e `Core/Enemies/EnemyBuffer.cs` — estado e armazenamento (array fixo, sem alocação).
- `Core/Formulas/EnemyScalingFormula.cs` — força e ouro por fase.
- `Core/Combat/DeathSystem.cs` — morte e recompensa.
- `Presentation/EnemyView.cs`, `Presentation/EnemyViewPool.cs` — bonecos reaproveitados.
- Testes: `Tests/EditMode/Enemies/`, `Tests/EditMode/Formulas/EnemyScalingFormulaTests.cs`.

## Casos especiais
- **Mudança de fase com inimigos vivos**: os que já estavam vivos continuam com a força da fase em que nasceram; só os novos nascem mais fortes.
- **Ordem no buffer**: remover um inimigo traz o último para o lugar dele, então a ordem não é preservada. Nada no jogo depende dessa ordem.
- **Um só tipo de inimigo**: hoje existe um único arquétipo. Para vários tipos, transformar `EnemyConfig` em uma lista no `GameBalance` e o `EnemySpawnSystem` escolhe qual nasce (por fase ou sorteio).
