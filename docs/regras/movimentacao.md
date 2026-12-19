# Movimentação

## Objetivo
Definir como o herói e os inimigos se deslocam pelo mundo.

## Descrição
- O mundo é uma **faixa horizontal** (eixo X, com o chão em Y = 0), mesmo com a tela do celular em retrato. Unidades do mundo do Unity.
- O **herói corre para a direita** (+X). Quando existe um monstro vivo, ele avança até esse monstro entrar no alcance do arco (`AttackRange`) e **para ali para atirar**. Sem monstros, segue correndo.
- Na tela o herói fica **parado** (a câmera o segue rigidamente em X) e é o **cenário que corre** (ver [cenário](cenario.md)).
- Cada **inimigo** anda em linha reta até o herói (para a esquerda, já que nasce à frente) e para ao chegar ao seu alcance.
- Em cada tick, um personagem anda no máximo `velocidade × duraçãoDoTick` e **nunca passa do ponto** de parada.
- Ordem dentro do tick: primeiro o herói, depois os inimigos.

```
sem monstro:  posição = posição + (1, 0) × velocidade × dt

com monstro:  paraOAlvo = alvo − posição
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

### Recentralização do mundo
O herói corre sem parar (com o PC aberto, por dias). Posições em `float` perdem precisão longe da origem — em X = 1.000.000 o menor passo já é ~0,06 unidade e o movimento tremeria. Por isso, quando o herói passa de `WorldRecenterSystem.RecenterDistance` (1000 unidades), **todos** (herói, monstros, flechas, inclusive posições anteriores) são deslocados para trás pela mesma distância, deixando o herói em X = 0. Nada muda na tela: o evento `WorldRecentered` avisa a Presentation, que desloca a câmera e o cenário junto.

### Valores iniciais (GameBalance)
| | Velocidade | Alcance (distância de parada) |
|---|---|---|
| Herói (arqueiro) | 2,5 | 5,5 |
| Inimigo | 1,6 | 2 |

## Onde está no código
- `Core/Movement/MovementSystem.cs` — movimento, `MoveTowards` e a direção `Forward`.
- `Core/Movement/WorldRecenterSystem.cs` — recentralização.
- `Core/Enemies/EnemyQueries.cs` — busca do inimigo vivo mais próximo.
- `Presentation/WorldPresenter.cs` e `Presentation/VectorConversions.cs` — interpolação na tela.
- `Presentation/SideScrollCamera.cs` — câmera que segue o herói.
- Testes: `Tests/EditMode/Movement/`.

## Casos especiais
- **Inimigos se sobrepõem**: não há colisão entre inimigos; vários podem parar no mesmo ponto. A variação de distância no nascimento (`SpawnSpread`) espalha a chegada. Uma regra de separação, se necessária, entra no `MovementSystem`.
- **Herói morto**: não anda (no mesmo tick a fase recomeça e ele volta com vida cheia, no mesmo lugar).
- **Inimigo morto**: não anda (é removido no fim do mesmo tick).
- **Monstro atrás do herói**: não acontece hoje (todos nascem à frente); se acontecer, o herói anda até ele do mesmo jeito.
