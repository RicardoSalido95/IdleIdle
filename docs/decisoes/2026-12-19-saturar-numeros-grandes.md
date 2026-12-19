# Saturar números grandes em vez de deixar virar infinito

**Data:** 2026-12-19

## Contexto
Os testes de estresse (`Tests/EditMode/Stress`) simularam fases, ouro e XP gigantes e acharam estes problemas:
- Na fase 612 a vida do monstro (`float`) virava infinito. Ele nunca morria e o jogo travava na fase.
- Ouro infinito fazia o "Máx" comprar 2 147 483 646 pontos, e o ouro virava NaN (infinito − infinito).
- XP no maior `double` virava NaN ao subir de nível, e a barra de XP também.
- Com dano gigante, o "dano a caminho" das flechas podia virar NaN, e o monstro deixava de ser alvo.
- Pontos de atributo, nível e fase podiam estourar o `int` com preço fixo ou valores extremos.
- O formatador mostrava 10^28 como `10.00ae` (7 caracteres) por erro de arredondamento.

Nas sessões longas o desempenho ficou estável: 7 dias de jogo simulados, custo por tick igual do começo
ao fim, nenhuma alocação. O problema era só de valores, não de velocidade.

## Decisão
1. Toda conta que cresce sem fim **satura** no maior valor finito do tipo (`Core/Common/SaturatingMath`). NaN vira zero.
2. Os valores inteiros ganham **teto explícito**: `AttributePoints.MaxPerAttribute`, `HeroLevelFormula.MaxLevel` e a fase que não passa do maior `int`.
3. Os tipos continuam como estão (`float` no combate, `double` na economia). Trocar por `double` ou por um tipo próprio de número grande fica para quando o design pedir fases além da 612.

## Motivo
- Infinito contamina tudo (infinito − infinito = NaN, e NaN falha em toda comparação). Um valor saturado continua comparável, e o jogo segue jogável.
- Saturar custa só comparações, sem alocação: pode rodar dentro do tick.
- Trocar os tipos agora seria uma mudança grande (Core, Presentation, UI, save e assets) para um limite que o balanceamento atual nem alcança: um herói forte chegou à fase 47 em 7 dias simulados.

## Consequências
- Passando da fase 612 (hoje 574, com a vida do monstro crescendo ×1,16), todo monstro tem a mesma vida (o maior `float`). O jogo não trava, mas não dá mais para avançar. Isso fica documentado em `docs/regras/numeros-grandes.md`.
- Saves corrompidos com ouro infinito ou NaN carregam como o máximo ou zero.
- Os testes de estresse ficam no projeto (categoria Stress) e protegem contra regressões de alocação e de números inválidos.
