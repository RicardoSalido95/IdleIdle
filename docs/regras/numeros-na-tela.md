# Números na tela

## Objetivo
Mostrar valores grandes (ouro, custos) de forma curta e legível, sem gerar lixo de memória a cada atualização.

## Descrição
- Abaixo de 1000: o número inteiro, sem casas decimais (`999.9` → `999`).
- A partir de 1000: **3 algarismos significativos** + sufixo.
  - `1.23K`, `12.3K`, `123K`
- Sufixos: `K` (mil), `M` (milhão), `B` (bilhão), `T` (trilhão), depois pares de letras: `aa`, `ab`, …, `az`, `ba`, …
- Os valores são **truncados**, nunca arredondados para cima: o jogador nunca vê mais ouro do que tem (`999 999` → `999K`, não `1.00M`).
- Uma folga mínima (10^-9) corrige o erro de ponto flutuante da divisão: 10^28 dividido por 1000 nove vezes dá 9,99999…, que deve aparecer como `10.0ae` e não como `10.00ae`. A folga só pega erro de arredondamento, nunca valor real.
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
- `NaN` ou infinito aparecem como `-`. Não devem acontecer: o Core satura os valores (ver [números grandes](numeros-grandes.md)).
- O maior `double` (~1,8 × 10^308) aparece como `179dt`. Todas as potências de 10 até ele cabem em 6 caracteres (testado em `Tests/EditMode/Stress/GiantNumberStressTests.cs`).
- Acima de ~10^15 o `double` perde as unidades (só guarda ~15 algarismos), mas a tela mostra só 3, então isso não aparece. Um tipo próprio de número grande só será preciso se o jogo passar de 10^308.
