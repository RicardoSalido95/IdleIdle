# Passivas do arqueiro e vida dos monstros ×1,17

**Data:** 20/12/2026

## Contexto
O plano de retenção pedia três passivas para o arqueiro: Tiro múltiplo, Flecha perfurante e Ricochete. O teste de ritmo estava na fase 88 de 90 em 24 h, e qualquer dano extra passava do teto. Medimos três versões:
- Até 80% de chance: fase 99.
- Até 50%: fase 93.
- Até 30% com um quique só: fase 91.

## Decisão
1. **Passivas como atributos com trava e teto.** Entram no mesmo array de pontos (índices 8 a 10), compradas com ouro na mesma aba, com o mesmo preço exponencial e os mesmos botões +1/+10/+100/Máx. Cada uma libera num nível (10, 20 e 30) e para em 20 pontos.
2. **Chance por ponto, efeito em parte do dano**: +2,5% por ponto (até 50%). A segunda flecha causa 50%, a perfurante 60% e o quique 50%, com até 2 quiques.
3. **Compensar nos monstros** (escolha do jogador entre três opções): a vida dos monstros passa de ×1,16 para ×1,17 por fase. Resultado: fase 27 em 1 h e 82 em 24 h, com folga para os próximos recursos.
4. **Fogo e gelo só no primeiro acerto**, e a flecha desviada reserva o dano no novo alvo, como as flechas normais.
5. **O ganho offline não conta as passivas**: fica um pouco abaixo do jogo ativo, nunca acima.

## Motivo
- Reaproveitar atributos dá save, preço, botões e aba de graça, e um save antigo (8 pontos) carrega com as passivas em zero.
- Liberar por nível espalha marcos pela primeira hora: o herói chega ao nível 25 em cerca de 1 h.
- 50% de chance aparece bastante na tela; com 20% o efeito quase não se nota.
- Mudar o crescimento da vida mantém a forma da curva (exponencial) e só desloca o ritmo, sem mexer nas fases iniciais.

## Alternativas descartadas
- **Passivas mais fracas (~20%)** para caber sem mexer nos monstros: o efeito quase não aparece.
- **Subir o teto do teste de 24 h para ~95**: deixaria o fim do jogo mais rápido que o ritmo "lento" escolhido.
