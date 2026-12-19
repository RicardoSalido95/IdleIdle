# Combate

## Objetivo
Definir como herói e inimigos se atacam: quem é o alvo, quando o ataque acontece e quanto dano causa.

## Descrição

### Alvo
- O herói sempre mira o **inimigo vivo mais próximo**, escolhido de novo a cada tick (se outro chegar mais perto, ele troca).
- Os inimigos sempre miram o herói.

### Alcance
Só ataca quem estiver a uma distância menor ou igual ao seu `AttackRange` do alvo, mais uma folga de `0,01` (`CombatRules.RangeTolerance`) para compensar arredondamento de float.

### Recarga (cooldown)
- Cada personagem tem um intervalo entre ataques: `intervalo = 1 / ataquesPorSegundo`.
- A cada tick a recarga diminui pelo tempo do tick. Quando chega a zero ou menos e o alvo está ao alcance, o ataque acontece e a recarga soma um intervalo.
- Se o personagem estiver pronto mas sem alvo ao alcance, a recarga **para em zero**: não acumula golpes guardados.
- Se a velocidade de ataque for maior que a taxa de ticks, o personagem ataca **várias vezes no mesmo tick**, sem perder golpes.
- Inimigos nascem com a recarga cheia: o herói sempre tem a chance do primeiro golpe.
- Em cada tick o **herói ataca antes** dos inimigos.

### Dano
```
mitigação = 100 / (100 + defesa)          (defesa negativa conta como 0)
dano      = ataque × mitigação × (crítico ? multiplicadorCrítico : 1)
```
- Com defesa 100 o dano cai pela metade; com 200, para um terço. Nunca chega a zero.
- **Crítico**: sorteia um número de 0 a 1; se for menor que `CritChance`, é crítico.

### Dano médio por segundo (estimativa)
Usado no ganho offline, não no combate em tempo real:
```
dps = ataque × mitigação × (1 + chanceCrítico × (multiplicadorCrítico − 1)) × ataquesPorSegundo
```

### Valores iniciais (GameBalance)
| | Herói (nível 1) | Inimigo (fase 1) |
|---|---|---|
| Vida | 100 | 30 |
| Ataque | 10 | 4 |
| Ataques por segundo | 1 | 0,8 |
| Alcance | 1,5 | 1 |
| Defesa | 0 | 0 |
| Chance de crítico | 5% | 0% |
| Multiplicador de crítico | 2× | 1× |

## Onde está no código
- `Core/Combat/CombatSystem.cs` — recarga, alvo, alcance, aplicação do dano.
- `Core/Combat/CombatRules.cs` — teste de alcance.
- `Core/Formulas/DamageFormula.cs` — fórmulas de dano, crítico e dps.
- `Core/Combat/DeathSystem.cs` — o que acontece depois que a vida chega a zero (ver [inimigos](inimigos.md) e [progressão](progressao.md)).
- Testes: `Tests/EditMode/Combat/`, `Tests/EditMode/Formulas/DamageFormulaTests.cs`.

## Casos especiais
- **Overkill**: se o golpe tira mais vida do que o inimigo tem, o excesso é perdido (não passa para outro inimigo).
- **Ataques por segundo = 0**: o intervalo é infinito; o personagem dá no máximo o primeiro golpe e nunca mais ataca. Evitar esse valor no balanceamento.
- **Herói morto**: inimigos param de atacar no mesmo tick em que a vida dele chega a zero.
