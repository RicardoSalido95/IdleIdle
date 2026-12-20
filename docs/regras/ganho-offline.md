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
O tempo vira ouro e XP estimando quantos inimigos da fase atual o herói teria derrotado:

```
tempoEfetivo = min(tempoFora, horasMáximas × 3600)
dpsHerói     = dano médio por segundo do herói contra o inimigo da fase atual (ver combate; já inclui o bônus permanente)
vidaMédia    = vidaDoInimigoDaFase × multVidaMédio      (média dos tipos de monstro liberados)
abates       = piso(tempoEfetivo × dpsHerói / vidaMédia)
ouro         = abates × ouroDoInimigoDaFase × multRecompensaMédio × bônusPermanente × multiplicadorGanância × eficiência
xp           = abates × xpDoInimigoDaFase × multRecompensaMédio × eficiência
```

- `multVidaMédio` e `multRecompensaMédio` são as médias dos [tipos de monstro](inimigos.md#tipos-de-monstro) liberados na fase, ponderadas pelo peso de cada um no sorteio (`EnemyKindFormula.AverageMultipliers`). Sem tipos, as duas valem 1. Os projéteis dos atiradores entram no "dano recebido" que a estimativa já ignora.
- A estimativa ignora o tempo andando e o dano recebido, por isso é otimista; a **eficiência** (menor que 1) compensa.
- Ouro e XP são ganhos offline: o XP pode subir o herói de nível. A fase não muda e o chefe não é simulado.
- Os abates entram no contador de monstros das [conquistas](conquistas.md).
- O bônus permanente vem do [Renascer](renascer.md) e das conquistas. A [Ganância](atributos.md) multiplica o ouro offline do mesmo jeito que o ouro jogando.
- Depois de creditar, o jogo **salva na hora**, para o mesmo tempo não ser pago duas vezes.

### Tela "Bem-vindo de volta"
Depois de creditar, se o tempo fora passou de 1 minuto e houve ganho, abre a janela **Bem-vindo de volta!** com:
- quanto tempo o jogador ficou fora (e o aviso "contam até 8 horas" se passou do limite);
- quantos monstros o herói derrotou;
- o ouro e o XP ganhos, e quantos níveis subiu.

O ganho já foi creditado antes da janela abrir: **Coletar** só fecha, então fechar o jogo com ela aberta não perde nada. Ao abrir o jogo, a janela espera as telas ficarem prontas (o save é lido no `Awake`, a janela abre no `Start`). Voltas rápidas (menos de 1 minuto, campo `_minSecondsToShow` do `OfflinePanel`) não interrompem o jogador.

### Valores iniciais (GameBalance)
| Campo | Valor |
|---|---|
| Horas máximas | 8 |
| Eficiência | 0,5 |
| Buraco mínimo com o jogo aberto (`MinGapSeconds`) | 5 s |

## Onde está no código
- `Core/Formulas/OfflineFormula.cs` — a fórmula (`CalculateKills`, `CalculateReward`).
- `Core/Offline/OfflineProgressCalculator.cs` — junta herói, fase, bônus e config e chama a fórmula. Tipos de monstro: `Tests/EditMode/Offline/OfflineProgressCalculatorTests.cs`.
- `Core/Offline/OfflineReport.cs` — resumo para a tela.
- `Core/Offline/RealTimeGapDetector.cs` — detecta o buraco de tempo com o jogo aberto.
- `Core/Simulation/GameSimulation.ApplyOfflineProgress` — credita ouro e XP, soma os abates e devolve o `OfflineReport`.
- `App/GameBootstrap.cs` — mede o tempo ao abrir (`DateTime.UtcNow` − hora do save), consulta o detector a cada frame e salva depois de pagar. Passa o resumo para o `OfflinePanel`.
- `UI/OfflinePanel.cs` + `UI/Formatting/ProgressText.BuildOfflineReport` — a janela.
- Fluxo em [inicialização e save](../fluxos/inicializacao-e-save.md).
- Testes: `Tests/EditMode/Formulas/OfflineFormulaTests.cs`, `Tests/EditMode/Offline/RealTimeGapDetectorTests.cs`, `Tests/EditMode/Simulation/GameSimulationTests.cs` (ouro, XP, abates e limite).

## Casos especiais
- **Passivas do arqueiro** (Tiro múltiplo, Flecha perfurante, Ricochete) **não entram** no ganho offline: o cálculo usa o dano de uma flecha por ataque. Fica um pouco abaixo do que o herói faria jogando, nunca acima (ver [passivas](passivas.md)).
- **Relógio do aparelho voltou no tempo** (tempo fora negativo): ganho zero.
- **Relógio adiantado de propósito** (fácil no PC): limitado pelas horas máximas. Não há verificação de hora em servidor.
- **Buracos menores que 5 s** (travadinhas): ignorados; perde-se no máximo esse tempo de simulação.
- **No editor**, pausar o Play ou parar num breakpoint por mais de 5 s também conta como buraco e dá ouro. Só acontece em desenvolvimento.
- **Herói sem dano** (dps zero): ganho zero.
- **Primeira vez que abre o jogo** (sem save): não há ganho offline.
- **Em treino** (o chefe venceu): o offline usa os monstros comuns da fase, igual ao treino com o jogo aberto.
