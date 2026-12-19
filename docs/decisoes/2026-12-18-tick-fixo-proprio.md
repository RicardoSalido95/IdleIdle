# Tick fixo próprio, com interpolação na tela

**Data:** 2026-12-18

## Contexto
A lógica do jogo (movimento, ataques, nascimento de inimigos) precisa dar o mesmo resultado em qualquer celular, rápido ou lento, e não deve rodar mais vezes do que o necessário. O Unity oferece `Update` (uma vez por frame, tempo variável) e `FixedUpdate` (passo fixo, ligado à física).

## Decisão
- A lógica roda em **ticks de duração fixa**, contados pelo `FixedTickRunner` do Core. Padrão: **30 ticks por segundo**, configurável no `GameBalance`.
- O `GameBootstrap` chama o `FixedTickRunner` no `Update`, roda quantos ticks forem devidos e depois manda a Presentation desenhar **uma vez**, interpolando as posições entre o tick anterior e o atual.
- Num frame, no máximo **10 ticks** (configurável). Atraso maior é descartado; o tempo com o app fechado é coberto pelo ganho offline.
- Não usamos `FixedUpdate`.

## Motivo
- **Resultado igual em qualquer aparelho**: passo fixo deixa recargas, distâncias e dano previsíveis.
- **Core sem Unity**: o contador é C# puro e testável; o `FixedUpdate` amarraria a lógica ao Unity e ao passo da física (que nem usamos).
- **Economia de bateria**: 30 ticks por segundo bastam para um idle; a tela pode rodar a 60 fps e continua suave graças à interpolação.
- **Sem espiral de atraso**: limitar ticks por frame evita que uma travada gere mais trabalho, que gera mais travada.

## Consequências
- Estados que se movem guardam `PreviousPosition` além de `Position` (o `MovementSystem` copia no início de cada tick).
- Ataques mais rápidos que a taxa de ticks são tratados num laço dentro do tick (ver `CombatSystem`), então aumentar a velocidade de ataque não exige aumentar a taxa de ticks.
- Fluxo detalhado em [docs/fluxos/tick-da-simulacao.md](../fluxos/tick-da-simulacao.md).
