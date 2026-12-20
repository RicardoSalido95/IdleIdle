# Prepara a arte enviada (imagens com fundo branco) para o Unity:
#  - Herói: deixa só o boneco em cada pose (Idle, Run, Shoot, Hit, Down), recorta e alinha os pés.
#  - Monstros: tira o fundo, separa a folha 3x2 em 6 imagens e descarta o texto de crédito.
#  - Paisagens: separa as 3 paisagens empilhadas e corta cada uma em duas camadas
#    (fundo distante e chão) para o efeito de paralaxe.
#
# Uso (Windows PowerShell 5.1, sem instalar nada):
#   powershell -ExecutionPolicy Bypass -File tools/art/ProcessArt.ps1
#
# Entrada:  Assets/_Project/Art/Source/{Hero/Hero_*,Landscapes,Monsters}.png  (originais, intocados)
# Saída:    Assets/_Project/Art/{Characters,Monsters,Backgrounds}/*.png
# Detalhes em docs/regras/arte.md. Arte de terceiros (monstros animados, cenários em camadas): ProcessThirdPartyArt.ps1.

$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition (Get-Content -Raw (Join-Path $PSScriptRoot 'ArtProcessor.cs'))

$src = Join-Path $root 'Assets\_Project\Art\Source'
$art = Join-Path $root 'Assets\_Project\Art'
[IdleIdleArt.ArtProcessor]::Run($src, $art)
