# Números na tela

## Objetivo
Mostrar valores grandes (ouro, custos) de forma curta e legível, sem gerar lixo de memória a cada atualização.

## Descrição
- Abaixo de 1000: o número inteiro, sem casas decimais (`999.9` → `999`).
- A partir de 1000: **3 algarismos significativos** + sufixo.
  - `1.23K`, `12.3K`, `123K`
- Sufixos: `K` (mil), `M` (milhão), `B` (bilhão), `T` (trilhão), depois pares de letras: `aa`, `ab`, …, `az`, `ba`, …
- Os valores são **truncados**, nunca arredondados para cima: o jogador nunca vê mais ouro do que tem (`999 999` → `999K`, não `1.00M`).
- Separador decimal: ponto.
- Números negativos ganham `-` na frente.

| Valor | Na tela |
|---|---|
| 1 050 | 1.05K |
| 2 500 000 000 | 2.50B |
| 10^15 | 1.00aa |
| 10^18 | 1.00ab |

## Onde está no código
- `UI/Formatting/NumberFormatter.cs` — escreve direto num `StringBuilder` reaproveitado, sem criar strings.
- `UI/HudPresenter.cs` — usa o formatador e atualiza o texto só quando o valor muda.
- Testes: `Tests/EditMode/UI/NumberFormatterTests.cs`.

## Casos especiais
- `NaN` ou infinito aparecem como `-` (não devem acontecer; indicam erro de balanceamento).
- Quando o ouro passar do limite de precisão do `double` (~10^15 com precisão de unidades), será preciso um tipo próprio de número grande. O formatador já suporta sufixos até ~10^2000.
