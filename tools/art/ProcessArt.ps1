# Prepara a arte enviada (imagens com fundo branco) para o Unity:
#  - Arqueiro: tira o fundo branco e recorta justo.
#  - Monstros: tira o fundo, separa a folha 3x2 em 6 imagens e descarta o texto de crédito.
#  - Paisagens: separa as 3 paisagens empilhadas e corta cada uma em duas camadas
#    (fundo distante e chão) para o efeito de paralaxe.
#
# Uso (Windows PowerShell 5.1, sem instalar nada):
#   powershell -ExecutionPolicy Bypass -File tools/art/ProcessArt.ps1
#
# Entrada:  Assets/_Project/Art/Source/{Archer,Landscapes,Monsters}.png  (originais, intocados)
# Saída:    Assets/_Project/Art/{Characters,Monsters,Backgrounds}/*.png
# Detalhes em docs/regras/arte.md.

$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition (Get-Content -Raw (Join-Path $PSScriptRoot 'ArtProcessor.cs'))

$src = Join-Path $root 'Assets\_Project\Art\Source'
$art = Join-Path $root 'Assets\_Project\Art'
[IdleIdleArt.ArtProcessor]::Run($src, $art)
