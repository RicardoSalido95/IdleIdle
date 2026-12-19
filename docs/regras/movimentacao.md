# Movimentação

## Objetivo
Definir como o herói e os inimigos se deslocam pelo mundo.

## Descrição
- O mundo é um plano 2D (X, Y), em unidades do mundo do Unity.
- O **herói** anda em linha reta até o **inimigo vivo mais próximo** e para quando chega ao próprio alcance de ataque (`AttackRange`). Sem inimigos, fica parado.
- Cada **inimigo** anda em linha reta até o herói e para ao chegar ao seu alcance.
- Em cada tick, um personagem anda no máximo `velocidade × duraçãoDoTick` e **nunca passa do ponto** de parada.
- Ordem dentro do tick: primeiro o herói, depois os inimigos.

```
paraOAlvo = alvo − posição
restante  = |paraOAlvo| − distânciaDeParada
passo     = min(velocidade × dt, restante)          (se restante ≤ 0, não anda)
posição   = posição + paraOAlvo / |paraOAlvo| × passo
```

### Suavidade na tela
No começo de cada tick a posição atual é copiada para `PreviousPosition`. A Presentation desenha:
```
posiçãoNaTela = anterior + (atual − anterior) × alpha
```
onde `alpha` (0 a 1) é quanto do próximo tick já passou. Ver [tick da simulação](../fluxos/tick-da-simulacao.md).

### Valores iniciais (GameBalance)
| | Velocidade | Alcance (distância de parada) |
|---|---|---|
| Herói | 2,5 | 1,5 |
| Inimigo | 1,5 | 1 |

## Onde está no código
- `Core/Movement/MovementSystem.cs` — movimento e `MoveTowards`.
- `Core/Enemies/EnemyQueries.cs` — busca do inimigo vivo mais próximo.
- `Presentation/WorldPresenter.cs` e `Presentation/VectorConversions.cs` — interpolação na tela.
- Testes: `Tests/EditMode/Movement/`.

## Casos especiais
- **Inimigos se sobrepõem**: não há colisão entre inimigos; vários podem parar no mesmo ponto. Uma regra de separação, se necessária, entra no `MovementSystem`.
- **Herói morto**: não anda.
- **Inimigo morto**: não anda (é removido no fim do mesmo tick).
