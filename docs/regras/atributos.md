# Atributos (pontos de habilidade)

## Objetivo
Dar ao jogador escolhas de como fortalecer o herói: a cada nível ele ganha pontos e decide onde colocá-los — Força, Vida, Defesa ou Velocidade de ataque. Outros atributos entram depois.

## Descrição

### Pontos
```
pontosGanhos(nível)  = pontosPorNível × (nível − 1)
pontosDisponíveis    = pontosGanhos − pontosGastos
```
- Cada "+" na aba gasta 1 ponto no atributo. Não há como tirar pontos (redistribuição fica para depois).
- Subir de nível (comprado com ouro) dá novos pontos na hora.

### Efeito de cada ponto
Aplicado sobre os atributos do nível (ver [progressão](progressao.md)):
```
ataque     += força      × ataquePorForça
vidaMáx    += vida       × vidaPorPonto
defesa     += defesa     × defesaPorPonto
ataques/s   = min(base × (1 + velocidade × fraçãoPorPonto), teto)
```
- A velocidade soma porcentagens do valor base (não juros compostos) e tem **teto**, para o combate e a animação continuarem fazendo sentido.
- Ponto em Vida também **cura** o tanto que a vida máxima aumentou (igual a subir de nível).
- A defesa reduz o dano pela fórmula de [combate](combate.md): com 100 de defesa o dano recebido cai pela metade.

### Valores iniciais (GameBalance)
| Campo | Valor |
|---|---|
| Pontos por nível | 3 |
| Ataque por ponto de Força | +1,5 |
| Vida máxima por ponto de Vida | +12 |
| Defesa por ponto de Defesa | +4 |
| Velocidade por ponto | +4% do valor base |
| Teto de ataques por segundo | 5 |

### Aba na tela
- Começa **fechada** na parte de baixo: mostra "Atributos", os pontos livres e o botão **Subir nível** com o custo.
- Tocar (ou clicar) no título abre a aba até **metade da tela**, com uma linha por atributo: nome, valor atual (ex.: "Ataque 22", "1.24 ataques/s"), pontos gastos ("+4") e o botão "+". O "+" fica desabilitado sem pontos.
- Ao abrir, a câmera do mundo sobe para o espaço que sobra: a aba **nunca cobre** o herói e os monstros (ver [tela e entrada](../plataformas/tela-e-entrada.md)).
- Funciona igual com toque e mouse (botões do uGUI).

## Onde está no código
- `Core/Attributes/HeroAttribute.cs` — a lista de atributos (a ordem é o índice no save: só acrescentar no fim).
- `Core/Attributes/AttributePoints.cs` — pontos gastos.
- `Core/Formulas/AttributeFormula.cs` — pontos por nível e efeito de cada ponto.
- `Core/Config/AttributeConfig.cs` — balanceamento (preenchido pelo `GameBalance`).
- `Core/Hero/HeroProgression.cs` — `AvailableAttributePoints`, `TrySpendAttributePoint`, recálculo dos atributos.
- `Core/Simulation/GameSimulation.cs` — `TrySpendAttributePoint` (ação do jogador) e save (`GameSnapshot.AttributePoints`).
- `UI/AttributePanel.cs` — a aba; `UI/ViewportInsetProbe.cs` — mede a altura da aba para a câmera.
- Testes: `Tests/EditMode/Formulas/AttributeFormulaTests.cs`, `Tests/EditMode/Hero/HeroAttributesTests.cs`.

## Casos especiais
- **Save antigo (versão 1)**: não tem pontos; carrega com zero pontos gastos e todos os pontos do nível livres.
- **Save com mais pontos gastos do que o nível dá** (balanceamento mudou): todos os pontos são devolvidos para redistribuir.
- **Valores negativos no save**: viram zero.
- **Atributo novo**: acrescentar no fim do enum, aumentar `HeroAttributes.Count`, tratar no `AttributeFormula.Apply`, criar a linha na aba (`TestSceneBuilder`) e o texto no `AttributePanel.WriteValue`. Saves antigos carregam o novo atributo com zero.
