# Recursos pedidos pelos jogadores de idle

**Data:** 2026-12-20

## Contexto
Pesquisamos em fóruns, análises de jogadores e artigos de desenvolvedores o que as pessoas mais valorizam em jogos idle, para escolher o que trazer para o IdleIdle. Monetização ficou fora desta rodada de propósito.

O que mais apareceu:
- **Ganho offline justo e visível**: voltar e ver claramente quanto ganhou, incluindo progresso do personagem (XP), não só moeda.
- **Metas claras e marcos**: chefes e fases com objetivo à vista dão sensação de avanço.
- **Evitar o "muro" frustrante**: quando o chefe vence, o jogo deve deixar treinar/farmar em vez de prender o jogador num ciclo de derrota.
- **Prestígio opcional** que acelera a próxima jornada, com ganho que cresce quanto mais longe se chega.
- **Conquistas com recompensa real**, não só um selo.
- Comprar o máximo de uma vez e números grandes legíveis (já existiam no jogo).

Fontes: GameAnalytics e Adjust (guias de design de idle e retenção), Wikipedia (Idle game), análises de jogadores no Steam resumidas pelo VaporLens (Idle Boss Rush, Maktala Slime Lootfest), PocketGamer.biz (Rockbite e o idle RPG), AppGamer (batalhas em Blade Idle), devlogs no itch.io (Neon RPG, Empire Idle "buy max", HFI), Subpixel (10 regras para idle) e o blog do Clicker Heroes.

## Decisão
1. **Chefe a cada fase com tempo limite e modo treino.** Ao completar os abates da fase, aparece um chefe maior e mais forte. Se o tempo acaba ou o herói cai para ele, a fase entra em treino: o herói continua ganhando ouro e XP e tenta de novo sozinho quando fica mais forte, ou quando o jogador toca em "Enfrentar chefe".
2. **Renascer (prestígio) com Almas**, a partir da fase 25. Zera a jornada e dá um bônus permanente de dano e ouro.
3. **Conquistas com bônus permanente** (monstros, chefes, fase, nível, renascimentos), somadas e multiplicadas pelo bônus das Almas.
4. **Tela "Bem-vindo de volta"** com ouro, XP, níveis e abates do tempo fora. O ganho offline passou a dar XP também.

## Motivo
- São os pontos que mais aparecem como positivos (ou cuja falta mais aparece como negativa) nas fontes, e todos cabem no Core atual sem mudar a arquitetura.
- Cada recurso é uma regra pura no Core com teste, e a UI só mostra e repassa ações, como manda o projeto.
- Tudo funciona com toque e mouse: botões do uGUI, janelas que fecham por X, toque fora ou Esc/Voltar, e confirmação por dois toques em vez de diálogo.

## Alternativa descartada
**Voltar uma fase quando o herói cai para monstros comuns.** Testamos, mas no começo do jogo o herói cai com frequência e o recuo travava o avanço (no teste de ritmo, o bot não passava da fase 1 no primeiro minuto). Ficou assim: cair para monstros comuns só zera os abates da fase; o treino é só para quando o chefe vence.
