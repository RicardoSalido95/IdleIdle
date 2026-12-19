# Animação 2D com ossos (pacote 2D Animation)

**Data:** 2026-12-19

## Contexto
O objetivo visual é o de um idle RPG 2D em estilo anime: personagens chibi com movimento fluido, muitos efeitos de golpe e cenário em camadas. Hoje cada personagem é uma imagem só, animada por código (pose, giro em Y, achatamento) com o shader de volume. Para chegar ao movimento fluido (braço puxando a corda, cabelo e capa balançando), o desenho precisa ser dividido em partes e animado com esqueleto.

Opções avaliadas: modelo 3D de verdade, modelo 3D renderizado em sprites, e animação 2D com ossos (pacote oficial 2D Animation ou Spine, que é pago).

## Decisão
1. **Animação 2D com ossos, pelo pacote oficial `com.unity.2d.animation` (17.0.4)**, com o `com.unity.2d.psdimporter` (16.0.3) para importar a arte em camadas. Os dois vêm junto com o Unity 6.7 e são gratuitos; o 2D Animation traz junto `com.unity.2d.common` e as dependências de matemática e Burst.
2. Os bonecos continuam com o mesmo `CharacterView`: o rig fica **dentro** do filho `Visual`, com um `Animator` que recebe os mesmos eventos (`Attack`, `Hit`, `Die`, `Respawn`, `Running`).
3. Um **Animator Controller padrão** (`Art/Animation/CharacterBase.controller`, gerado pelo menu *IdleIdle → Arte*) define estados e transições; cada personagem usa um *Animator Override Controller* trocando só os clipes.
4. O movimento por código continua, com um peso (`_proceduralWeight`) que se baixa quando o rig já anima o corpo. O golpe (flash e cor), a transparência da entrada e da morte, a sombra e os efeitos de combate valem para os dois tipos de boneco.
5. O Core não muda: só Presentation e EditorTools conhecem o Animator.

## Motivo
- O estilo de referência é 2D; ossos dão o movimento fluido sem o custo de malha 3D no celular.
- Pacote oficial e gratuito, que já acompanha a versão do editor: sem custo de licença nem risco de incompatibilidade.
- O mesmo contrato de eventos serve para sprite único, boneco com ossos ou modelo 3D: trocar a arte não mexe em regra nem nos outros sistemas.
- O controller padrão evita que cada personagem novo precise reconstruir estados e transições à mão.

## Consequências
- A arte dos personagens precisa vir **em partes**, num arquivo em camadas (PSB). Importar PSB usa o pacote `com.unity.2d.psdimporter` (16.0.3, também gratuito e oficial), instalado junto.
- Rig com várias partes: o shader de volume (`Character3D`) é pensado para uma imagem inteira e não se aplica às partes; elas usam o material padrão de sprite.
- O build fica um pouco maior por causa do pacote e das dependências.
- Fluxo de criação do boneco em [boneco-com-ossos.md](../fluxos/boneco-com-ossos.md).
