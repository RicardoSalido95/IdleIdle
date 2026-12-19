# Atributos (comprados com ouro)

## Objetivo
Dar ao jogador escolhas de como fortalecer o herói: ele gasta o ouro dos abates em Força, Vida, Defesa ou Velocidade de ataque. Não há limite pelo nível: o limite é o ouro. Outros atributos entram depois.

## Descrição

### Preço em ouro
Cada atributo tem o **seu próprio preço**, que sobe a cada ponto comprado nele. Comprar Força não encarece Vida.
```
preço(n)         = preçoBase × crescimento^n          (n = pontos que o atributo já tem)
preço de k pontos = preço(n) × (crescimento^k − 1) / (crescimento − 1)
máximo que dá     = piso(log(1 + ouro × (crescimento − 1) / preço(n)) / log(crescimento))
```
- Com crescimento 1 o preço é fixo: `preço de k pontos = preço × k`.
- O "máximo que dá" é conferido com a soma e ajustado em ±1, porque o logaritmo em ponto flutuante pode errar na borda (ouro exatamente igual ao preço).
- Não há como devolver pontos (redistribuição fica para depois).
- Cada atributo guarda no máximo `AttributePoints.MaxPerAttribute` pontos (o maior `int` dividido por 4), para a soma de todos caber num `int`. O "Máx" com ouro gigante, ou com preço fixo, para aí. Ver [números grandes](numeros-grandes.md).

### Quantidade por toque (+1, +10, +100, Máx)
O jogador escolhe quantos pontos cada botão compra. A compra nunca passa do que o ouro paga:
```
comprados = limitar(pedido, 0, máximoQueDá)
```
| Opção | Pedido | Exemplo: dá para pagar 37 |
|---|---|---|
| +1 | 1 | compra 1 |
| +10 | 10 | compra 10 |
| +100 | 100 | compra 37 |
| Máx | todos (`AttributeSpendAmounts.All`) | compra 37 |

- Pedir mais do que dá para pagar **compra o que dá**: com ouro para 3, o +10 compra 3. Assim nenhum botão trava enquanto der para pagar um ponto.
- O lote inteiro é uma ação só: um pagamento, um recálculo dos atributos e um evento `AttributesChanged`.
- A escolha começa em **+1** a cada vez que o jogo abre (não vai para o save).

### Efeito de cada ponto
Aplicado sobre os atributos iniciais do herói; depois entra o bônus do nível (ver [progressão](progressao.md)):
```
ataque     = ataqueBase × (1 + crescimentoPorForça)^força
vidaMáx    = vidaBase   × (1 + crescimentoPorVida)^vida
defesa    += defesa     × defesaPorPonto
ataques/s  = min(base × (1 + velocidade × fraçãoPorPonto), teto)
```
- **Força e Vida multiplicam** (juros compostos): cada ponto de Força dá +7% sobre o ataque que o herói já tem. Os monstros crescem multiplicando a cada fase, e só um herói que também multiplica consegue acompanhar. Com soma fixa por ponto o herói ficava para trás para sempre (ver [decisão](../decisoes/2026-12-19-pontos-multiplicam.md)).
- Exemplo com +7%: 10 pontos de Força = ataque × 1,97; 50 pontos = × 29; 100 pontos = × 868.
- Com muitos pontos o resultado passaria do maior `float` e satura nele (~1 277 pontos de Força com +7%). Ver [números grandes](numeros-grandes.md).
- **Defesa soma**: a redução de dano já tem teto natural (nunca chega a 100%).
- A velocidade soma porcentagens do valor base (não juros compostos) e tem **teto**, para o combate e a animação continuarem fazendo sentido.
- Ponto em Vida também **cura** o tanto que a vida máxima aumentou.
- A defesa reduz o dano pela fórmula de [combate](combate.md): com 100 de defesa o dano recebido cai pela metade.

### Valores iniciais (GameBalance)
| Campo | Valor |
|---|---|
| Ataque por ponto de Força | ×1,07 (+7% sobre o total) |
| Vida máxima por ponto de Vida | ×1,10 (+10% sobre o total) |
| Defesa por ponto de Defesa | +4 |
| Velocidade por ponto | +4% do valor base |
| Teto de ataques por segundo | 5 |

| Atributo | Preço do 1º ponto | Crescimento por ponto |
|---|---|---|
| Força | 10 | ×1,13 |
| Vida | 10 | ×1,13 |
| Defesa | 8 | ×1,14 |
| Velocidade de ataque | 12 | ×1,18 |

### Aba na tela
- Começa **fechada** na parte de baixo: mostra "Atributos" e o ouro disponível ("123 de ouro").
- Tocar (ou clicar) no cabeçalho abre a aba até **metade da tela**. No topo fica a linha **Quantidade** com os botões +1, +10, +100 e Máx (o escolhido fica dourado). Abaixo, uma linha por atributo: nome, valor atual (ex.: "Ataque 22", "1.24 ataques/s"), pontos comprados ("+4") e o botão verde de compra.
- O botão de compra mostra em duas linhas **quantos pontos** o toque compra agora ("+10", ou "+37" no Máx) e o **preço** em ouro. Sem ouro nem para um ponto, fica desabilitado e mostra o preço do pedido, para o jogador ver quanto falta.
- Os preços e botões atualizam quando o ouro muda, quando um ponto é comprado e ao trocar a quantidade.
- Ao abrir, a câmera do mundo sobe para o espaço que sobra: a aba **nunca cobre** o herói e os monstros (ver [tela e entrada](../plataformas/tela-e-entrada.md)).
- Funciona igual com toque e mouse (botões do uGUI).

## Onde está no código
- `Core/Attributes/HeroAttribute.cs` — a lista de atributos (a ordem é o índice no save: só acrescentar no fim).
- `Core/Attributes/AttributePoints.cs` — pontos comprados.
- `Core/Attributes/AttributeSpendAmounts.cs` — `All`, o pedido de "máximo possível".
- `Core/Formulas/AttributeFormula.cs` — efeito de cada ponto.
- `Core/Formulas/AttributeCostFormula.cs` — preço, preço do lote, máximo que dá e limite da compra.
- `Core/Config/AttributeConfig.cs` — balanceamento, com um `AttributeCostConfig` por atributo (preenchido pelo `GameBalance`).
- `Core/Hero/HeroProgression.cs` — `TryBuyAttributePoints`, `PurchaseCost`, `CanBuyAttribute`, recálculo dos atributos.
- `Core/Simulation/GameSimulation.cs` — `TryBuyAttributePoints` (ação do jogador) e save (`GameSnapshot.AttributePoints`).
- `UI/AttributePanel.cs` — a aba, a escolha de quantidade e os botões com preço; `UI/ViewportInsetProbe.cs` — mede a altura da aba para a câmera.
- `EditorTools/TestSceneBuilder.cs` — monta a aba; as opções de quantidade ficam em `AttributeAmounts`/`AttributeAmountLabels`.
- Testes: `Tests/EditMode/Formulas/AttributeFormulaTests.cs`, `Tests/EditMode/Hero/HeroAttributesTests.cs`.

## Casos especiais
- **Save antigo** (pontos ganhos por nível, antes da compra com ouro): os pontos continuam valendo; o jogador não perde o que já distribuiu. O próximo ponto custa conforme os pontos que o atributo já tem.
- **Save da versão 1** (sem pontos): carrega com zero pontos.
- **Valores negativos no save**: viram zero.
- **Ouro insuficiente**: nada muda, nenhum evento.
- **Preço gigante** (muitos pontos): o cálculo em `double` pode virar infinito; aí o máximo que dá é 0 e o botão fica desabilitado.
- **Atributo novo**: acrescentar no fim do enum, aumentar `HeroAttributes.Count`, criar o preço em `AttributeConfig` (e no `CostFor`), tratar no `AttributeFormula.Apply`, criar a linha na aba (`TestSceneBuilder`) e o texto no `AttributePanel.WriteValue`. Saves antigos carregam o novo atributo com zero.
