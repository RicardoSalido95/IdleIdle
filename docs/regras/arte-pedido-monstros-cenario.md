# Pedido de arte: monstros e cenário animados (GPT)

## Objetivo
Um prompt único que pede à IA de imagem **todas** as imagens dos monstros e do cenário, com quadros suficientes para uma animação fluida. O formato é fixo para o jogo recortar e montar sem retrabalho.

## Descrição

### Como usar
1. Abra **uma conversa nova** no ChatGPT e mande primeiro **uma imagem do herói** (`Assets/_Project/Art/Source/Hero/Hero_Idle.png`). Ela é a referência de estilo.
2. Cole o **prompt único** abaixo, inteiro.
3. A IA gera **uma imagem por mensagem**, sempre dizendo o nome do arquivo. Você responde **"próxima"** para seguir, ou **"refaça"** quando não ficar bom.
4. Salve cada imagem em PNG com o nome que a IA disser, numa pasta como `E:\IdleIdle\ArteNova\`, e me avise. Pode mandar aos poucos, por exemplo um monstro de cada vez.

São **51 imagens**: 30 dos monstros e 21 do cenário. Dá para parar no meio e continuar na mesma conversa; se ela ficar longa demais, abra outra e cole o prompt de novo, com a imagem de referência do monstro em que parou.

### Por que folhas de quadros
A IA mantém o personagem mais parecido quando desenha vários quadros **na mesma imagem**. Por isso cada ação vem numa folha de **6 quadros** (grade 3×2, células de 512×512). Eu recorto cada célula, alinho os pés e toco os quadros em sequência. Por cima, o jogo continua somando o movimento por código (pulinho, achatar, tremida, sombra, efeitos). Isso disfarça pequenas diferenças entre quadros e deixa tudo mais suave.

| Por monstro | Quadros | Animação no jogo |
|---|---|---|
| Referência | 1 | Modelo para as folhas (não aparece no jogo) |
| Mover | 6 | Laço enquanto anda/voa (~10 quadros/s) |
| Ataque | 6 | Uma vez por golpe: preparar → golpear → voltar |
| Parado + golpe | 4 + 2 | Laço parado; os 2 últimos quando leva dano |
| Morte | 6 | Uma vez, termina sumindo |

O cenário ganha **6 camadas** por região (mais camadas = paralaxe mais profunda e fluida), além de nuvens e enfeites soltos que o jogo move sozinho.

---

### Prompt único (copiar tudo)

````
Você vai produzir toda a arte de monstros e cenário de um jogo idle RPG 2D para
celular e PC, visto de lado: um arqueiro corre para a direita e atira em monstros
que vêm da direita. Tela vertical (retrato); os bonecos aparecem pequenos.

A imagem que enviei é o herói: use-a como referência de ESTILO para tudo.
Arte 100% original, sem copiar personagens ou visual de jogos existentes.

=== ESTILO (todas as imagens) ===
- Fantasia colorida e alegre, personagens chibi fofos, cel-shading limpo.
- Contorno escuro fino e uniforme, cores saturadas, sombras macias.
- Luz SEMPRE vindo de cima e da esquerda.
- Vista de lado. Sem texto, logotipo, marca d'água, moldura ou assinatura.

=== REGRAS DAS FOLHAS DE QUADROS (monstros) ===
- Imagem 1536x1024, grade invisível de 3 colunas x 2 linhas, células de 512x512.
  Ordem de leitura: linha de cima da esquerda para a direita, depois a de baixo.
- Um quadro por célula, o MESMO monstro, MESMO tamanho, MESMAS cores e detalhes
  em todas as células. Nada atravessa a borda da célula.
- Monstros VIRADOS PARA A ESQUERDA (andam em direção ao herói).
- Pés sempre na mesma linha: 450 px do topo da célula, corpo centralizado na
  horizontal. (Monstro voador: centro do corpo a 256 px do topo.)
- Monstro ocupando ~70% da altura da célula nos quadros em pé.
- Fundo TRANSPARENTE de verdade (sem xadrez desenhado). Se não conseguir,
  fundo branco liso #FFFFFF. Sem linhas de grade, sem chão, sem sombra no chão,
  sem cenário, sem efeitos soltos (o jogo faz sombra, faíscas e fumaça).
- Movimento contínuo: cada quadro é o passo seguinte do anterior; num laço, o
  último quadro emenda no primeiro.

=== REGRAS DO CENÁRIO ===
- Camadas emendáveis na horizontal (a borda esquerda encaixa perfeitamente na
  direita, sem costura), exceto o céu.
- Onde dito "transparente", é transparente de verdade (PNG com alfa).
- Sem personagens. Camadas mais distantes: mais claras, menos saturadas e
  menos detalhadas (dão profundidade).

=== COMO TRABALHAR ===
Gere UMA imagem por mensagem, na ordem da lista. Antes de cada imagem escreva só
o nome do arquivo (ex.: "Monster1_Ref.png"). Depois espere eu dizer "próxima"
(segue) ou "refaça" (gera de novo a mesma). Nas folhas de quadros, mantenha o
monstro idêntico à sua imagem _Ref.

=== MONSTROS (2 por região) ===
1 Campo   - Geleia verde-limão redonda, olhos grandes, dois dentinhos. Baixa e
            larga. Anda quicando. Ataque: pula e cai esmagando para frente.
2 Campo   - Cogumelo com chapéu vermelho de bolinhas brancas, pernas curtas,
            cara zangada. Anda bamboleando. Ataque: cabeçada com o chapéu.
3 Montanha- Golem de pedra cinza-azulado, braços grossos, cristais roxos nos
            ombros. O mais alto. Anda pesado. Ataque: soco de cima para baixo.
4 Montanha- Morcego-coruja roxo, VOADOR (asas, pés soltos no ar), olhos
            amarelos. Bate asas. Ataque: mergulho com mordida.
5 Deserto - Escorpião de areia laranja, pinças grandes, ferrão erguido.
            Comprido e baixo. Anda rápido. Ataque: ferroada para frente.
6 Deserto - Cacto vivo com braços, flor rosa na cabeça, sorriso de espinhos.
            Anda saltitando. Ataque: chicotada com o braço espinhoso.

Para CADA monstro N (1 a 6), nesta ordem:
a) MonsterN_Ref.png - 1024x1024, o monstro inteiro, parado de lado, virado
   para a esquerda, centralizado, fundo transparente. É o modelo.
b) MonsterN_Move.png - folha 3x2: ciclo completo de andar (voador: bater
   asas) em 6 quadros, em laço perfeito.
c) MonsterN_Attack.png - folha 3x2: 1-2 preparando (recua, carrega), 3 golpe
   no ponto máximo (avançado para a esquerda), 4 impacto, 5-6 voltando à pose
   normal.
d) MonsterN_IdleHit.png - folha 3x2: quadros 1-4 parado respirando, em laço
   suave; quadros 5-6 levando um golpe vindo da esquerda (5 tranco forte para
   trás com olhos fechados, 6 se recuperando).
e) MonsterN_Death.png - folha 3x2: 1 golpe final, 2 cambaleia, 3 caindo,
   4 no chão, 5 desfazendo-se em brilhos, 6 quase sumido (só brilhos fracos).
   Fofo, sem sangue.

=== CENÁRIO (3 regiões) ===
Regiões:
- Meadow (Campo): campo verde ensolarado, colinas suaves, flores, céu azul
  com nuvens fofas; chão de grama sobre terra marrom.
- Mountains (Montanhas): montanhas com neve no pico, pinheiros, fim de tarde
  alaranjado; chão de pedra e grama rala.
- Desert (Deserto): dunas douradas, ruínas antigas ao longe, céu quente;
  chão de areia com pedras e pequenos ossos.

Para CADA região R (Meadow, Mountains, Desert), nesta ordem:
a) R_Sky.png - 1024x1536 (vertical), só o céu: degradê, sol ou luz, poucas
   nuvens bem distantes. Sem transparência. Não precisa emendar.
b) R_Far.png - 1536x1024, SEM COSTURA: silhueta mais distante (montanhas,
   dunas, ruínas), ocupando a metade de baixo; acima, transparente.
c) R_Mid.png - 1536x1024, SEM COSTURA: colinas e árvores a meia distância,
   ocupando o terço de baixo; acima, transparente.
d) R_Near.png - 1536x1024, SEM COSTURA: arbustos, árvores ou pedras próximas,
   atrás dos personagens, ocupando o quarto de baixo; acima, transparente.
e) R_Ground.png - 1536x1024, SEM COSTURA: o chão onde os personagens pisam,
   visto de lado. A superfície de pisar é uma linha RETA e plana a 40% do topo
   em toda a largura. Acima dela, só tufos de grama/pedrinhas e transparente;
   abaixo, corte de terra/rocha com camadas até a borda de baixo.
f) R_Front.png - 1536x1024, SEM COSTURA, quase toda transparente: só alguns
   tufos de grama, flores ou pedras grandes na borda de baixo (ficam NA FRENTE
   dos personagens), espaçados, ocupando no máximo 15% de baixo.
g) R_Props.png - folha 3x2 de células 512x512, fundo transparente, um objeto
   por célula, sem chão: células 1-2 nuvens fofas diferentes; células 3-6
   enfeites soltos da região (Campo: arbusto, flor grande, cerca, placa de
   madeira; Montanhas: pinheiro, pedra com musgo, cristal, tronco caído;
   Deserto: cacto, pedra, crânio de animal fofo, coluna quebrada).

Ordem total: Monster1 (a-e), Monster2 (a-e) ... Monster6 (a-e), depois
Meadow (a-g), Mountains (a-g), Desert (a-g). São 51 imagens.

Comece agora pela primeira: Monster1_Ref.png.
````

---

### Herói igualmente fluido (opcional, depois)
As poses atuais do herói são uma imagem cada. Para ele ficar tão fluido quanto os monstros, na mesma conversa (mandando a `Hero_Idle.png` como referência):
```
Agora o herói da imagem, no mesmo formato de folha 3x2 (células 512x512, pés a
450 px do topo da célula, fundo transparente), VIRADO PARA A DIREITA:
Hero_Run.png (corrida em laço, 6 quadros), Hero_Shoot.png (1-2 puxa a corda,
3 mira, 4 solta, 5-6 volta), Hero_IdleHit.png (1-4 parado respirando, 5-6
levando golpe vindo da direita), Hero_Down.png (1 golpe, 2 cambaleia, 3 caindo,
4-6 caído no chão, respirando de leve). Uma folha por mensagem.
```

### O que acontece quando as imagens chegarem
- O script de preparação recorta as folhas célula por célula, tira restos soltos, alinha os pés pela linha de 450 px e deixa todos os quadros de um monstro na mesma escala.
- O jogo passa a tocar os quadros (laço em mover e parado; uma vez em ataque, golpe e morte) e soma por cima o movimento por código que já existe.
- O cenário passa de 2 para 6 camadas, cada uma com velocidade própria de paralaxe (céu parado; distante bem devagar; frente mais rápida que o chão). As nuvens e os enfeites são espalhados e movidos pelo jogo, sem repetição visível.
- Partes que hoje são só uma imagem, como o balanço da grama, podem ganhar vento por shader depois, sem novas imagens.

## Onde está no código
Hoje o jogo usa uma imagem por monstro (`Art/Monsters/Monster1..6.png`) e duas camadas por região (`Art/Backgrounds/{Região}{Far,Ground}.png`); ver [arte.md](arte.md). Os quadros e as camadas novas entram assim que as imagens existirem:
- `tools/art/ArtProcessor.cs`: recorte das folhas 3×2 e alinhamento.
- `Presentation/EnemyView.cs` e `CharacterView.cs`: troca de quadro por tempo.
- `Presentation/ParallaxBackground.cs` e `EditorTools/TestSceneBuilder.cs`: camadas e enfeites.

## Casos especiais
- **Quadros de tamanhos diferentes na folha**: corrijo alinhando os pés e igualando a altura nos quadros em pé. Diferença grande (outro monstro, outras cores) pede "refaça".
- **Folha com outra grade (ex.: 4 quadros, 2×3)**: dá para usar, mas me avise; o recorte espera 3 colunas × 2 linhas.
- **Xadrez cinza no lugar da transparência**: peça "fundo branco liso #FFFFFF"; o script remove o branco.
- **Costura no cenário**: corrijo misturando as bordas, mas fica melhor pedir "refaça, sem costura".
- **Tamanho da IA**: o GPT gera só 1024×1024, 1536×1024 ou 1024×1536, por isso os tamanhos acima. As camadas largas se repetem lado a lado no jogo.
- **Memória no celular**: os quadros são reduzidos e juntados em atlas na importação; são 6 monstros × 24 quadros, que cabem com folga com compressão.
