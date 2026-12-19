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
   - **Existe**: restaura nível, pontos de atributo, fase e ouro (`GameSimulation.Restore`) e paga o ganho offline de "agora − hora do save" (que salva em seguida).
   - **Não existe ou está ilegível**: começa jogo novo.

**Start**
5. Liga o `WorldPresenter`, o `HudPresenter` e a `AttributePanel` à simulação (eles mostram o estado atual e passam a escutar os eventos) e liga as medidas da UI (`ViewportInsetProbe` da barra do topo e da aba) à câmera do mundo.

**Update (todo frame)**
6. Pergunta ao `RealTimeGapDetector` se houve um buraco de tempo real desde o frame anterior (≥ 5 s). Se houve, paga como ganho offline e salva.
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
    C --> D{Existe save legível?}
    D -- Não --> I
    D -- Sim --> F[Restore: nível, fase, ouro]
    F --> G[Ganho offline: agora − hora do save]
    G --> H[Salva]
    H --> I[Start: liga WorldPresenter, HudPresenter, AttributePanel e câmera]
    I --> J[Update]
    J --> K{Buraco de tempo ≥ 5 s?}
    K -- Sim --> L[Ganho offline do buraco + salva]
    K -- Não --> M[Ticks + render + autosave]
    L --> M
    M --> J
    J -. perde foco / vai para segundo plano / sai .-> S[Salva]
```

### O que é salvo (`SaveData`, JSON)
| Campo | Conteúdo |
|---|---|
| `Version` | Versão do formato (hoje 2) |
| `HeroLevel` | Nível do herói |
| `Stage` | Fase atual |
| `Gold` | Ouro |
| `AttributePoints` | Pontos gastos em cada atributo, na ordem de `HeroAttribute` (desde a versão 2) |
| `SavedAtUtcTicks` | Data/hora UTC do save, base do ganho offline |

Arquivo: `save.json` em `Application.persistentDataPath` — no PC, `%USERPROFILE%\AppData\LocalLow\IdleIdle\IdleIdle\` (pronto para o Steam Auto-Cloud, ver [PC/Steam](../plataformas/pc-steam.md)).

## Onde está no código
- `App/GameBootstrap.cs` — todo o fluxo.
- `Core/Simulation/GameSnapshot.cs` — o que o Core entrega para salvar.
- `Save/SaveData.cs`, `Save/SaveMapper.cs` — formato e conversão.
- `Save/ISaveStorage.cs`, `Save/JsonFileSaveStorage.cs` — gravação.
- Testes: `Tests/EditMode/Save/SaveMapperTests.cs`, `Tests/EditMode/Simulation/GameSimulationTests.cs`, `Tests/EditMode/Offline/RealTimeGapDetectorTests.cs`.

## Casos especiais
- **Escrita interrompida**: o save é escrito num arquivo `.tmp` e só então substitui o antigo. Se o app morrer entre apagar o antigo e renomear, a próxima carga lê o `.tmp`.
- **Save corrompido**: é ignorado com um aviso no log e o jogo começa do zero. (Futuro: manter uma cópia de segurança.)
- **Hora inválida no save**: é limitada à faixa válida de `DateTime`, sem erro.
- **Mudar o formato do save**: subir `SaveMapper.CurrentVersion` e tratar a versão antiga no `SaveMapper`.
- **Save da versão 1** (antes dos atributos): carrega com zero pontos gastos; os pontos do nível ficam livres para distribuir.
- **O que não é salvo**: inimigos vivos, flechas, vida atual e posição (o herói volta em X = 0; o cenário é infinito, então não faz diferença). Ao voltar, a fase recomeça com o herói de vida cheia.
