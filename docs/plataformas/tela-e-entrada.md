# Tela, entrada e desempenho nas duas plataformas

## Objetivo
Garantir que o jogo apareça e responda bem tanto no celular (toque, retrato, entalhe) quanto no PC (mouse, janela redimensionável, segundo plano).

## Descrição

### Proporção da área de jogo
- A área de jogo é **retrato** e nunca fica mais larga que **9:16** (largura ÷ altura ≤ 0,5625).
- Tela mais estreita que isso (celulares altos, 9:19,5): usa a tela toda.
- Tela mais larga (janela do PC alargada, PC em tela cheia num monitor paisagem, tablet): a câmera é estreitada e sobram **faixas pretas** nas laterais.

```
aspectoDaTela = largura / altura
se aspectoDaTela ≤ aspectoMáx: área = tela inteira
senão: larguraUsada = aspectoMáx / aspectoDaTela
       margem       = (1 − larguraUsada) / 2   (de cada lado)
```

A altura do mundo visível é sempre a mesma (definida pelo tamanho da câmera ortográfica); só a largura varia entre os celulares.

### Área segura (entalhe do celular)
- No Android o jogo desenha atrás do entalhe da câmera e da barra de gestos (`renderOutsideSafeArea`), para o fundo ocupar a tela toda.
- A HUD fica dentro do `SafeAreaFitter`, que afasta os botões dessas áreas.
- No PC a área segura é a janela inteira: o componente não muda nada.

### Montagem da UI
- Canvas em **Screen Space - Camera**, apontando para a câmera que tem o `CameraAspectFitter` (assim a UI respeita as faixas laterais).
- **Canvas Scaler**: *Scale With Screen Size*, referência **1080×1920**, *Match* = **0** (largura). Na janela padrão do PC (540×960) a UI fica na metade do tamanho, com as mesmas proporções.
- O painel raiz da HUD é filho do Canvas e tem o `SafeAreaFitter`.
- Botões com tamanho mínimo confortável para o dedo (~120 px na referência 1080×1920); isso também fica fácil de clicar com o mouse.

### Entrada
- Toda interação usa **eventos do uGUI** (`Button`, `IPointerClickHandler`, `IPointerDownHandler`…), que o `EventSystem` entrega igual para toque e mouse.
- Não usar `Input.touches`, `OnMouseDown` ou leitura direta de mouse para jogabilidade.
- **Hover** (realce ao passar o mouse) é bem-vindo no PC, mas nenhuma informação pode existir só no hover — no celular não há hover.
- **Teclado** (PC) é atalho, nunca o único caminho para uma ação. `Esc` no PC e o botão **Voltar** do Android chegam como a mesma tecla (`Escape`) e devem fazer a mesma coisa (fechar a tela aberta / abrir o menu).
- Hoje o projeto usa o Input Manager antigo, suficiente para UI. Se vier suporte a controle (Steam Deck, gamepad), avaliar o pacote Input System.

### Taxa de quadros e energia
| | Celular | PC |
|---|---|---|
| Em foco | 60 fps (o padrão do Unity no Android seria 30) | VSync (taxa do monitor) |
| Sem foco | app pausado pelo sistema | 15 fps — a lógica continua igual |
| Tela sempre ligada | não (o ganho offline cobre a tela apagada) | — |

A lógica não depende da taxa de quadros: roda em tick fixo (ver [tick da simulação](../fluxos/tick-da-simulacao.md)).

## Onde está no código
- `Presentation/CameraAspectFitter.cs` — proporção máxima e faixas laterais.
- `Presentation/CameraFollow.cs` — câmera acompanha o herói (igual nas duas plataformas).
- `UI/SafeAreaFitter.cs` — área segura.
- `Platform/PlatformInfo.cs` — qual plataforma é a atual.
- `Platform/PlatformSettings.cs`, `Platform/PlatformProfile.cs`, `Platform/PlatformRuntime.cs` — fps, VSync, tela ligada, redução sem foco.
- `EditorTools/PlatformSetup.cs` — configurações de build (ver [Android](android.md) e [PC/Steam](pc-steam.md)).

## Casos especiais
- **No editor**, `PlatformInfo` segue o perfil de build ativo: com Android ativo, o editor se comporta como celular. Para testar a tela do celular, usar o Game view com uma resolução retrato (ex.: 1080×2340) ou o Device Simulator.
- **Janela do PC muito pequena**: o Unity não impõe tamanho mínimo de janela; a UI escala junto e pode ficar pequena demais abaixo de ~360×640.
- **Monitor ultrawide em tela cheia**: funciona, com faixas laterais largas.
