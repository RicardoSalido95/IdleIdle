# Nível por XP e atributos comprados com ouro

**Data:** 2026-12-19

## Contexto
Até aqui o ouro servia para duas coisas: comprar níveis (botão "Subir nível") e, a cada nível, o herói ganhava pontos de atributo para distribuir. O jogador não tinha um indicador claro de progresso entre um nível e outro, e o número de pontos ficava preso ao nível.

## Decisão
1. **O nível sobe só por XP.** Cada monstro derrotado dá XP (que cresce com a fase, como o ouro). Uma barra de XP mostra o progresso e o nível sobe sozinho ao encher; a sobra passa para o próximo nível. O botão de comprar nível saiu.
2. **O nível dá um bônus pequeno em porcentagem** de ataque e vida (+2% por nível no balanceamento inicial), aplicado sobre o total já com os atributos.
3. **Atributos são comprados com ouro, sem limite pelo nível.** Cada atributo tem o seu preço, que cresce a cada ponto comprado nele (progressão geométrica). Os botões +1/+10/+100/Máx compram até onde o ouro der.
4. **O XP aparece na tela**: um número "+X XP" sai do monstro e voa até a barra, que só enche quando ele chega.
5. **Saves antigos mantêm o nível e os pontos já distribuídos**; o XP começa em zero (save versão 3).

## Motivo
- Ouro e XP com papéis separados deixam a escolha do jogador mais clara: o XP é progresso automático, o ouro é onde ele decide.
- Preço por atributo (e não um preço compartilhado) deixa investir num atributo sem encarecer os outros, o que incentiva equilibrar.
- Bônus de nível pequeno mantém o nível relevante sem tirar o peso das escolhas de atributo.
- Soma geométrica com fórmula fechada deixa o "Máx" tão barato de calcular quanto o "+1", mesmo com centenas de pontos.
- Esperar o número chegar para encher a barra liga visualmente o abate ao progresso, que era o objetivo do pedido.

## Consequências
- O ganho offline continua dando só ouro (não XP); pode mudar depois.
- O balanceamento de preços e XP (`GameBalance`) é ponto de partida e deve ser ajustado jogando.
