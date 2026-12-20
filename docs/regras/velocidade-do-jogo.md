# Velocidade do jogo (1x, 2x, 3x)

## Objetivo
Deixar o jogador acelerar a luta quando está olhando o jogo e quer ver o progresso andar mais rápido, sem custo. É um pedido comum em jogos idle.

## Descrição
- Um botão **"1x"** fica no canto esquerdo do campo de batalha, logo abaixo de **Conquistas**. Cada toque ou clique passa para a próxima velocidade: **1x → 2x → 3x → 1x**.
- Com 2x ou 3x o botão fica dourado, para lembrar que o jogo está acelerado.
- Acelerar faz **tudo** do jogo aberto andar mais rápido na mesma proporção: ticks da simulação (movimento, ataques, recargas de habilidades, prazo do chefe), animações dos bonecos e efeitos. Uma hora real a 3x vale três horas de jogo.
- A escolha vai para o save (`SaveData.GameSpeed`) e volta ao abrir o jogo. Renascer não muda a velocidade.

### Como o relógio acelera
```
tempoDoJogo por frame = tempoReal do frame × velocidade      (Time.timeScale = velocidade)
ticks no frame        = tempo acumulado / passoFixo          (no máximo MaxTicksPerFrame = 10)
```
O Core só guarda a escolha (`World.GameSpeed`) e avisa (`GameSpeedChanged`); quem acelera é o `GameBootstrap`, pelo `Time.timeScale`, que já multiplica o `Time.deltaTime` usado pelo `FixedTickRunner` e pelas animações.

## Onde está no código
- `Core/Simulation/GameSpeed.cs`: limites (1 a 3) e ciclo do botão.
- `Core/Simulation/GameSimulation.cs`: `SetGameSpeed`, `CycleGameSpeed`, snapshot e restauração.
- `Core/Simulation/GameWorld.cs` (`GameSpeed`), `GameEvents.GameSpeedChanged`, `GameSnapshot.GameSpeed`.
- `Save/SaveData.cs` e `Save/SaveMapper.cs`: campo `GameSpeed`.
- `App/GameBootstrap.cs`: `ApplyGameSpeed` (troca o `Time.timeScale`).
- `UI/SpeedButton.cs`: o botão. `EditorTools/TestSceneBuilder.cs`: `CreateSpeedButton`.
- Testes: `Tests/EditMode/Simulation/GameSpeedTests.cs`.

## Casos especiais
- **Ganho offline não acelera**: é medido no relógio do sistema, não no tempo do jogo. Assim fechar o jogo em 3x não rende três vezes mais. O autosave também conta tempo real (`unscaledDeltaTime`).
- **Save antigo** (sem o campo) traz 0, lido como 1x. Valores fora de 1 a 3 são limitados ao carregar.
- **Frame muito lento**: a 3x um engasgo de 0,33 s vira 1 s de jogo; acima de `MaxTicksPerFrame` ticks o resto é descartado (o jogo não tenta recuperar tudo de uma vez). Acontece só em engasgos grandes.
- **Celular**: 3x roda até 3 ticks a mais por frame; a simulação é leve, mas o desempenho deve ser medido no aparelho mais fraco.
- Números de dano e textos que sobem na tela também ficam mais rápidos (usam o mesmo tempo do jogo).
- Não há atalho de teclado: o botão funciona com toque e mouse nas duas plataformas.
