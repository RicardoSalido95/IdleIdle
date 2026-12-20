# Arte de terceiros

## Objetivo
Registrar de onde vem cada pacote de arte baixado, o que a licença permite e o que o projeto precisa cumprir (crédito, não redistribuir).

## Descrição

### Pacotes baixados (19/12/2026)
| Pacote | Fonte | Licença | Crédito obrigatório | Vai para o Git? |
|---|---|---|---|---|
| Orc, Ogre and Goblin Chibi Sprites | [OpenGameArt](https://opengameart.org/content/orc-ogre-and-goblin-chibi-sprites) (CraftPix.net) | [OGA-BY 3.0](https://opengameart.org/content/oga-by-30-faq) | **Sim**: "Orc, Ogre and Goblin Chibi Sprites por CraftPix.net (OGA-BY 3.0)" na tela de créditos | Pode (a licença permite redistribuir com crédito) |
| Free Cartoon Forest 2D Backgrounds | [itch.io](https://free-game-assets.itch.io/free-cartoon-forest-2d-backgrounds) / [CraftPix](https://craftpix.net/freebies/free-cartoon-forest-game-backgrounds/) | [CraftPix Freebie](https://craftpix.net/file-licenses/) | Não (é bem-vindo) | **Não** |
| Free Scrolling Desert Backgrounds | [itch.io](https://free-game-assets.itch.io/free-scrolling-desert-backgrounds) / CraftPix | CraftPix Freebie | Não | **Não** |
| Free Parallax 2D Backgrounds | [itch.io](https://free-game-assets.itch.io/free-parallax-2d-backgrounds) / CraftPix | CraftPix Freebie | Não | **Não** |
| FREE - 2D Pixel Art Archer Character - Sidescroller (baixado em 20/12/2026) | [itch.io](https://gandalfhardcore.itch.io/pixel-art-archer-character) (GandalfHardcore) | Licença própria do autor (READ ME.txt do pacote) | Não exigido (é bem-vindo) | **Não** |
| Rpg Miniatures: The Archer (baixado em 20/12/2026, não usado) | [itch.io](https://ivoryred.itch.io/rpg-miniatures-the-archer) (IvoryRed) | [CC0](https://creativecommons.org/publicdomain/zero/1.0/) | Não | Não precisa (fica só em ThirdPartyArt/) |
| Pixel Magic Sprite Effects (baixado em 20/12/2026, para habilidades futuras) | [itch.io](https://foozlecc.itch.io/pixel-magic-sprite-effects) (Foozle, arte de lordfitoi) | [CC0](https://creativecommons.org/publicdomain/zero/1.0/) | Não | Não precisa (fica só em ThirdPartyArt/fx-foozle/) |
| Free Pixel Effects (baixado em 20/12/2026) | [Godot Asset Store](https://store.godotengine.org/asset/cs5475/free-pixel-effects/) (cs5475) | [CC0](https://creativecommons.org/publicdomain/zero/1.0/) | Não | Sim (CC0): folhas usadas e ícones em `Art/ThirdParty/FreePixelEffects/`, com `LICENSE.txt` |

**GandalfHardcore Archer**, em resumo: pode usar em jogos comerciais e não comerciais e modificar. **Proibido** revender, reempacotar ou redistribuir os arquivos, usar para treinar IA, em ferramentas de jogo, NFT ou material impresso. Por isso a folha fica fora do Git, como a da CraftPix.

**CraftPix Freebie**, em resumo: uso livre em jogos pessoais e comerciais, pode modificar, pode vender o jogo. **Proibido** revender ou redistribuir os arquivos de arte (PNG, AI, EPS...), mesmo modificados, de forma que outra pessoa consiga usá-los. O repositório é **público**, por isso esses arquivos ficam fora do Git (`.gitignore`): só na máquina de quem desenvolve e dentro do build do jogo.

### Onde ficam
- `ThirdPartyArt/<pacote>/`: o zip original, a lista do conteúdo (`.list`) e a pasta `extracted/`. Fora do Git.
- Arquivos já preparados para o jogo: `Assets/_Project/Art/ThirdParty/CraftPix/Backgrounds/` e `Assets/_Project/Art/ThirdParty/GandalfHardcore/Hero/` (fora do Git) e `Assets/_Project/Art/ThirdParty/OpenGameArt/Monsters/` (no Git, com crédito).

### O que está no jogo
- **Herói**: arqueiro em pixel art 64×64 com parado (5 quadros), correr (8), atirar (11), levar golpe (5) e morrer (6). Usa a cor padrão; as outras 7 cores do pacote ficam guardadas.
- **Monstros**: Orc, Ogre e Goblin, cada um com andar, parado, golpe, dano e morte (81 quadros).
- **Cenários**: Cartoon Forest 01 (floresta), Parallax 4 (campo com castelo), Desert 2 (deserto) e Cartoon Forest 04 (floresta mágica).
- O resto dos pacotes fica guardado para usar depois: os outros 8 cenários e as animações de correr, chutar, arremessar e pular.

### O que veio
- **Orc, Ogre, Goblin**: 3 monstros chibi de lado, virados para a direita, em quadros de 900×900. Por personagem, entre outras: andar (24 quadros), parado (18), parado piscando (18), correndo (12), golpe (12), levando dano (12), morrendo (15), caindo (6), chute, arremesso, pulo e deslize. Também vêm as partes do corpo separadas.
- **Cartoon Forest**: 4 florestas 1920×1080 que emendam na horizontal, cada uma em 5 camadas (céu, enfeites do fundo, enfeites do meio, chão, frente).
- **Desert**: 4 desertos 1920×1080, cada um em 5 camadas e o fundo.
- **Parallax**: 4 cenários 1920×1080 (doces, noite com nuvens, montanha e campo com castelo), de 4 a 7 camadas.
- **GandalfHardcore Archer**: uma folha 704×320 (células de 64×64, uma animação por linha) em 8 cores, a flecha (30×5) e um texto com a licença. O arquivo do Aseprite é pago e não foi baixado.
- **Rpg Miniatures: The Archer**: folhas de 48 px de altura (parado, andar, atacar, dano, pulo, morte). O boneco tem uns 16 px e ficou pequeno demais para a tela; não foi usado.
- **Pixel Magic Sprite Effects** (Foozle): 10 efeitos em quadros 32×32, um PNG por quadro (bola de fogo, espinho de terra, explosão, ícones e outros). Guardado para as habilidades.
- **Free Pixel Effects** (cs5475): 12 explosões (fogo, gelo, ouro, veneno; 32 a 64 px), 10 faíscas de acerto e 8 explosões mágicas (arcana, fogo, sagrada, gelo, veneno), em folhas de uma linha com o mapa de quadros em JSON. **Em uso** nas [habilidades](habilidades.md): o `ProcessThirdPartyArt.ps1` copia 5 folhas (explosão de fogo e de gelo, magia sagrada, duas faíscas) para `Art/ThirdParty/FreePixelEffects/` e monta `SkillIcons.png` (quatro ícones 48×48: quadro de um efeito + flecha desenhada pelo script); o `TestSceneBuilder` fatia cada folha como pixel art (filtro Point).
- **GIF Free Pixel Effects Pack 15 – Magick Arrows** (XYEzawr, licença própria que proíbe redistribuir): o download no navegador não gerou arquivo e não foi repetido. Se for usado, segue a regra dos pacotes fora do Git.

### Verificação de segurança
Feita antes de usar qualquer arquivo:
1. Conteúdo dos zips listado sem extrair: só `.png` (750) e `.txt` (3), nenhum caminho absoluto ou com `..`.
2. Depois de extrair: os 745 arquivos conferidos pela assinatura binária (todo `.png` começa com a assinatura PNG; os `.txt` são texto puro, com links da licença e da fonte usada nas prévias).
3. Microsoft Defender (`MpCmdRun -Scan -ScanType 3`) na pasta toda: nenhuma ameaça.
   Os dois pacotes de efeitos passaram pelas mesmas checagens: só `.png`, `.txt` e, no da Godot, `.json`, `.tres` e `.md`; nenhum caminho suspeito; assinaturas PNG corretas; Defender sem ameaças.4. Arqueiros (20/12/2026): mesmos passos. Os zips só tinham `.png` e `.txt`, sem caminhos estranhos, e o Defender não achou ameaça.

## Onde está no código
- `tools/art/ProcessThirdPartyArt.ps1` + `ThirdPartyArtProcessor.cs`: monta as folhas dos monstros, copia a folha do herói e corta as camadas dos cenários, com manifestos `.txt` ([arte.md](arte.md)).
- `EditorTools/ThirdPartyArtImporter.cs`: fatia as folhas, importa as camadas (comprimidas; a pixel art do herói sem compressão e com filtro Point) e lê os manifestos.
- `EditorTools/TestSceneBuilder.cs`: escolhe quais monstros e cenários entram na cena e usa a folha do herói se ela existir.

## Casos especiais
- **Tela de créditos**: ainda não existe. Antes de publicar o jogo com os monstros do pacote OGA-BY, ela precisa mostrar o crédito da tabela acima.
- **Repositório privado no futuro**: se o repositório virar privado, os arquivos da CraftPix podem ir para o Git (continua proibido distribuí-los fora do jogo).
- **Outra máquina**: como os arquivos da CraftPix e do herói não estão no Git, quem clonar o projeto precisa baixar os pacotes pelos links acima, extrair em `ThirdPartyArt/<pacote>/extracted/` e rodar `tools/art/ProcessThirdPartyArt.ps1`. Sem isso, a cena montada usa os cenários antigos e o herói em poses soltas. Mas a cena salva no Git aponta para esses arquivos, então é preciso remontá-la (**IdleIdle → Teste → 2. Criar cena do jogo**).
