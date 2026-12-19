# Duas plataformas desde o início: celular e PC (Steam)

**Data:** 2026-12-19

## Contexto
O jogo começou pensado só para celular (Android primeiro). Foi decidido que ele também sai no **PC pela Steam**, e que as duas plataformas devem ser consideradas desde o início, para não precisar refazer telas, entrada e save depois.

Ao revisar o projeto, o PC estava com a configuração padrão do Unity: tela cheia 1920×1080 e o jogo **pausando ao perder o foco** — o que quebraria um idle no PC.

## Decisão
- Plataformas: **Android** (iOS depois) e **Windows x64 na Steam**.
- **Tela no PC**: janela **vertical 9:16** (540×960 por padrão), redimensionável, com opção de tela cheia (Alt+Enter). É a mesma tela do celular; quando a janela fica mais larga que 9:16, aparecem faixas laterais (`CameraAspectFitter`).
- **PC continua rodando sem foco ou minimizado** (`runInBackground`), desenhando menos quadros enquanto sem foco (`PlatformRuntime`).
- **Uma instância só** no PC (`forceSingleInstance`), para duas cópias não gravarem o mesmo save.
- **Build**: Android com IL2CPP + ARM64; PC com **Mono** (x64).
- **Configuração de build em código**: `EditorTools/PlatformSetup.cs`, aplicada pelo menu *IdleIdle > Configurar plataformas*.
- **Diferenças em tempo de execução** isoladas na camada **Platform** (`PlatformInfo`, `PlatformSettings`, `PlatformRuntime`).
- **Tempo não simulado** (celular em segundo plano, PC suspenso) é detectado por um único mecanismo (`RealTimeGapDetector`) e pago como ganho offline, igual nas duas plataformas.
- **Steamworks ainda não instalado**: entra quando houver App ID, dentro da camada Platform.

## Motivo
- **Janela vertical** foi escolhida pelo time: reaproveita 100% da tela do celular, e idles no PC costumam ficar numa janela pequena no canto da tela enquanto o jogador faz outra coisa.
- **Rodar sem foco** é o comportamento esperado de um idle no PC; reduzir os quadros sem foco evita gastar CPU/GPU à toa.
- **Mono no PC**: o editor instalado só tem o módulo Mono para Windows; IL2CPP exigiria instalar o módulo e o C++ do Visual Studio, sem ganho relevante para um jogo 2D leve agora. Fácil de trocar no `PlatformSetup` depois.
- **Configuração em código**: o Player Settings é fácil de mudar sem querer e difícil de revisar; em código fica versionado, comentado e reaplicável.
- **Um caminho só para o tempo offline**: tratar "voltou do segundo plano" e "PC acordou" do mesmo jeito evita pagar o mesmo tempo duas vezes e reduz casos especiais.

## Consequências
- Toda tela precisa ser verificada numa janela de 540×960 e num celular alto (9:19,5). O Canvas usa *Screen Space - Camera* e o `SafeAreaFitter`.
- Toda interação usa eventos do uGUI (funcionam com toque e mouse).
- O save do PC fica em `%USERPROFILE%\AppData\LocalLow\IdleIdle\IdleIdle\save.json`, pronto para o Steam Auto-Cloud.
- Detalhes em [docs/plataformas/](../plataformas/).
