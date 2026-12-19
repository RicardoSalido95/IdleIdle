# PC (Steam, Windows)

## Objetivo
Registrar como o jogo é configurado e gerado para PC, e o que falta para publicar na Steam.

## Descrição

### Configuração (aplicada por `PlatformSetup`)
| Item | Valor | Por quê |
|---|---|---|
| Sistema | Windows x64 | Público principal da Steam; o Steam Deck roda via Proton |
| Scripting backend | Mono | Único módulo instalado; IL2CPP pode vir depois |
| Modo de tela | Janela | Idle que fica num canto da tela |
| Tamanho inicial | 540×960 (9:16) | Mesmo formato do celular |
| Janela redimensionável | Sim | O `CameraAspectFitter` mantém a área 9:16 |
| Alt+Enter (tela cheia) | Permitido | Com faixas laterais num monitor paisagem |
| Rodar em segundo plano | Sim | O idle continua sem foco ou minimizado |
| Uma instância só | Sim | Duas cópias gravariam o mesmo save |
| Log do player | Sim | Ajuda a investigar bugs relatados por jogadores |
| Qualidade padrão | Ultra | Já é o padrão do projeto para PC |

### Em execução
- Em foco: VSync. Sem foco: 15 fps, lógica no mesmo ritmo (`PlatformSettings`).
- O jogo **salva ao perder o foco**, ao sair e no autosave; não depende só do fechamento normal.
- Se o PC for suspenso ou hibernado com o jogo aberto, ao acordar o tempo parado vira ganho offline.

### Save e Steam Cloud
- Arquivo: `%USERPROFILE%\AppData\LocalLow\IdleIdle\IdleIdle\save.json` (vem de `Application.persistentDataPath`, que usa *Company Name* e *Product Name*).
- Para o **Steam Auto-Cloud** (sem código): no painel da Steam, raiz `WinAppDataLocalLow`, subpasta `IdleIdle/IdleIdle`, padrão `save.json`.
- Atenção: mudar *Company Name* ou *Product Name* muda a pasta e "perde" o save dos jogadores.

### Como gerar o build
1. *File → Build Profiles → Windows* (arquitetura **x64**) → **Switch Platform**.
2. Conferir se *IdleIdle > Configurar plataformas* já foi aplicado.
3. **Build** para uma pasta em `Builds/Windows/` (fora do Git).
4. A pasta inteira (o `.exe`, a pasta `_Data`, `UnityPlayer.dll`…) é o que vai para a Steam.

Atalho: o menu **IdleIdle → Teste → Gerar build de PC (Windows)** faz os passos acima e gera `Builds/Windows/IdleIdle.exe` (ver README, "Rodar a cena de teste").

### Pendente para publicar na Steam
- [ ] Conta Steamworks e App ID.
- [ ] Integração Steamworks (sugestão: Steamworks.NET) **dentro da camada Platform**, atrás de uma interface: conquistas, Cloud por API (se o Auto-Cloud não bastar), overlay.
- [ ] Ícone do executável e da loja.
- [ ] Configurar o Auto-Cloud como acima.
- [ ] Decidir sobre controle/Steam Deck (ver [tela e entrada](tela-e-entrada.md)).

## Onde está no código
- `EditorTools/PlatformSetup.cs` — `ApplyDesktop()`.
- `Platform/PlatformSettings.cs`, `Platform/PlatformRuntime.cs` — fps em foco e sem foco.
- `App/GameBootstrap.cs` — salvar ao perder o foco e ao sair; buraco de tempo no `Update`.
- `Presentation/CameraAspectFitter.cs` — faixas laterais.

## Casos especiais
- **Relógio do PC adiantado de propósito**: rende ganho offline, mas limitado pelas horas máximas (igual ao celular).
- **Fechado pelo Gerenciador de Tarefas**: perde no máximo o que aconteceu desde o último save (perda de foco ou autosave).
- **macOS/Linux**: não estão no plano agora; o código não depende de Windows, então dá para adicionar depois.
