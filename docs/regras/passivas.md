# Passivas do arqueiro

## Objetivo
Dar ao arqueiro poder novo no meio da jornada, que muda como o combate fica na tela: flechas extras, flechas que atravessam e flechas que quicam. Elas dão sentido aos grupos de monstros e aos tipos novos (o tanque à frente protege os de trás; a Flecha perfurante e o Ricochete resolvem isso).

## Descrição

São três passivas, compradas com **ouro** na aba de atributos, como os atributos. Diferente deles, cada uma **libera num nível do herói** e tem **teto de pontos**. Funcionam sozinhas em todo disparo, sem botão.

| Passiva | Libera no nível | Por ponto | Teto | Efeito quando dispara | Preço (1º ponto, crescimento) |
|---|---|---|---|---|---|
| **Tiro múltiplo** | 10 | +2,5% | 20 pontos = 50% | Uma segunda flecha no monstro mais perto (dentro do alcance), com **50%** do dano | 150, ×1,6 |
| **Flecha perfurante** | 20 | +2,5% | 20 pontos = 50% | A flecha atravessa e acerta o monstro **de trás** (até 3 unidades depois), com **60%** do dano. Uma vez por flecha | 400, ×1,6 |
| **Ricochete** | 30 | +2,5% | 20 pontos = 50% | A flecha quica para o monstro **mais perto** (até 3,5 unidades, para qualquer lado), com **50%** do dano. Até **2 quiques**, cada um com novo sorteio | 1 000, ×1,6 |

```
chance           = mín(1, pontos × chancePorPonto)
dispara          = sorteio(0 a 1) < chance
dano da extra    = dano da flecha original × fatorDeDano      (fator ≤ 0 conta como 1)
pode comprar     = nível ≥ nívelQueLibera  e  pontos < teto
preço            = mesma fórmula dos atributos (ver atributos.md)
```

### Ordem dentro de um disparo
1. O herói dispara a flecha normal (dano com crítico já sorteado).
2. **Tiro múltiplo**: sorteia a chance. Se disparou, a segunda flecha vai no monstro em que vale atirar mais perto do herói, fora o alvo, dentro do alcance. Sem outro monstro, vai no mesmo alvo, se ele ainda não estiver condenado pelas flechas no ar. Ela usa o mesmo crítico da flecha normal.
3. Quando uma flecha acerta: primeiro tenta **atravessar** (se ainda não atravessou e há monstro mais à direita até 3 unidades). Se não atravessou, tenta **quicar** (se ainda tem quiques). A flecha desviada sai do ponto do acerto com parte do dano e reserva esse dano no novo alvo. Assim o herói não gasta flecha num monstro que já vai morrer.
4. Flechas de **fogo e gelo** só aplicam o efeito no primeiro acerto. Ao atravessar ou quicar, a explosão aparece ali e a flecha segue comum; senão uma flecha de fogo quicando queimaria o grupo inteiro.

Os danos se multiplicam: uma flecha do Tiro múltiplo (50%) que atravessa (60%) acerta o de trás com 30% do dano original.

### Na tela
- Aba de atributos, depois da Ganância: "Tiro múltiplo / 2ª flecha 12,5%", "Flecha perfurante / Atravessa 25%", "Ricochete / Quica 50%".
- Antes do nível: "Libera no nível 20", com o botão desligado. No teto, o botão mostra **Máx** e nenhum preço.
- A flecha que atravessou ou quicou sai da altura do corpo do monstro, não da mão do herói.
- A tela "Como jogar" tem a seção **Passivas** com os números do balanceamento.

### Balanceamento e ritmo
As passivas aumentam bastante o dano contra grupos. Para o ritmo combinado continuar valendo, a vida dos monstros passou a crescer **×1,17 por fase** (era ×1,16). No teste de ritmo, o bot compra o ponto mais barato de tudo, passivas incluídas:

| | Antes das passivas | Com as passivas e vida ×1,17 |
|---|---|---|
| Fase em 1 min | 3 | 3 |
| Fase em 1 h | 28 | 27 |
| Fase em 24 h | 88 | 82 |
| Nível do herói (1 min / 1 h / 24 h) | — | 5 / 25 / 62 |
| Pontos nas passivas em 24 h | — | 20 / 20 / 19 |

A folga até o teto de 90 fica para os próximos recursos (talentos, equipamentos).

## Onde está no código
- `Core/Attributes/HeroAttribute.cs`: `MultiShot`, `Piercing` e `Ricochet` (índices 8, 9 e 10 no array de pontos e no save).
- `Core/Config/PassiveConfig.cs`: `PassiveSkillConfig` (nível, teto, chance, fator de dano, preço) e `PassiveConfig` (as três, alcance da perfurante, raio e máximo de quiques).
- `Core/Formulas/PassiveFormula.cs`: chance, liberação, pontos que faltam, dano e sorteio.
- `Core/Hero/HeroProgression.cs`: preço das passivas, trava por nível e teto (`IsUnlocked`, `UnlockLevel`, `IsMaxed`).
- `Core/Combat/CombatSystem.cs`: Tiro múltiplo (`TryMultiShot`).
- `Core/Combat/ProjectileSystem.cs`: Flecha perfurante e Ricochete (`TryRedirect`, `Redirect`). Evento `ProjectileRedirected`.
- `Core/Enemies/EnemyQueries.cs`: `FindNearestTargetableExcept` (segundo alvo) e `FindNearestAliveNear` (monstro de trás ou mais perto).
- `Data/GameBalance.cs` (`_passives`) e `Data/GameBalance.asset`: valores.
- `UI/AttributePanel.cs`: linhas das passivas. `UI/Formatting/RulesText.cs`: seção "Passivas".
- `Presentation/WorldPresenter.cs` e `ArrowView.cs`: saída da flecha desviada, explosão de fogo e gelo no primeiro acerto.
- `EditorTools/TestSceneBuilder.cs`: as três linhas na aba.
- Testes: `Tests/EditMode/Formulas/PassiveFormulaTests.cs`, `Tests/EditMode/Passives/PassiveCombatTests.cs` e `PassivePurchaseTests.cs`, e a seção no `RulesTextTests`.

## Casos especiais
- **Save antigo** (8 atributos): carrega com as passivas em zero.
- **Save com mais pontos que o teto** (editado à mão): a chance para em 100% e não dá para comprar mais.
- **Sem passivas no balanceamento** (teto 0): as linhas não liberam nunca e a tela "Como jogar" não mostra a seção.
- **Renascer**: zera os pontos das passivas junto com os atributos.
- **Sorteio**: só acontece com pelo menos um ponto na passiva. Assim quem não tem a passiva mantém a mesma sequência de sorteios de antes (o jogo é determinístico pela semente).
- **Buffer de flechas cheio**: a flecha extra do Tiro múltiplo vira golpe instantâneo, como a normal.
- **Ganho offline**: as passivas não entram (ver [ganho offline](ganho-offline.md)).
- **Velocidade 2x/3x**: as passivas são regra do Core e seguem o tick, como o resto.
