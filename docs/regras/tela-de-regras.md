# Tela "Como jogar" (ícone ⓘ)

## Objetivo
Explicar ao jogador, dentro do jogo, como tudo funciona: fases, ouro, XP e nível, atributos, dano e crítico, chefes, ganho offline, Renascer, conquistas e os números abreviados.

## Descrição
- Um botão redondo **"i"** fica no canto direito da barra do topo, à esquerda dele o texto do nível.
- Tocar (ou clicar) abre uma janela por cima de tudo, com fundo escuro, título **"Como jogar"**, botão **X** e o texto com rolagem.
- **Fecha** pelo X ou tocando no fundo escuro fora da janela. Atalhos extras: **Esc** no PC e o botão **Voltar** no Android (que chega ao Unity como Esc).
- Rolagem: arrastar com o dedo ou o mouse, ou a roda do mouse no PC.
- A janela fica dentro da área segura (entalhe do celular) e usa 92% da largura e 88% da altura.
- O jogo continua rodando com a janela aberta.
- Ao abrir, o texto volta para o começo.

### Texto gerado a partir do balanceamento
Os números do texto (abates por fase, crescimento dos monstros, % por ponto de atributo, bônus de nível, chance e multiplicador de crítico, horas e eficiência offline) vêm do `GameConfig`. Mudou o `GameBalance`, a explicação muda junto, sem editar texto.

| Seção | O que explica |
|---|---|
| O herói | luta sozinho; o jogador decide o ouro |
| Fases | abates e chefe para avançar, quanto os monstros crescem, derrota não perde progresso |
| Monstros | cada tipo de monstro (comum, tanque, rápido, atirador): a partir de que fase, o que muda (vida, ataque, andar, ritmo, ataque de longe, recompensa); some se a lista de tipos estiver vazia |
| Ouro | de onde vem, onde gastar |
| XP e nível | barra azul, nível sobe sozinho, bônus por nível |
| Atributos | efeito de cada um dos oito (Força e Vida multiplicam; tetos da Precisão e do Roubo de vida; Ganância vale offline), preço crescente, +1/+10/+100/Máx |
| Dano e crítico | defesa, crítico, cores dos números |
| Habilidades | Auto e manual (toque, teclas 1 a 4 no PC), nível e recarga de cada uma e o efeito; some se nenhuma estiver ligada |
| Chefes | força, recompensa e prazo do chefe; modo treino e "Enfrentar chefe" |
| Ganho offline | limite de horas, eficiência, ouro e XP, tela "Bem-vindo de volta" |
| Renascer | fase mínima, o que zera, bônus por Alma |
| Conquistas | o que desbloqueia e o bônus permanente |
| Números grandes | K, M, B, T, aa, ab… |

## Onde está no código
- `UI/Formatting/RulesText.cs`: monta o texto (rich text do TextMeshPro) a partir do `GameConfig`. Números sem depender da cultura do aparelho (ponto decimal). Os nomes dos monstros vêm de `UI/Formatting/MonsterNames.cs`, os mesmos do anúncio de monstro novo. Inclui a seção **Passivas** (só quando o balanceamento tem passivas).
- `UI/RulesPanel.cs`: abre, fecha, Esc/Voltar; monta o texto uma vez no `Bind`.
- `App/GameBootstrap.cs`: liga a tela à simulação.
- `EditorTools/TestSceneBuilder.cs`: `CreateInfoButton` e `CreateRulesPanel` montam o botão e a janela; a janela usa `CreateOverlay` + `CreateScrollText`, as mesmas peças das telas de conquistas, Renascer e "Bem-vindo de volta" (Canvas próprio com `GraphicRaycaster`, `ScrollRect`, `SafeAreaFitter`).
- Testes: `Tests/EditMode/UI/RulesTextTests.cs`.

## Casos especiais
- **Desempenho**: o texto é montado uma vez só. A janela tem Canvas próprio, então rolar não refaz o resto da HUD; fechada, a camada fica desligada.
- **Esc com a janela fechada** não faz nada (fica livre para outros usos no futuro).
- **Seção nova de regra**: acrescentar em `RulesText` e no teste, puxando os números do `GameConfig`.
