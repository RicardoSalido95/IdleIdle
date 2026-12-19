# Boneco com ossos (2D Animation)

## Objetivo
Trocar a imagem única de um personagem (herói ou monstro) por um boneco dividido em partes e animado com esqueleto, sem mudar regra de jogo nem os outros sistemas.

## Descrição

```mermaid
flowchart TD
    A[Arte em camadas<br/>PSB: cabeça, tronco, braços, arco...] --> B[Importar no Unity<br/>PSD Importer]
    B --> C[Skinning Editor<br/>criar ossos e pesos]
    C --> D[Arrastar o boneco<br/>para dentro de Visual]
    D --> E[Animator no rig<br/>Override do CharacterBase]
    E --> F[Gravar clipes<br/>Idle, Run, Attack, Hit, Die, Respawn]
    F --> G[Baixar _proceduralWeight<br/>no CharacterView]
    G --> H[Jogo: eventos do Core<br/>acionam o Animator]
```

1. **Arte**: um arquivo em camadas (`.psb`, o formato grande do Photoshop; Krita e outros também exportam), uma camada por parte que se move: cabeça, cabelo, tronco, cada braço, cada perna, a arma. Partes que se escondem atrás de outras são desenhadas inteiras.
2. **Importar**: colocar o `.psb` em `Art/Characters/` (ou `Art/Monsters/`). O pacote PSD Importer (já instalado) transforma o arquivo num prefab com as partes já posicionadas. No Inspector do arquivo, marcar *Use as Rig* para o Skinning Editor tratar as partes como um boneco.
3. **Ossos**: no *Sprite Editor → Skinning Editor*, criar os ossos (quadril → tronco → cabeça, ombro → braço → mão...), gerar a malha e os pesos de cada parte.
4. **Montar no personagem**: arrastar o prefab do boneco para dentro do filho `Visual` do herói (cena) ou do prefab `Enemy`. **O Animator fica no boneco, nunca no `Visual`**: o `Visual` recebe a pose por código e os dois brigariam pela mesma transformação.
5. **Animator**: rodar *IdleIdle → Arte → Criar Animator padrão de personagem* (uma vez). Criar um *Animator Override Controller* com base em `Art/Animation/CharacterBase.controller` e ligá-lo ao Animator do boneco.
6. **Clipes**: na janela *Animation*, gravar os clipes movendo os ossos e trocá-los no Override:

   | Estado | Quando toca | Volta para |
   |---|---|---|
   | `Idle` (laço) | Parado | — |
   | `Run` (laço) | `Running = true` (o boneco está andando) | `Idle` quando `Running = false` |
   | `Attack` | Trigger `Attack` (disparo do arco / bote do monstro) | `Idle` ao fim do clipe |
   | `Hit` | Trigger `Hit` (levou golpe) | `Idle` ao fim do clipe |
   | `Die` | Trigger `Die` (monstro derrotado) | fica no último quadro |
   | `Respawn` | Trigger `Respawn` (herói voltou; monstro saiu do pool) | `Idle` ao fim do clipe |

7. **Ligar no `CharacterView`**: arrastar o Animator do boneco para o campo `_animator` e baixar `_proceduralWeight` (0 a 0,3). Com 0, todo o movimento do corpo vem dos clipes; transparência, flash do golpe, sombra e efeitos continuam por código.
8. **Sprite principal**: o campo `_spriteRenderer` pode ficar vazio. A cor do golpe vale para todos os sprites dentro do `Visual`. A sombra usa o sprite principal para medir a largura; sem ele, ajustar a escala da sombra à mão.

## Onde está no código
- `Presentation/CharacterView.cs` — parâmetros do Animator (`Attack`, `Hit`, `Die`, `Respawn`, `Running`), peso do movimento por código, cor do golpe em todos os sprites do visual.
- `Presentation/EnemyView.cs` — `Die` na morte e `Respawn` ao sair do pool; `Presentation/HeroView.cs` — `Respawn` ao voltar.
- `EditorTools/CharacterAnimatorBuilder.cs` — gera o controller padrão e os clipes vazios em `Art/Animation/`.
- Pacote `com.unity.2d.animation` (ossos, Skinning Editor, `SpriteSkin`).
- Pacote `com.unity.2d.psdimporter` (importa o arquivo em camadas como boneco).

## Casos especiais
- **`.psd` em vez de `.psb`**: o PSD Importer prefere `.psb`; para usar `.psd`, trocar o importador no Inspector do arquivo (campo *Importer*) para o PSD Importer.
- **Boneco sem algum clipe**: o estado fica com o clipe vazio e o boneco não se move nele; o movimento por código (se o peso não for 0) cobre a falta.
- **Animator no `Visual`**: a pose por código e o Animator escrevem na mesma transformação e o boneco treme. Sempre um filho.
- **Monstro reaproveitado do pool**: o objeto é desligado e religado, o Animator volta ao estado inicial e recebe `Respawn`; nunca reaparece na pose de morte.
- **Desempenho no celular**: `SpriteSkin` deforma as partes na CPU (com Burst, se disponível). Manter poucos ossos por monstro (até ~15) e preferir monstros simples, porque podem ser vários na tela.
- **Shader de volume**: não se aplica às partes do rig (ver [decisão](../decisoes/2026-12-19-animacao-2d-com-ossos.md)).
