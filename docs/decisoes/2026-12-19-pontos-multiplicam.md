# Pontos de Força e Vida multiplicam, com ritmo lento

**Data:** 2026-12-19

## Contexto
Os testes de estresse mostraram que o herói nunca alcançava os monstros. A vida dos monstros multiplicava
a cada fase (×1,15), mas cada ponto de Força somava um valor fixo (+1,5 de ataque). Como o preço dos
pontos também multiplica, o número de pontos cresce mais ou menos junto com a fase. O ataque, porém,
crescia em linha reta. Um herói forte simulado por 7 dias chegou só à fase 47, com o avanço cada vez mais travado.

## Decisão
1. **Força e Vida multiplicam** (juros compostos): ataque = base × 1,07^força; vida = base × 1,10^vida.
2. **Defesa e Velocidade continuam somando**: a redução de dano já tem teto natural, e a velocidade tem teto de 5 ataques/s.
3. **Ritmo lento**, escolhido pelo dono do projeto. Com um bot que compra o ponto mais barato, os valores dão por volta da fase 23 em 1 h, 64 em 24 h e 77 em 72 h, com começo rápido (fase 2 no primeiro minuto).
4. Ajustes para chegar nesse ritmo, todos no `GameBalance`:

| Campo | Antes | Depois |
|---|---|---|
| Força | +1,5 por ponto | ×1,07 por ponto |
| Vida | +12 por ponto | ×1,10 por ponto |
| Preço de Força e Vida | 5, ×1,12 | 10, ×1,13 |
| Vida do monstro na fase 1 | 30 | 20 |
| Ataque do monstro na fase 1 | 4 | 2 |
| Crescimento da vida do monstro | ×1,15 | ×1,16 |
| Ouro na fase 1 | 2 | 1 |

## Motivo
- Só um crescimento exponencial do herói acompanha monstros exponenciais. Com soma fixa, qualquer ajuste de números só adiava a parede.
- Os primeiros pontos ficam parecidos com antes (+7% de 10 é 0,7 de ataque), então o começo não muda de cara.
- Os monstros da fase 1 ficaram mais fracos porque o herói novo morria várias vezes antes de passar da primeira fase.
- Os valores foram escolhidos simulando várias combinações com um bot, não no chute.

## Consequências
- O teste `BalancePaceStressTests` trava o ritmo numa faixa. Mudar o ritmo de propósito exige atualizar as faixas e `docs/regras/progressao.md`.
- O ataque do herói satura no maior `float` por volta de 1 277 pontos de Força; a vida do monstro, na fase 574. Ver `docs/regras/numeros-grandes.md`.
- O tempo pode ser ajustado depois sem mexer em código, só no `GameBalance` (por exemplo, quando entrar uma reencarnação ou prestígio).
