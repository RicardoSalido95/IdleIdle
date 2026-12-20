# Pedido de arte para IA de imagem (GPT)

## Objetivo
Ter, pronto para copiar, o pedido de arte que substitui as imagens provisórias do jogo (arqueiro, monstros do Freepik e paisagens de baixa resolução) por arte própria, num formato que entra no jogo sem retrabalho.

## Descrição

### Como usar
1. Abra **uma conversa nova** no ChatGPT e cole primeiro o **Prompt 0 (estilo)**. Ele fixa o visual de todo o jogo.
2. Na mesma conversa, peça **uma imagem por mensagem**, na ordem: herói → ícones (monstros e cenário têm pedido próprio, ver abaixo). Sempre que a IA errar o estilo, responda "mantenha exatamente o estilo e o personagem da imagem anterior".
3. Baixe cada imagem em **PNG** e salve com o nome indicado em cada pedido.
4. Coloque tudo numa pasta (ex.: `E:\IdleIdle\ArteNova\`) e me avise. Eu recorto, importo e monto no jogo.

> **Atenção à transparência**: o GPT às vezes desenha um "xadrez" cinza fingindo transparência. Se acontecer, peça "fundo branco liso #FFFFFF". O script de preparação (`tools/art/ProcessArt.ps1`) remove o fundo branco sozinho.

---

### Prompt 0: estilo (colar primeiro)

```
Vou te pedir a arte de um jogo para celular e PC: um idle RPG 2D, visto de lado,
em que um arqueiro corre para a direita e atira em monstros que vêm da direita.
A tela é vertical (retrato) e os bonecos aparecem pequenos, então a arte precisa
ser legível de longe.

Estilo para TODAS as imagens desta conversa (arte original, não copie nenhum jogo
existente):
- Fantasia colorida e alegre, personagens "chibi" (cabeça grande, ~1/3 da altura,
  corpo curto), visual de render 3D suave ou pintura cel-shaded limpa.
- Contorno escuro fino e uniforme, cores saturadas, sombras macias.
- Luz SEMPRE vindo de cima e da esquerda.
- Vista de lado (perfil ou 3/4 de lado), câmera na altura do personagem.
- Nada de texto, logotipo, marca d'água, moldura ou assinatura.

Regras técnicas para personagens e monstros:
- Um único personagem por imagem, corpo inteiro, pés visíveis, nada cortado.
- Centralizado, com margem livre de ~10% em volta.
- Fundo TRANSPARENTE (PNG com canal alfa de verdade). Se não conseguir
  transparência, use fundo branco liso #FFFFFF, sem gradiente.
- SEM sombra no chão, sem chão, sem cenário, sem efeitos soltos em volta
  (sombra e efeitos são feitos pelo jogo).
- Partes finas (corda do arco, antenas) bem definidas, sem se misturar ao fundo.

Responda só "Entendido" e espere os pedidos.
```

---

### Prompt 1: herói (o mais importante, fazer primeiro)

Salvar como **`Hero_Idle.png`** (é a pose parada).
```
Imagem 1: o herói. Um jovem arqueiro aventureiro (pode ser menino ou menina),
roupa de couro marrom com detalhes verdes, capuz ou cabelo marcante, aljava de
flechas nas costas, arco de madeira. Corpo inteiro, de lado, VIRADO PARA A
DIREITA, em pose de tiro: arco erguido à frente, corda puxada, pernas firmes.
Quadrado 1024x1024, personagem ocupando ~85% da altura, fundo transparente.
```
Depois que gostar do herói, na mesma conversa (opcional, deixa as animações mais ricas):
```
Mesmo personagem, mesmo tamanho, mesma roupa e cores, mesmo enquadramento,
virado para a direita, fundo transparente. Faça uma imagem para cada pose:
(a) correndo, perna da frente esticada;
(b) atirando, corda solta logo após o disparo;  (c) recebendo um golpe, corpo
jogado para trás;  (d) caído / derrotado.
```
Salvar como `Hero_Run.png`, `Hero_Shoot.png`, `Hero_Hit.png`, `Hero_Down.png`. Vão para `Art/Source/Hero/` (já feito com o herói atual).

---

### Monstros e cenário
Substituídos pelo pedido único com animação em quadros: [arte-pedido-monstros-cenario.md](arte-pedido-monstros-cenario.md).

---

### Prompt 11: ícones da interface (opcional)

Um arquivo por ícone, **512×512**, fundo transparente, desenho centralizado e grosso (aparece pequeno na tela):

| Arquivo | Ícone |
|---|---|
| `IconGold.png` | Moeda de ouro brilhante |
| `IconStrength.png` | Punho ou espada (Força) |
| `IconVitality.png` | Coração vermelho (Vida) |
| `IconDefense.png` | Escudo (Defesa) |
| `IconSpeed.png` | Bota com asinha ou raio (Velocidade de ataque) |
| `Arrow.png` | Flecha de lado, apontando para a direita, comprida e fina (512×128) |

```
Próximo: ícone de interface do jogo, [ÍCONE]. 512x512, fundo transparente,
centralizado, formas simples e grossas, contorno escuro, mesmo estilo e luz
dos personagens.
```

---

### O que não é preciso pedir
Faíscas, estrelas, fumaça, rastro da flecha, números de dano, barras e sombras são **gerados pelo jogo**. A animação também: com uma imagem por personagem, o jogo já faz andar, respirar, atirar, levar golpe e morrer (ver [arte.md](arte.md)). As poses extras do herói só deixam isso mais rico.

### Boneco com ossos (fase seguinte)
O GPT não gera arquivo em camadas (`.psb`). Para animação com ossos, o boneco precisa ser separado em partes (cabeça, tronco, braços, pernas, arco), cada parte desenhada inteira. Isso é melhor feito depois, a partir do herói aprovado, num editor como Krita ou Photoshop (passo a passo em [boneco-com-ossos.md](../fluxos/boneco-com-ossos.md)).

## Onde está no código
- `tools/art/ProcessArt.ps1` / `tools/art/ArtProcessor.cs`: remove fundo branco e recorta.
- `EditorTools/TestSceneBuilder.cs`: importa `Art/Characters/Hero_{Idle,Run,Shoot,Hit,Down}.png`, `Art/Monsters/Monster1..6.png` e `Art/Backgrounds/{Meadow,Mountains,Desert}{Far,Ground}.png` pelos nomes acima; a linha dos pés de cada região está em `BiomeFeetLine`.

## Casos especiais
- **Tamanhos diferentes do pedido**: funciona, mas eu reviso a escala no mundo e a linha dos pés (`BiomeFeetLine`).
- **Chão com costura visível**: dá para corrigir espelhando as bordas, mas fica melhor pedir de novo "sem costura".
- **Personagem virado para o lado errado**: eu espelho no jogo; não precisa pedir de novo.
- **Licença**: a arte gerada substitui a folha do Freepik, e o crédito obrigatório deixa de ser necessário quando os 6 monstros forem trocados. Conferir os termos de uso da ferramenta de imagem antes de publicar.
