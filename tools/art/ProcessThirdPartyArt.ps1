# Prepara a arte de terceiros baixada em ThirdPartyArt/ para o Unity:
#  - Monstros (Orc, Ogre, Goblin, licença OGA-BY): uma folha por monstro com os quadros das
#    animações (andar, parado, golpe, dano, morte) e um manifesto .txt com célula, pés e animações.
#  - Cenários (CraftPix): camadas reduzidas e cortadas, com manifesto de paralaxe e linha dos pés.
#
# Uso (Windows PowerShell 5.1, sem instalar nada):
#   powershell -ExecutionPolicy Bypass -File tools/art/ProcessThirdPartyArt.ps1
#
# Entrada:  ThirdPartyArt/<pacote>/extracted/  (fora do Git; ver docs/regras/arte-de-terceiros.md)
# Saída:    Assets/_Project/Art/ThirdParty/OpenGameArt/Monsters/  (no Git, com crédito)
#           Assets/_Project/Art/ThirdParty/CraftPix/Backgrounds/  (fora do Git: a licença proíbe redistribuir)

$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$sources = @('ArtProcessor.cs', 'ThirdPartyArtProcessor.cs') | ForEach-Object { Join-Path $PSScriptRoot $_ }
Add-Type -ReferencedAssemblies System.Drawing -Path $sources

$packs = Join-Path $root 'ThirdPartyArt'
$art = Join-Path $root 'Assets\_Project\Art\ThirdParty'
[IdleIdleArt.ThirdPartyArtProcessor]::ProcessMonsters((Join-Path $packs 'orc-ogre-goblin\extracted'), (Join-Path $art 'OpenGameArt\Monsters'))
[IdleIdleArt.ThirdPartyArtProcessor]::ProcessBackgrounds($packs, (Join-Path $art 'CraftPix\Backgrounds'))
