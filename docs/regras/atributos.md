# Atributos (comprados com ouro)

## Objetivo
Dar ao jogador escolhas de como fortalecer o herói: ele gasta o ouro dos abates em oito atributos: Força, Vida, Defesa, Velocidade de ataque, Precisão, Golpe fatal, Roubo de vida e Ganância. Não há limite pelo nível: o limite é o ouro. Na mesma aba ficam as três **passivas** do arqueiro (Tiro múltiplo, Flecha perfurante e Ricochete), que usam a mesma compra mas liberam por nível e têm teto de pontos; ver [passivas](passivas.md).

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
- Cada atributo guarda no máximo `AttributePoints.MaxPerAttribute` pontos (o maior `int` dividido pelo número de atributos, 11 contando as passivas), para a soma de todos caber num `int`. O "Máx" com ouro gigante, ou com preço fixo, para aí. Ver [números grandes](numeros-grandes.md).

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
chanceCrítico        = min(chanceBase + precisão × porPonto, teto)
multiplicadorCrítico = multiplicadorBase + golpeFatal × porPonto
rouboDeVida          = min(roubo × porPonto, teto)
multiplicadorOuro    = 1 + ganância × porPonto
```
- **Força e Vida multiplicam** (juros compostos): cada ponto de Força dá +7% sobre o ataque que o herói já tem. Os monstros crescem multiplicando a cada fase, e só um herói que também multiplica consegue acompanhar. Com soma fixa por ponto o herói ficava para trás para sempre (ver [decisão](../decisoes/2026-12-19-pontos-multiplicam.md)).
- Exemplo com +7%: 10 pontos de Força = ataque × 1,97; 50 pontos = × 29; 100 pontos = × 868.
- Com muitos pontos o resultado passaria do maior `float` e satura nele (~1 277 pontos de Força com +7%). Ver [números grandes](numeros-grandes.md).
- **Defesa soma**: a redução de dano já tem teto natural (nunca chega a 100%).
- A velocidade soma porcentagens do valor base (não juros compostos) e tem **teto**, para o combate e a animação continuarem fazendo sentido.
- Ponto em Vida também **cura** o tanto que a vida máxima aumentou.
- A defesa reduz o dano pela fórmula de [combate](combate.md): com 100 de defesa o dano recebido cai pela metade.
- **Precisão** soma chance de crítico à chance base do herói (5%), até o teto de 60%: o crítico precisa continuar sendo surpresa.
- **Golpe fatal** soma ao multiplicador do crítico (base ×2), sem teto. Combina com a Precisão: um não vale muito sem o outro.
- **Roubo de vida**: cada acerto do herói (flecha ou golpe instantâneo) cura `min(danoCausado × rouboDeVida, vidaMáx − vida)`. O dano causado não conta o excesso além da vida que o monstro tinha. Teto de 25%, senão o herói ficaria imortal. Herói caído não é curado por flecha que ainda estava no ar. A cura dispara o evento `HeroHealed`, e o HUD só reescreve a vida quando o número inteiro mostrado muda.
- **Ganância** multiplica o ouro de cada monstro (e chefe) junto com o bônus permanente de Almas e conquistas, **também no ganho offline**. Soma, não juros compostos: compete com a Força pelo mesmo ouro e não pode crescer mais rápido que ela. É o atributo mais caro.

### Valores iniciais (GameBalance)
| Campo | Valor |
|---|---|
| Ataque por ponto de Força | ×1,07 (+7% sobre o total) |
| Vida máxima por ponto de Vida | ×1,10 (+10% sobre o total) |
| Defesa por ponto de Defesa | +4 |
| Velocidade por ponto | +4% do valor base |
| Teto de ataques por segundo | 5 |
| Chance de crítico por ponto de Precisão | +0,5 ponto percentual (teto 60%) |
| Multiplicador do crítico por ponto de Golpe fatal | +0,1 (×2,0 → ×2,1…) |
| Roubo de vida por ponto | +0,4% do dano (teto 25%) |
| Ouro por ponto de Ganância | +5% |

| Atributo | Preço do 1º ponto | Crescimento por ponto |
|---|---|---|
| Força | 10 | ×1,13 |
| Vida | 10 | ×1,13 |
| Defesa | 8 | ×1,14 |
| Velocidade de ataque | 12 | ×1,18 |
| Precisão | 25 | ×1,20 |
| Golpe fatal | 25 | ×1,20 |
| Roubo de vida | 30 | ×1,20 |
| Ganância | 50 | ×1,25 |

Os preços dos quatro atributos novos foram medidos com o teste de ritmo (um robô que compra sempre o mais barato): com eles o herói chega à fase 22 em 1 hora e à 80 em 24 horas, dentro das faixas de 12–35 e 45–90. Mais baratos, a Ganância acelerava demais o longo prazo (fase 91 em 24 horas).

### Aba na tela
- Começa **fechada** na parte de baixo: mostra "Atributos" e o ouro disponível ("123 de ouro").
- Tocar (ou clicar) no cabeçalho abre a aba até **metade da tela**. No topo fica a linha **Quantidade** com os botões +1, +10, +100 e Máx (o escolhido fica dourado). Abaixo, uma linha por atributo: nome, valor atual (ex.: "Ataque 22", "1.24 ataques/s", "Crítico 5%", "Dano crítico x2.00", "Cura 0% do dano", "Ouro +0%")), pontos comprados ("+4") e o botão verde de compra.
- O botão de compra mostra em duas linhas **quantos pontos** o toque compra agora ("+10", ou "+37" no Máx) e o **preço** em ouro. Sem ouro nem para um ponto, fica desabilitado e mostra o preço do pedido, para o jogador ver quanto falta.
- As linhas ficam numa **área com rolagem** abaixo da linha Quantidade: oito linhas não cabem na metade da tela. Rola arrastando (dedo ou mouse) e com a roda do mouse no PC; os botões continuam respondendo ao toque, porque a rolagem só começa depois que o dedo se move.
- Os preços e botões atualizam quando o ouro muda, quando um ponto é comprado e ao trocar a quantidade.
- Ao abrir, a câmera do mundo sobe para o espaço que sobra: a aba **nunca cobre** o herói e os monstros (ver [tela e entrada](../plataformas/tela-e-entrada.md)).
- Funciona igual com toque e mouse (botões do uGUI).

## Onde está no código
- `Core/Attributes/HeroAttribute.cs` — a lista de atributos (a ordem é o índice no save: só acrescentar no fim).
- `Core/Attributes/AttributePoints.cs` — pontos comprados.
- `Core/Attributes/AttributeSpendAmounts.cs` — `All`, o pedido de "máximo possível".
- `Core/Formulas/AttributeFormula.cs` — efeito de cada ponto e `GoldMultiplier` (Ganância).
- `Core/Formulas/LifeStealFormula.cs` — cura de cada acerto; `Core/Combat/LifeStealRule.cs` — aplica a cura nos dois caminhos de dano (`ProjectileSystem` e `CombatSystem`) e dispara `GameEvents.HeroHealed`.
- `Core/Enemies/EnemySpawnSystem.cs` e `Core/Offline/OfflineProgressCalculator.cs` — aplicam a Ganância no ouro.
- `Core/Formulas/AttributeCostFormula.cs` — preço, preço do lote, máximo que dá e limite da compra.
- `Core/Config/AttributeConfig.cs` — balanceamento, com um `AttributeCostConfig` por atributo (preenchido pelo `GameBalance`).
- `Core/Hero/HeroProgression.cs` — `TryBuyAttributePoints`, `PurchaseCost`, `CanBuyAttribute`, recálculo dos atributos.
- `Core/Simulation/GameSimulation.cs` — `TryBuyAttributePoints` (ação do jogador) e save (`GameSnapshot.AttributePoints`).
- `UI/HudPresenter.cs` — atualiza a vida mostrada no `HeroHealed`.
- `UI/AttributePanel.cs` — a aba, a escolha de quantidade e os botões com preço; `UI/ViewportInsetProbe.cs` — mede a altura da aba para a câmera.
- `EditorTools/TestSceneBuilder.cs` — monta a aba; as opções de quantidade ficam em `AttributeAmounts`/`AttributeAmountLabels`.
- Testes: `Tests/EditMode/Formulas/AttributeFormulaTests.cs`, `Tests/EditMode/Hero/HeroAttributesTests.cs`, `Tests/EditMode/Formulas/LifeStealFormulaTests.cs`, `Tests/EditMode/Simulation/NewAttributesTests.cs`.

## Casos especiais
- **Save antigo** (pontos ganhos por nível, antes da compra com ouro): os pontos continuam valendo; o jogador não perde o que já distribuiu. O próximo ponto custa conforme os pontos que o atributo já tem.
- **Save da versão 1** (sem pontos): carrega com zero pontos.
- **Save de antes dos atributos novos** (4 valores): carrega com zero em Precisão, Golpe fatal, Roubo de vida e Ganância. O save não mudou de versão.
- **Roubo de vida com vida cheia**: não cura nem dispara evento.
- **Valores negativos no save**: viram zero.
- **Ouro insuficiente**: nada muda, nenhum evento.
- **Preço gigante** (muitos pontos): o cálculo em `double` pode virar infinito; aí o máximo que dá é 0 e o botão fica desabilitado.
- **Atributo novo**: acrescentar no fim do enum, aumentar `HeroAttributes.Count`, criar o preço em `AttributeConfig` (e no `CostFor`), os valores no `GameBalance` **e no asset `Data/GameBalance.asset`** (campo ausente no asset vem zerado: preço zero deixaria o atributo de graça), tratar no `AttributeFormula.Apply`, criar a linha na aba (`TestSceneBuilder`) e o texto no `AttributePanel.WriteValue`. Saves antigos carregam o novo atributo com zero.
