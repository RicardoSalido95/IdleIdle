# Arquitetura em camadas, um assembly por camada

**Data:** 2026-12-18

## Contexto
O jogo vai crescer (mais inimigos, habilidades, prestígio, telas) e queríamos evitar que regra de jogo, tela e save se misturassem. Também precisávamos que as regras rodassem em testes sem abrir cena, e que o código fosse leve para rodar no celular por horas.

## Decisão
- O código fica em seis camadas, cada uma com seu próprio *assembly definition* (`.asmdef`): **Core**, **Data**, **Save**, **Presentation**, **UI** e **App**. A tabela e o diagrama estão no [README](../../README.md#arquitetura).
- O **Core** é C# puro: o `.asmdef` tem `noEngineReferences: true`, então não consegue usar nada do Unity. Posições usam `System.Numerics.Vector2`; matemática usa `MathF`/`Math`; sorteio usa um gerador próprio (`DeterministicRandom`).
- Dentro do Core, cada assunto tem sua pasta: movimento, combate, inimigos, herói, fórmulas, economia, progressão, offline. **Todos os cálculos** ficam em `Core/Formulas/` como funções puras.
- O Core recebe o balanceamento como structs simples (`Core/Config/`). O ScriptableObject `GameBalance` (camada Data) guarda esses mesmos structs e entrega um `GameConfig`.
- O Core só se comunica por três vias: **entrada** pela `GameSimulation`, **saída** pelos eventos de `GameEvents`, **leitura** de `GameWorld`.
- O **App** (`GameBootstrap`) é a única peça que conhece todas as camadas e as liga.

## Motivo
- **O compilador garante a separação.** Se alguém tentar usar `MonoBehaviour` no Core ou chamar a UI de dentro do combate, o projeto não compila. Regras escritas só em documento acabam sendo quebradas; regra no compilador não.
- **Testes rápidos.** Sem Unity no Core, os testes EditMode rodam a simulação inteira em milissegundos.
- **Compilação mais rápida no editor.** Mexer na UI só recompila a UI e o App, não o projeto todo.
- **Um lugar óbvio para cada coisa.** "Como o boneco ataca" está em `Core/Combat`; "como ele aparece" está em `Presentation`; "quanto dano" está em `Core/Formulas`.
- Separar Presentation (o mundo: bonecos, animações) de UI (HUD, botões) evita uma pasta UI gigante e deixa cada uma com um motivo só para mudar.

## Consequências
- Os structs de config e de estado no Core usam campos públicos (para serem serializáveis pelo Unity e baratos de acessar). Isso é intencional e está comentado nas classes.
- Conversões de `System.Numerics.Vector2` para `UnityEngine.Vector3` ficam em `Presentation/VectorConversions`.
- Toda nova referência entre assemblies deve seguir o diagrama do README. Se uma camada precisar de algo de outra fora do diagrama, é sinal de que o código está no lugar errado.
