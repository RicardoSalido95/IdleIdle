# Atributos novos: Precisão, Golpe fatal, Roubo de vida e Ganância

**Data:** 20/12/2026

## Contexto
O herói tinha quatro atributos (Força, Vida, Defesa, Velocidade de ataque). Pesquisamos o que idle RPGs costumam oferecer: chance e dano de crítico, roubo de vida e bônus de ouro aparecem em quase todos, porque criam escolhas ("dano constante ou explosivo?", "aguentar mais ou ganhar mais ouro?") sem pedir ação do jogador.

## Decisão
- Entram quatro atributos, acrescentados no fim do enum (o save continua compatível, sem mudar de versão):
  - **Precisão**: soma chance de crítico, com teto de 60%.
  - **Golpe fatal**: soma ao multiplicador do crítico, sem teto.
  - **Roubo de vida**: cura uma fração do dano causado, com teto de 25%.
  - **Ganância**: multiplica o ouro dos monstros, também no ganho offline.
- Os quatro **somam** por ponto; só Força e Vida continuam com juros compostos.
- Preços maiores que os dos quatro primeiros, medidos com o teste de ritmo.
- A aba de atributos passa a ter rolagem, porque oito linhas não cabem na metade da tela.

## Motivo
- **Somar, não multiplicar**: crítico e roubo de vida são frações, então juros compostos não fazem sentido e estourariam o teto em poucos pontos. A Ganância compete com a Força pelo mesmo ouro; se multiplicasse, viraria a única compra certa.
- **Tetos**: crítico garantido tira a surpresa, e roubo de vida alto deixa o herói imortal contra monstros comuns.
- **Ganância também offline**: quem investe em ouro espera ganhar ouro quando volta. Tirar isso do offline pareceria um bug.
- **Preços**: com os preços dos primeiros atributos, a Ganância levava o robô do teste de ritmo à fase 91 em 24 horas, acima da faixa de 45 a 90. Com os preços atuais ele chega à fase 22 em 1 hora e à 80 em 24 horas.
- **Habilidades** (Tiro múltiplo, Chuva de flechas, Flecha de fogo e outras) ficaram para depois: os atributos novos mexem só em números, sem tela ou animação nova.

Regras completas em [atributos](../regras/atributos.md).
