# Mundo horizontal em tela retrato, flechas no Core e arte em sprites

**Data:** 2026-12-19

## Contexto
O jogo passou a ter um herói **arqueiro** que corre para a direita enquanto monstros aleatórios aparecem à frente, com o cenário (três paisagens) se gerando sem fim. A tela continua em **retrato** (celular e janela vertical no PC), e embaixo existe uma aba de atributos que abre até a metade da tela sem poder cobrir a batalha.

O pedido também fala em herói e monstros **3D** com cenário 2D, mas a arte recebida são imagens 2D (o arqueiro é um render de modelo 3D; os monstros são vetores).

## Decisão
1. **Mundo é uma faixa horizontal** no Core (chão em Y = 0, herói anda em +X). A câmera fixa a largura visível do mundo e segue o herói rigidamente: na tela o herói fica parado e o cenário corre.
2. **A câmera se encaixa no espaço livre** entre a barra do topo e a aba de baixo. A UI mede quanto da tela ocupa (`ViewportInsetProbe`) e o App repassa à câmera; Presentation e UI continuam sem se conhecer.
3. **Flechas são simuladas no Core** (`ProjectileSystem`): o dano entra quando a flecha chega, e o herói reserva o dano no alvo para não desperdiçar flechas. A Presentation só desenha a trajetória (com um arco visual).
4. **Recentralização do mundo** a cada 1000 unidades, para posições `float` não perderem precisão em sessões longas.
5. **Cenário infinito por cópias espelhadas** de duas camadas (fundo e chão) com paralaxe, em vez de gerar cenário procedural.
6. **Arte entra como sprites com animação por código**, preparada por um script reproduzível (`tools/art/ProcessArt.ps1`). Os componentes de boneco já aceitam um `Animator`, para trocar por modelos 3D sem mexer no resto.

## Motivo
- Simular no Core mantém a regra testável e igual em celular e PC; o desenho fica livre para mudar.
- Dano na chegada da flecha deixa o número e o piscar do monstro sincronizados com a imagem; dano no disparo pareceria errado com flechas visíveis.
- Fixar a largura (e não a altura) faz o alcance do arco caber na tela em qualquer proporção; a altura extra vira céu e terra.
- Medir a UI em vez de fixar porcentagens deixa a câmera certa com entalhe, janela pequena no PC e mudanças futuras no layout.
- Não há modelos 3D disponíveis; sprites com animação procedural entregam o jogo jogável agora, e a troca por 3D fica restrita ao prefab.
- Espelhar as cópias resolve a emenda de imagens que não foram desenhadas para repetir, sem editar a arte.

## Consequências
- O Core continua sem Unity e todo o comportamento novo tem teste em `Tests/EditMode`.
- A cena é gerada (`TestSceneBuilder`); ajustes de montagem são feitos no script.
- As paisagens têm resolução baixa e aparecem ampliadas; versões maiores podem substituir os arquivos sem mudar código.
