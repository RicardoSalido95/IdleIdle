# Habilidades ativas: liberadas por nível, automáticas por padrão

**Data:** 20/12/2026

## Contexto
O arqueiro só tinha o tiro normal. A pesquisa de habilidades para o herói sugeriu quatro ativas (Chuva de flechas, Flecha de fogo, Flecha de gelo, Foco do caçador) e três passivas. Começamos pelas ativas. Elas precisavam funcionar num jogo idle, em que o jogador muitas vezes não está olhando, e nas duas plataformas (toque no celular, mouse e teclado no PC).

## Decisão
1. **Liberadas pelo nível do herói** (3, 6, 10 e 15), sem custo em ouro. O ouro já tem destino nos atributos; o nível vira marco com recompensa visível.
2. **Uso automático ligado por padrão**, com botão **Auto** para passar ao manual. A escolha vai para o save.
3. **Recarga zero desliga a habilidade.** A configuração padrão do Core (`SkillConfig` vazio) deixa tudo desligado, então testes e configurações antigas continuam iguais; só o `GameBalance` liga as habilidades.
4. **Botões no cabeçalho da aba de atributos**, à direita do título. Ficam sempre visíveis, sobem junto com a aba e não cobrem a luta.
5. **Teclas 1 a 4 só como atalho do PC.** Os números nos botões aparecem só no PC; o `App` lê a `PlatformInfo` e avisa a UI, que não enxerga a camada Platform (o App passou a depender de Platform).
6. **Fora do ganho offline.** A estimativa offline continua sem habilidades, para não dar mais do que o jogo daria.
7. **Efeitos com arte CC0** (Free Pixel Effects, cs5475), que pode ficar no Git.

## Motivo
- Idle pede progresso sem toque: com o automático, quem não interage não perde nada; quem quer controle guarda a Chuva ou o Foco para o chefe.
- Liberar por nível espalha novidades pelas primeiras fases (por volta de 3, 6, 10 e 15) sem mexer na economia de ouro.
- A recarga zero como "desligado" evita mais uma opção e mantém o Core neutro sem dados de balanceamento.
- O ritmo foi conferido no teste de ritmo: fase 29 em 1 h e 86 em 24 h, dentro dos limites (12–35 e 45–90).

Regra completa em [habilidades](../regras/habilidades.md).
