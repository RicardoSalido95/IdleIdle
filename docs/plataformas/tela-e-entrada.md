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

### Mundo horizontal dentro da tela em retrato
- O mundo é uma faixa horizontal (o herói corre para a direita), então a câmera fixa a **largura** visível do mundo (8 unidades), não a altura: em qualquer celular ou janela o herói enxerga a mesma distância. Em telas mais altas sobra mais céu e terra.
- A tela é dividida em três faixas: **barra do topo** (ouro, fase, nível, vida), **área do mundo** e **aba de atributos** embaixo.
- A aba começa fechada (só o cabeçalho) e abre até **metade da tela**. A câmera recebe quanto da tela a barra do topo e a aba ocupam (`ViewportInsetProbe`, ligado pelo `GameBootstrap`) e coloca o chão sempre dentro da área livre: **a aba nunca cobre o herói e os monstros**. A transição é suave.
- Detalhes e fórmulas em [cenário](../regras/cenario.md).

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
  - Já em uso: Esc / Voltar fecha a janela aberta ("Como jogar", Conquistas, Renascer, Bem-vindo de volta), todas pelo mesmo `UI/OverlayWindow` (ver [tela de regras](../regras/tela-de-regras.md)).
  - Teclas **1 a 4** (fileira de cima ou teclado numérico) usam as [habilidades](../regras/habilidades.md), as mesmas dos quatro botões no cabeçalho da aba de atributos. Os números das teclas só aparecem nos botões no PC: o `GameBootstrap` passa `PlatformInfo.IsDesktop` para o `SkillBar` (a UI não enxerga a camada Platform). No celular, toque no botão.
  - As janelas também fecham pelo X ou tocando/clicando fora. Ações com perda (Renascer) pedem dois toques/cliques em vez de um diálogo, que funciona igual com toque e mouse.
  - A faixa da fase (`UI/StageStatusBar`, logo abaixo da barra do topo) tem os botões Conquistas e Renascer e, no modo treino, o botão "Enfrentar chefe"; todos são `Button` do uGUI.
  - Logo abaixo de Conquistas fica o botão de [velocidade](../regras/velocidade-do-jogo.md) (1x → 2x → 3x), também `Button` do uGUI; sem atalho de teclado.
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
- `Presentation/SideScrollCamera.cs` — largura fixa do mundo, segue o herói, encaixa o chão na área livre (igual nas duas plataformas).
- `UI/ViewportInsetProbe.cs` — mede quanto da tela a barra do topo e a aba ocupam.
- `UI/AttributePanel.cs` — a aba de atributos (abre e fecha com toque ou clique).
- `UI/SafeAreaFitter.cs` — área segura.
- `Platform/PlatformInfo.cs` — qual plataforma é a atual.
- `Platform/PlatformSettings.cs`, `Platform/PlatformProfile.cs`, `Platform/PlatformRuntime.cs` — fps, VSync, tela ligada, redução sem foco.
- `EditorTools/PlatformSetup.cs` — configurações de build (ver [Android](android.md) e [PC/Steam](pc-steam.md)).

## Casos especiais
- **No editor**, `PlatformInfo` segue o perfil de build ativo: com Android ativo, o editor se comporta como celular. Para testar a tela do celular, usar o Game view com uma resolução retrato (ex.: 1080×2340) ou o Device Simulator.
- **Janela do PC muito pequena**: o Unity não impõe tamanho mínimo de janela; a UI escala junto e pode ficar pequena demais abaixo de ~360×640.
- **Monitor ultrawide em tela cheia**: funciona, com faixas laterais largas.
- **Aba aberta numa janela de PC baixa**: a área livre fica pequena; a câmera mantém o chão a 22% dela, então os bonecos continuam visíveis, mas o céu acima deles diminui.
