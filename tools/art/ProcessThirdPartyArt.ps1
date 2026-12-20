# Prepara a arte de terceiros baixada em ThirdPartyArt/ para o Unity:
#  - Monstros (Orc, Ogre, Goblin, licença OGA-BY): uma folha por monstro com os quadros das
#    animações (andar, parado, golpe, dano, morte) e um manifesto .txt com célula, pés e animações.
#  - Cenários (CraftPix): camadas reduzidas e cortadas, com manifesto de paralaxe e linha dos pés.
#  - Herói (GandalfHardcore Archer, pixel art): copia a folha pronta e escreve o manifesto (pés e animações).
#  - Efeitos das habilidades (Free Pixel Effects, CC0): copia as folhas usadas e monta os ícones dos botões.
#
# Uso (Windows PowerShell 5.1, sem instalar nada):
#   powershell -ExecutionPolicy Bypass -File tools/art/ProcessThirdPartyArt.ps1
#
# Entrada:  ThirdPartyArt/<pacote>/extracted/  (fora do Git; ver docs/regras/arte-de-terceiros.md)
# Saída:    Assets/_Project/Art/ThirdParty/OpenGameArt/Monsters/  (no Git, com crédito)
#           Assets/_Project/Art/ThirdParty/CraftPix/Backgrounds/  (fora do Git: a licença proíbe redistribuir)
#           Assets/_Project/Art/ThirdParty/GandalfHardcore/Hero/  (fora do Git: a licença proíbe redistribuir)
#           Assets/_Project/Art/ThirdParty/FreePixelEffects/  (no Git: CC0)

$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$sources = @('ArtProcessor.cs', 'ThirdPartyArtProcessor.cs') | ForEach-Object { Join-Path $PSScriptRoot $_ }
Add-Type -ReferencedAssemblies System.Drawing -Path $sources

$packs = Join-Path $root 'ThirdPartyArt'
$art = Join-Path $root 'Assets\_Project\Art\ThirdParty'
[IdleIdleArt.ThirdPartyArtProcessor]::ProcessMonsters((Join-Path $packs 'orc-ogre-goblin\extracted'), (Join-Path $art 'OpenGameArt\Monsters'))
[IdleIdleArt.ThirdPartyArtProcessor]::ProcessBackgrounds($packs, (Join-Path $art 'CraftPix\Backgrounds'))
[IdleIdleArt.ThirdPartyArtProcessor]::ProcessHero((Join-Path $packs 'archer-gandalfhardcore\extracted'), (Join-Path $art 'GandalfHardcore\Hero'))
[IdleIdleArt.ThirdPartyArtProcessor]::ProcessEffects((Join-Path $packs 'fx-godot-free-pixel-effects\extracted\free_pixel_effects'), (Join-Path $art 'FreePixelEffects'))
