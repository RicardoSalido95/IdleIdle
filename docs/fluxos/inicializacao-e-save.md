# Inicialização, save e retorno offline

## Objetivo
Mostrar como o jogo começa, quando salva e como paga o tempo em que não foi simulado, no celular e no PC.

## Descrição

### Inicialização (`GameBootstrap`)
**Awake**
1. Converte o asset `GameBalance` em `GameConfig`.
2. Cria a `GameSimulation` (jogo novo: nível 1, fase 1, sem ouro), o `FixedTickRunner` e o `RealTimeGapDetector`.
3. Cria o armazenamento `JsonFileSaveStorage`.
4. Tenta carregar o save:
   - **Teste do zero pedido** (`TestLaunchOptions.StartFresh`): nem lê o save; começa jogo novo, sem ganho offline. O próximo save grava por cima do anterior. Ver "Começar do zero (testes)" abaixo.
   - **Existe**: restaura nível, XP, pontos de atributo, fase (com treino e maior fase), ouro, Almas, conquistas e estatísticas (`GameSimulation.Restore`) e paga o ganho offline de "agora − hora do save" (que salva em seguida). O relatório (`OfflineReport`) fica guardado para a tela **Bem-vindo de volta**.
   - **Não existe ou está ilegível**: começa jogo novo.

**Start**
5. Liga o `WorldPresenter`, o `HudPresenter`, a `AttributePanel`, a faixa da fase (`StageStatusBar`), as janelas de conquistas e de renascer e o aviso de conquista à simulação (eles mostram o estado atual e passam a escutar os eventos) e liga as medidas da UI (`ViewportInsetProbe` da barra do topo e da aba) à câmera do mundo. Se a carga gerou ganho offline de pelo menos 1 minuto, abre a tela **Bem-vindo de volta** (`OfflinePanel`) com ouro, XP, níveis e abates.

**Update (todo frame)**
6. Pergunta ao `RealTimeGapDetector` se houve um buraco de tempo real desde o frame anterior (≥ 5 s). Se houve, paga como ganho offline, salva e mostra a tela **Bem-vindo de volta** (se o buraco tiver pelo menos 1 minuto).
7. Roda os ticks, desenha e conta o autosave (ver [tick da simulação](tick-da-simulacao.md)).

### Quando salva
| Momento | Celular | PC | Por quê |
|---|---|---|---|
| App vai para segundo plano (`OnApplicationPause(true)`) | ✔ | — | No Android o sistema pode matar o app depois, sem aviso |
| Janela/app perde o foco (`OnApplicationFocus(false)`) | ✔ | ✔ | No PC o jogo não pausa; cobre fechar pelo Gerenciador de Tarefas ou desligar o PC |
| Saída normal (`OnApplicationQuit`) | às vezes | ✔ | Nem sempre é chamado no celular |
| Autosave (padrão 30 s) | ✔ | ✔ | Limita o que se perde num travamento |
| Logo depois de pagar ganho offline | ✔ | ✔ | Para o mesmo tempo não ser pago duas vezes |

### Voltar ao jogo
- **Celular** (volta do segundo plano): o primeiro `Update` percebe o buraco de tempo e paga o ganho offline.
- **PC**: o jogo continuou rodando sem foco, então não há nada a pagar; só se o PC tiver sido suspenso o buraco aparece e é pago do mesmo jeito.

```mermaid
flowchart TD
    A[Awake] --> B[GameBalance → GameConfig]
    B --> C[Cria GameSimulation, FixedTickRunner e RealTimeGapDetector]
    C --> T{Teste do zero pedido?}
    T -- Sim --> I
    T -- Não --> D{Existe save legível?}
    D -- Não --> I
    D -- Sim --> F[Restore: nível, fase, ouro, Almas, conquistas]
    F --> G[Ganho offline: agora − hora do save]
    G --> H[Salva]
    H --> I[Start: liga presenters, painéis e câmera]
    I --> W{Houve ganho offline na carga?}
    W -- Sim --> X[Tela Bem-vindo de volta]
    W -- Não --> J
    X --> J
    J[Update]
    J --> K{Buraco de tempo ≥ 5 s?}
    K -- Sim --> L[Ganho offline do buraco + salva + tela Bem-vindo de volta]
    K -- Não --> M[Ticks + render + autosave]
    L --> M
    M --> J
    J -. perde foco / vai para segundo plano / sai .-> S[Salva]
```

### Começar do zero (testes)
Para testar sempre a partir de um jogo novo, sem o último save:

| Onde | Como | Padrão |
|---|---|---|
| Editor (Play) | Menu **IdleIdle → Teste → Começar do zero ao dar Play** (com ✓ = ligado). Guardado no EditorPrefs desta máquina. | Ligado |
| PC (executável) | Abrir com o argumento `-fresh`: `IdleIdle.exe -fresh` | Desligado |
| Celular | Não existe: o jogo sempre carrega o save | — |

Sem o pedido, o jogo carrega o save normalmente; assim o jogador nunca perde progresso por acidente.

### O que é salvo (`SaveData`, JSON)
| Campo | Conteúdo |
|---|---|
| `Version` | Versão do formato (hoje 4) |
| `HeroLevel` | Nível do herói |
| `Stage` | Fase atual |
| `Gold` | Ouro |
| `AttributePoints` | Pontos comprados em cada atributo, na ordem de `HeroAttribute` (desde a versão 2) |
| `Experience` | XP acumulado dentro do nível atual (desde a versão 3) |
| `HighestStage`, `IsFarming` | Maior fase alcançada nesta jornada e se a fase está em treino (desde a versão 4) |
| `Souls`, `Rebirths` | Almas e quantas vezes renasceu (desde a versão 4) |
| `MonstersDefeated`, `BossesDefeated`, `HighestStageEver`, `HighestLevelEver` | Estatísticas de todas as jornadas, base das conquistas (desde a versão 4) |
| `Achievements` | Uma posição por conquista: concluída ou não (desde a versão 4) |
| `SkillsManual` | Habilidades no modo manual (botão Auto desligado). Campo novo sem mudar a versão: save antigo carrega `false`, ou seja, automático ([habilidades](../regras/habilidades.md)) |
| `GameSpeed` | Velocidade do jogo, 1 a 3. Campo novo sem mudar a versão: save antigo carrega 0, lido como 1x ([velocidade](../regras/velocidade-do-jogo.md)) |
| `SavedAtUtcTicks` | Data/hora UTC do save, base do ganho offline |

Arquivo: `save.json` em `Application.persistentDataPath` — no PC, `%USERPROFILE%\AppData\LocalLow\IdleIdle\IdleIdle\` (pronto para o Steam Auto-Cloud, ver [PC/Steam](../plataformas/pc-steam.md)).

## Onde está no código
- `App/GameBootstrap.cs` — todo o fluxo.
- `App/TestLaunchOptions.cs` — opção de teste "começar do zero"; `EditorTools/TestLaunchMenu.cs` — o menu do editor.
- `Core/Simulation/GameSnapshot.cs` — o que o Core entrega para salvar.
- `Core/Offline/OfflineReport.cs` — resumo do ganho offline; `UI/OfflinePanel.cs` — a tela Bem-vindo de volta.
- `Save/SaveData.cs`, `Save/SaveMapper.cs` — formato e conversão.
- `Save/ISaveStorage.cs`, `Save/JsonFileSaveStorage.cs` — gravação.
- Testes: `Tests/EditMode/Save/SaveMapperTests.cs`, `Tests/EditMode/Simulation/GameSimulationTests.cs`, `Tests/EditMode/Offline/RealTimeGapDetectorTests.cs`.

## Casos especiais
- **Escrita interrompida**: o save é escrito num arquivo `.tmp` e só então substitui o antigo. Se o app morrer entre apagar o antigo e renomear, a próxima carga lê o `.tmp`.
- **Save corrompido**: é ignorado com um aviso no log e o jogo começa do zero. (Futuro: manter uma cópia de segurança.)
- **Hora inválida no save**: é limitada à faixa válida de `DateTime`, sem erro.
- **Mudar o formato do save**: subir `SaveMapper.CurrentVersion` e tratar a versão antiga no `SaveMapper`.
- **Save da versão 1** (antes dos atributos): carrega com zero pontos.
- **Save das versões 1 e 2** (antes do XP): carrega com o nível que tinha e XP 0. Os pontos de atributo, que antes vinham do nível, continuam valendo (agora pontos novos se compram com ouro).
- **Save das versões 1 a 3** (antes de chefes, Renascer e conquistas): carrega sem Almas, sem conquistas e fora do treino; a maior fase vira a fase atual. As conquistas que o progresso já cumpre são concluídas na primeira checagem.
- **O que não é salvo**: inimigos vivos, flechas, vida atual e posição (o herói volta em X = 0; o cenário é infinito, então não faz diferença). Ao voltar, a fase recomeça com o herói de vida cheia.
