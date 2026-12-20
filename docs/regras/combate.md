# Combate

## Objetivo
Definir como herói e inimigos se atacam: quem é o alvo, quando o ataque acontece e quanto dano causa.

## Descrição

### Alvo
- O herói (arqueiro) mira o **inimigo mais próximo que ainda vale atirar**: vivo e com vida maior que o dano das flechas já no ar rumo a ele (`EnemyState.IsTargetable`). Escolhido de novo a cada tick.
- Os inimigos sempre miram o herói. Os de perto acertam na hora; os **atiradores** arremessam um projétil que tira vida ao chegar (ver [inimigos](inimigos.md#atirador)).

### Alcance
Só ataca quem estiver a uma distância menor ou igual ao seu `AttackRange` do alvo, mais uma folga de `0,01` (`CombatRules.RangeTolerance`) para compensar arredondamento de float.

### Recarga (cooldown)
- Cada personagem tem um intervalo entre ataques: `intervalo = 1 / ataquesPorSegundo`.
- A cada tick a recarga diminui pelo tempo do tick. Quando chega a zero ou menos e o alvo está ao alcance, o ataque acontece e a recarga soma um intervalo.
- Se o personagem estiver pronto mas sem alvo ao alcance, a recarga **para em zero**: não acumula golpes guardados.
- Se a velocidade de ataque for maior que a taxa de ticks, o personagem ataca **várias vezes no mesmo tick**, sem perder golpes.
- Inimigos nascem com a recarga cheia: o herói sempre tem a chance do primeiro golpe.
- Em cada tick o **herói ataca antes** dos inimigos.

### Flechas (projéteis)
O herói é um arqueiro: cada ataque dispara uma flecha (`HeroConfig.ProjectileSpeed` > 0).
1. No disparo, o dano (e o crítico) é sorteado e **reservado** no alvo (`IncomingDamage`); eventos `HeroAttacked` (animação) e `ProjectileFired` (desenho da flecha).
2. A cada tick a flecha voa em linha reta rumo à posição **atual** do alvo, a `ProjectileSpeed` unidades por segundo.
3. Ao chegar, o dano entra (`EnemyHit`, com a posição do alvo para o número de dano) e a reserva é desfeita; evento `ProjectileEnded` com `HitTarget = true`.
4. Se o alvo sumiu antes (o herói caiu e a fase recomeçou), a flecha termina no último ponto conhecido, sem acertar.

O dano entra na chegada (e não no disparo) para a vida do monstro cair no instante em que a flecha encosta nele na tela. A reserva evita flecha desperdiçada: o herói não atira em quem já vai morrer com as flechas a caminho.

Na tela a flecha sai da ponta do arco e faz um arco leve (`WorldPresenter`):
```
posição = lerp(saída, chegada, t) + cima × altura × 4t(1 − t)      t = progresso do voo no Core
altura  = distância × 0,06
```
O Core continua voando em linha reta; o arco é só desenho.

Com `ProjectileSpeed = 0` (ou buffer de flechas cheio, 64) o golpe é **instantâneo**, como num ataque corpo a corpo.

### Dano
```
mitigação = 100 / (100 + defesa)          (defesa negativa conta como 0)
dano      = ataque × mitigação × (crítico ? multiplicadorCrítico : 1)
```
- Com defesa 100 o dano cai pela metade; com 200, para um terço. Nunca chega a zero.
- **Crítico**: sorteia um número de 0 a 1; se for menor que `CritChance`, é crítico.
- Os atributos do herói já incluem os pontos distribuídos (ver [atributos](atributos.md)).

### Dano médio por segundo (estimativa)
Usado no ganho offline, não no combate em tempo real:
```
dps = ataque × mitigação × (1 + chanceCrítico × (multiplicadorCrítico − 1)) × ataquesPorSegundo
```
As habilidades não entram nessa estimativa.

### Habilidades
As [habilidades ativas](habilidades.md) mexem no combate: o **Foco do caçador** divide o intervalo entre disparos por `1 + bônus` e soma bônus à chance de crítico (`SkillSystem.HeroCritChance`); monstro **lento** (Flecha de gelo) anda e recarrega o ataque no ritmo do fator de lentidão; flechas de fogo e gelo levam o efeito no `ProjectileState.Effect` e o aplicam ao chegar.

### Valores iniciais (GameBalance)
| | Herói (nível 1) | Inimigo (fase 1) |
|---|---|---|
| Vida | 100 | 20 |
| Ataque | 10 | 2 |
| Ataques por segundo | 1 | 0,8 |
| Alcance | 5,5 | 2 |
| Defesa | 0 | 0 |
| Chance de crítico | 5% | 0% |
| Multiplicador de crítico | 2× | 1× |
| Velocidade da flecha | 16 | — |

## Onde está no código
- `Core/Combat/CombatSystem.cs` — recarga, alvo, alcance, disparo ou dano instantâneo.
- `Core/Combat/ProjectileSystem.cs`, `ProjectileState.cs`, `ProjectileBuffer.cs` — voo das flechas. Com as passivas, a flecha pode atravessar ou quicar em vez de terminar, e o disparo pode soltar uma segunda flecha (ver [passivas](passivas.md)).
- `Core/Combat/CombatRules.cs` — teste de alcance.
- `Core/Formulas/DamageFormula.cs` — fórmulas de dano, crítico e dps.
- `Core/Combat/DeathSystem.cs` — o que acontece depois que a vida chega a zero (ver [inimigos](inimigos.md) e [progressão](progressao.md)).
- `Presentation/WorldPresenter.cs` (`RenderArrows`), `ArrowView.cs`, `HeroView.cs` (recuo do disparo).
- Testes: `Tests/EditMode/Combat/`, `Tests/EditMode/Formulas/DamageFormulaTests.cs`.

## Casos especiais
- **Overkill**: com flechas, o herói não atira além do necessário (reserva de dano). No golpe instantâneo, o excesso é perdido.
- **Ataques por segundo = 0**: o intervalo é infinito; o personagem dá no máximo o primeiro golpe e nunca mais ataca. Evitar esse valor no balanceamento.
- **Herói morto**: inimigos param de atacar no mesmo tick em que a vida dele chega a zero; flechas no ar terminam sem acertar. Projéteis dos atiradores no ar somem sem dano.
- **Monstro anda enquanto a flecha voa**: a flecha persegue a posição atual, então sempre acerta quem continua vivo.
