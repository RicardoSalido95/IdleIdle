# Números grandes e testes de estresse

## Objetivo
Garantir que o jogo continue jogável e leve depois de muito tempo aberto e com números gigantes:
nada pode virar infinito ou NaN (valor inválido), estourar um `int`, travar o tick ou ficar mais
lento com o tempo.

## Descrição

### Tipos usados hoje
| Valor | Tipo | Maior valor | Onde |
|---|---|---|---|
| Ouro, recompensas, XP, preços | `double` | ~1,8 × 10^308 | `Wallet`, `EnemyState`, `HeroState.Experience` |
| Vida, ataque, dano, defesa | `float` | ~3,4 × 10^38 | `CombatStats`, `EnemyState.Health` |
| Fase, nível, pontos de atributo | `int` | 2 147 483 647 | `StageProgress`, `HeroState.Level`, `AttributePoints` |

### Saturação: o número para no máximo em vez de virar infinito
Toda conta que pode crescer sem fim passa por `SaturatingMath`. O resultado nunca passa do maior
valor finito do tipo, e NaN vira zero.

```
finito(x) = limitar(x, −máximo, +máximo)    (NaN → 0)
somar(a, b) = finito(a + b)
```

Saturar é melhor que deixar o infinito passar, porque **infinito − infinito = NaN**, e NaN quebra toda
comparação. Sem a saturação aconteceria isto:
- ouro NaN depois de gastar ouro infinito;
- monstro com vida infinita que nunca morre (o jogo trava na fase);
- monstro que ninguém mais mira, por causa de "dano a caminho" NaN.

| Onde satura | O quê |
|---|---|
| `EnemyScalingFormula.Scale` | vida, ataque, ouro e XP do monstro numa fase alta |
| `DamageFormula` | dano de um golpe e dano por segundo esperado |
| `ProjectileSystem` | dano reservado das flechas no ar (`IncomingDamage`, nunca negativo) |
| `Wallet` | ouro somado; ouro do save (infinito vira o máximo, NaN vira 0); preço infinito nunca é pagável |
| `HeroProgression.AddExperience` | XP acumulado; a barra para de encher quando o XP necessário vira infinito |
| `OfflineFormula` | ouro offline |

### Limites de `int`
- **Pontos por atributo**: no máximo `AttributePoints.MaxPerAttribute` (int máximo ÷ 11 atributos, contando as 3 passivas), para que a soma de todos também caiba num `int`. O "Máx" com ouro gigante compra até esse limite.
- **Nível**: para em `HeroLevelFormula.MaxLevel`. Na prática o XP necessário vira infinito bem antes.
- **Fase**: na última fase possível (int máximo) os abates continuam contando, mas a fase não avança.

### Onde o balanceamento atual chega ao limite
Valores do `GameBalance` de hoje:

| Valor | Satura em |
|---|---|
| Vida do monstro (float, ×1,17 por fase) | fase 543 |
| Ataque do monstro (float, ×1,1 por fase) | fase 918 |
| Ouro por monstro (double, ×1,12 por fase) | fase 6 264 |
| XP por monstro (double, ×1,1 por fase) | fase 7 441 |
| XP para subir de nível (double, ×1,25 por nível) | nível 3 172 (o nível para aqui) |
| Preço de um ponto de Força (double, ×1,13) | ponto 5 789 |
| Ataque do herói (float, ×1,07 por ponto de Força) | ponto 1 277 |

A partir da fase 543 todo monstro tem a mesma vida, o maior float. O jogo continua rodando, mas não
é mais possível passar de fase. Para ir além disso, a vida e o ataque precisam virar `double` (o que
leva o limite para a fase ~5 000) ou um tipo próprio de número grande (mantissa + expoente, sem
limite prático). Fica para quando o design pedir fases tão altas.

Hoje esse limite está longe: com o ritmo lento escolhido, um jogador ativo chega por volta da fase 64
em 24 h e 77 em 72 h (ver [progressão](progressao.md#ritmo-esperado)).

### Resultados medidos (19/12/2026, antes do rebalanceamento; o custo por tick não depende dos valores)
PC de desenvolvimento, .NET, Core em Debug, uma simulação sem tela:

| Cenário | Ticks | Custo por tick | Memória alocada | Coletas de lixo |
|---|---|---|---|---|
| Jogo novo, 24 h | 2,6 milhões | 0,75 µs, igual do começo ao fim | 0 | 0 |
| Herói forte, 7 dias | 18,1 milhões | 0,89 µs, igual do começo ao fim | 0 | 0 |
| Fase 550, 6 h | 648 mil | 0,42 µs | 0 | 0 |

A 30 ticks por segundo, a simulação gasta ~27 µs por segundo de jogo, menos de 0,003% de um núcleo.
**Não há perda de desempenho com o tempo**: o custo é o mesmo no fim de uma semana e no primeiro
minuto. Isso porque tudo fica em arrays de tamanho fixo e o tick não aloca memória. No celular o
número absoluto é maior (CPU mais fraca, IL2CPP), mas a tendência é a mesma.

Esses números medem só a simulação (Core). Tela, animação, partículas e UI ficam de fora e devem ser
medidos com o Profiler do Unity no aparelho.

## Onde está no código
- `Core/Common/SaturatingMath.cs`: `Finite` e `Add`, para `float` e `double`.
- `Core/Economy/Wallet.cs`, `Core/Hero/HeroProgression.cs`, `Core/Attributes/AttributePoints.cs` (`MaxPerAttribute`, `RemainingCapacity`), `Core/Formulas/HeroLevelFormula.cs` (`MaxLevel`), `Core/Progression/StageProgress.cs`.
- `Core/Formulas/EnemyScalingFormula.cs`, `DamageFormula.cs`, `OfflineFormula.cs`, `Core/Combat/ProjectileSystem.cs`.
- Testes de estresse em `Tests/EditMode/Stress/`, todos na categoria **Stress**:
  - `StressConfigs.cs`: o balanceamento do jogo copiado do `GameBalance.asset`, mais ajudas para rodar horas de jogo.
  - `LongSessionStressTests.cs`: 1 h sem nenhuma alocação por tick; 12 h sem o tick ficar mais lento; 12 h com o estado sempre válido (ouro, XP, vida, posição perto da origem, buffers no limite); 12 h apertando "Máx" a cada minuto.
  - `GiantNumberStressTests.cs`: fases 612 até int máximo, ouro e XP máximos e infinitos, "Máx" com ouro máximo (preço real e preço fixo), save com valores inválidos, offline de 10 anos, dano gigante, formatador de 10^0 a 10^308.

## Casos especiais
- **Save com ouro infinito ou NaN** (arquivo corrompido ou editado): carrega como o máximo ou zero.
- **Save com pontos acima do limite**: viram `MaxPerAttribute`.
- **Medir alocação**: o teste usa `GC.GetAllocatedBytesForCurrentThread`. Se ele falhar depois de uma mudança, alguma coisa no tick passou a criar objetos (closure, `new`, LINQ, boxing).
- **Tempo do teste de tendência**: compara o começo com o fim, com folga de 3×, para não falhar em máquina lenta ou ocupada. Ele detecta o tick ficando mais lento com o tempo, não mede velocidade absoluta.
- Os testes de estresse levam alguns segundos. No Test Runner dá para rodar sem eles filtrando a categoria Stress.
