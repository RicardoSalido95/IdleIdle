# Velocidade 1x/2x/3x grátis e começo mais leve até a fase 8

**Data:** 20/12/2026

## Contexto
O jogador pediu duas coisas: poder acelerar o jogo (2x e 3x) e monstros 40% mais fracos até a fase 8, para o começo não ser lento.

## Decisão
1. **Velocidade grátis e sem limite de tempo**: botão 1x → 2x → 3x no canto do campo de batalha, salvo no save. Não é recurso pago (o projeto ainda não tem monetização).
2. **A velocidade acelera pelo `Time.timeScale`** no App, e não multiplicando o tempo dentro do Core: assim simulação, animações e efeitos aceleram juntos, e o Core continua sem saber de relógio real.
3. **O ganho offline não acelera**: continua medido no relógio do sistema.
4. **Começo mais leve aos poucos**: vida e ataque começam em 60% na fase 1 e sobem em linha reta até 100% na fase 8, em vez de um degrau na fase 8. Ouro e XP não mudam.

## Motivo
- Um degrau de 40% na fase 8 seria sentido como uma parede; a subida em linha reta some no crescimento normal de 16% por fase.
- Manter ouro e XP deixa o começo mais rápido sem render menos.
- Acelerar o offline junto faria fechar o jogo em 3x valer três vezes mais, o que quebraria a economia do ganho offline.
- O teste de ritmo quase não muda (fase 29 em 1 h, 87 em 24 h), porque a ajuda vale só nas primeiras fases.

Regras: [velocidade do jogo](../regras/velocidade-do-jogo.md) e [inimigos](../regras/inimigos.md).
