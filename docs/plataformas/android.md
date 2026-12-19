# Android

## Objetivo
Registrar como o jogo é configurado e gerado para celular Android.

## Descrição

### Configuração (aplicada por `PlatformSetup`)
| Item | Valor | Por quê |
|---|---|---|
| Identificador | `com.idleidle.game` | Nome único na Google Play |
| Scripting backend | IL2CPP | Exigido para ARM64; mais rápido que Mono |
| Arquitetura | ARM64 | Exigida pela Google Play |
| Android mínimo | API 26 (Android 8.0) | Cobre quase todos os aparelhos ativos |
| Orientação | Retrato fixo | Jogo de uma mão |
| Tela cheia | Sim (padrão do Unity 6) | |
| Desenhar atrás do entalhe | Sim | Fundo ocupa a tela toda; a HUD usa o `SafeAreaFitter` |
| Qualidade padrão | Medium | Já é o padrão do projeto para Android |

### Em execução
- 60 fps em foco (`PlatformSettings`).
- Ao ir para segundo plano o sistema pausa o app e pode matá-lo sem aviso: o jogo **salva no `OnApplicationPause`**.
- Ao voltar, o tempo fora vira ganho offline (ver [ganho offline](../regras/ganho-offline.md)).
- O botão **Voltar** chega como a tecla `Escape` (ver [tela e entrada](tela-e-entrada.md)).

### Como gerar o build
1. *File → Build Profiles → Android* → **Switch Platform** (a primeira vez demora).
2. Conferir se *IdleIdle > Configurar plataformas* já foi aplicado.
3. **Build** (gera `.apk` para testar) ou ativar *Build App Bundle* para a Google Play (`.aab`).
4. Saída em `Builds/` (fora do Git).

## Onde está no código
- `EditorTools/PlatformSetup.cs` — `ApplyAndroid()`.
- `Platform/PlatformSettings.cs` — perfil Mobile.
- `App/GameBootstrap.cs` — salvar ao pausar.

## Casos especiais
- **Assinatura**: o build para a loja precisa de uma *keystore*. Ela nunca vai para o Git; guardar fora do repositório.
- **iOS**: o mesmo perfil Mobile vale para iOS; falta só a configuração de build (exige Mac).
