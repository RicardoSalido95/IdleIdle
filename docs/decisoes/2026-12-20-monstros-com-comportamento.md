# Monstros com comportamento: comum, tanque, rápido e atirador

**Data:** 20/12/2026

## Contexto
Os três tipos de monstro (Orc, Ogre, Goblin) só mudavam a aparência: toda luta era igual. Para o jogador ficar mais tempo, cada tipo precisava pedir algo diferente do herói (aguentar um tanque, reagir a um rápido, levar dano de longe) e dar sentido às habilidades e às futuras passivas (Flecha perfurante, Ricochete). O teste de ritmo estava perto do teto (fase 87 de 90 em 24 h), então a mudança não podia deixar o jogo bem mais fácil.

## Decisão
1. **Tipos como multiplicadores do monstro comum da fase** (vida, ataque, andar, ritmo de ataque, alcance e recompensa), numa lista no `GameBalance` (`_enemyVariety`) na ordem do `EnemyKind`. A curva de força por fase continua uma só; o tipo só a desloca.
2. **Liberação por fase e sorteio por peso**: comum desde a fase 1, tanque na 5, rápido na 10, atirador na 15. O começo continua simples por mais tempo e cada tipo novo vira um marco da jornada (o jogador escolheu fases mais tardias que a primeira proposta, 3, 5 e 8).
3. **O atirador arremessa um projétil de verdade** (`EnemyShotSystem`), simulado no Core como as flechas: o dano entra na chegada. Fica num buffer próprio (`FixedBuffer<EnemyShotState>`), separado das flechas do herói, porque as regras são outras (persegue o herói, não reserva dano, é cancelado quando o herói cai).
4. **O chefe mantém a força de chefe** e só sorteia a aparência entre os tipos de perto. Um chefe tanque (vida ×2,5 em cima de ×6) ou atirador mudaria demais a dificuldade da fase.
5. **Recompensa acompanha o trabalho**: tanque vale ×2, atirador ×1,3, rápido ×0,8. A média ponderada fica perto da vida média, então ouro por minuto quase não muda.
6. **O ganho offline usa o monstro "médio"** (vida e recompensa médias ponderadas pelos pesos), sem simular cada tipo.
7. **O atirador reaproveita a arte do Orc**, menor e arroxeado (`EnemyLook.Tint`), em vez de esperar arte nova; o projétil é a flecha desenhada em roxo.

## Motivo
- Multiplicadores sobre a curva existente mudam pouco o balanceamento e cabem no Inspector sem código.
- Lista vazia volta ao comportamento antigo: testes antigos e saves seguem iguais, e nada novo vai para o save.
- Resultado no teste de ritmo: fase 28 em 1 h e 88 em 24 h (antes 29 e 87), dentro dos limites. Como o teto (90) está perto, o próximo recurso que deixar o herói mais forte precisa vir com rebalanceamento.

Regra completa em [inimigos](../regras/inimigos.md).
