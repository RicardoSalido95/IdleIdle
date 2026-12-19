# Ganho offline

## Objetivo
Recompensar o jogador pelo tempo em que o jogo não estava sendo simulado — fechado, em segundo plano no celular ou com o PC suspenso —, como é esperado num jogo idle.

## Descrição

### Quando o tempo é pago
Há duas situações, e cada tempo é pago **uma vez só**:

| Situação | Tempo pago | Exemplos |
|---|---|---|
| **Ao abrir o jogo** com um save | agora − hora do save | jogo fechado; app morto pelo Android em segundo plano |
| **Com o jogo aberto**, um buraco de tempo real entre dois frames ≥ `MinGapSeconds` | o tamanho do buraco | celular voltou do segundo plano; PC acordou da suspensão/hibernação; travada longa |

O segundo caso existe porque o Unity limita o tempo de um frame (~0,33 s), então um buraco longo não vira ticks. É o mesmo mecanismo nas duas plataformas:
- **Celular**: o app é pausado em segundo plano; ao voltar, o primeiro frame percebe o buraco.
- **PC**: o jogo continua rodando sem foco ou minimizado (`runInBackground`), então só há buraco se o computador dormir.

### Fórmula
O tempo vira ouro estimando quantos inimigos da fase atual o herói teria derrotado:

```
tempoEfetivo = min(tempoFora, horasMáximas × 3600)
dpsHerói     = dano médio por segundo do herói contra o inimigo da fase atual (ver combate)
abates       = piso(tempoEfetivo × dpsHerói / vidaDoInimigoDaFase)
ouro         = abates × ouroDoInimigoDaFase × eficiência
```

- A estimativa ignora o tempo andando e o dano recebido, por isso é otimista; a **eficiência** (menor que 1) compensa.
- Só ouro é ganho offline: a fase e o nível não mudam.
- Depois de creditar, o jogo **salva na hora**, para o mesmo tempo não ser pago duas vezes.

### Valores iniciais (GameBalance)
| Campo | Valor |
|---|---|
| Horas máximas | 8 |
| Eficiência | 0,5 |
| Buraco mínimo com o jogo aberto (`MinGapSeconds`) | 5 s |

## Onde está no código
- `Core/Formulas/OfflineFormula.cs` — a fórmula.
- `Core/Offline/OfflineProgressCalculator.cs` — junta herói, fase e config e chama a fórmula.
- `Core/Offline/RealTimeGapDetector.cs` — detecta o buraco de tempo com o jogo aberto.
- `Core/Simulation/GameSimulation.ApplyOfflineProgress` — credita o ouro.
- `App/GameBootstrap.cs` — mede o tempo ao abrir (`DateTime.UtcNow` − hora do save), consulta o detector a cada frame e salva depois de pagar.
- Fluxo em [inicialização e save](../fluxos/inicializacao-e-save.md).
- Testes: `Tests/EditMode/Formulas/OfflineFormulaTests.cs`, `Tests/EditMode/Offline/RealTimeGapDetectorTests.cs`.

## Casos especiais
- **Relógio do aparelho voltou no tempo** (tempo fora negativo): ganho zero.
- **Relógio adiantado de propósito** (fácil no PC): limitado pelas horas máximas. Não há verificação de hora em servidor.
- **Buracos menores que 5 s** (travadinhas): ignorados; perde-se no máximo esse tempo de simulação.
- **No editor**, pausar o Play ou parar num breakpoint por mais de 5 s também conta como buraco e dá ouro. Só acontece em desenvolvimento.
- **Herói sem dano** (dps zero): ganho zero.
- **Primeira vez que abre o jogo** (sem save): não há ganho offline.
- A UI ainda não mostra um aviso "você ganhou X enquanto esteve fora"; o valor creditado é devolvido por `ApplyOfflineProgress` para essa tela futura.
