// Preparo da arte de terceiros (pacotes baixados em ThirdPartyArt/, ver docs/regras/arte-de-terceiros.md).
// Compilado junto com o ArtProcessor.cs pelo ProcessThirdPartyArt.ps1 (Add-Type): só C# 5 e System.Drawing.
//  - Monstros (Orc, Ogre, Goblin): junta os quadros de cada animação numa folha (atlas) por monstro,
//    todos os quadros na mesma célula e com os pés no mesmo ponto, e escreve um manifesto.
//  - Cenários: reduz cada camada, corta as faixas transparentes de cima e de baixo e escreve um
//    manifesto com a ordem, a paralaxe e a posição de cada camada.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;

namespace IdleIdleArt
{
    public static class ThirdPartyArtProcessor
    {
        // ---- Monstros -------------------------------------------------------------------------------

        // Nome no pacote e nome usado no jogo.
        private static readonly string[] MonsterNames = { "Orc", "Ogre", "Goblin" };

        // Animações usadas: nome no jogo e pasta no pacote. A ordem é a ordem na folha.
        private static readonly string[] ClipNames = { "Walk", "Idle", "Attack", "Hurt", "Death" };
        private static readonly string[] ClipFolders = { "Walking", "Idle", "Slashing", "Hurt", "Dying" };

        // Altura do boneco parado na folha. Na tela o monstro tem ~1,6 unidade (~220 px num celular de
        // 1080 de largura), então 240 px fica nítido sem gastar memória à toa.
        private const int MonsterIdleHeight = 240;

        // Pixels com alfa abaixo disto não contam para medir o tamanho do boneco (sombra suave da borda).
        private const int MeasureMinAlpha = 16;

        // Espaço vazio em volta de cada célula: o filtro bilinear não puxa pixels da célula vizinha.
        private const int CellPadding = 2;

        // Faixa de baixo do boneco parado usada para achar o centro dos pés.
        private const float FeetBandFraction = 0.06f;

        // Folhas até 4096 px: limite seguro em celulares atuais.
        private const int MaxSheetSize = 4096;

        public static void ProcessMonsters(string packFolder, string outFolder)
        {
            Directory.CreateDirectory(outFolder);
            for (int m = 0; m < MonsterNames.Length; m++)
            {
                ProcessMonster(packFolder, MonsterNames[m], outFolder);
            }
        }

        private static void ProcessMonster(string packFolder, string name, string outFolder)
        {
            string sequences = Path.Combine(packFolder, name + "\\PNG\\PNG Sequences");
            var files = new List<string>();
            var clipStart = new int[ClipNames.Length];
            var clipCount = new int[ClipNames.Length];
            for (int c = 0; c < ClipNames.Length; c++)
            {
                string[] frames = Directory.GetFiles(Path.Combine(sequences, ClipFolders[c]), "*.png");
                Array.Sort(frames, StringComparer.Ordinal); // ..._000, _001, ... na ordem certa
                clipStart[c] = files.Count;
                clipCount[c] = frames.Length;
                files.AddRange(frames);
            }

            // 1ª passada: caixa que contém o boneco em todos os quadros (a célula comum) e os pés no
            // primeiro quadro parado. Lê um quadro por vez para não segurar centenas de imagens 900×900.
            Rectangle union = Rectangle.Empty;
            Rectangle idleBox = Rectangle.Empty;
            int feetX = 0;
            int idleFirst = clipStart[Array.IndexOf(ClipNames, "Idle")];
            for (int i = 0; i < files.Count; i++)
            {
                Image32 frame = Image32.Load(files[i]);
                Rectangle box = AlphaBounds(frame, MeasureMinAlpha);
                union = union.IsEmpty ? box : Rectangle.Union(union, box);
                if (i == idleFirst)
                {
                    idleBox = box;
                    feetX = FeetCenter(frame, box);
                }
            }

            // Pés no meio da célula na horizontal: célula simétrica em volta de feetX.
            int half = Math.Max(feetX - union.Left, union.Right - feetX);
            var cellSource = new Rectangle(feetX - half, union.Top, half * 2, union.Height);
            float scale = MonsterIdleHeight / (float)idleBox.Height;
            int cellW = (int)Math.Ceiling(cellSource.Width * scale) + CellPadding * 2;
            int cellH = (int)Math.Ceiling(cellSource.Height * scale) + CellPadding * 2;

            // Colunas para a folha ficar perto de quadrada.
            int columns = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(files.Count * cellH / (double)cellW)));
            int rows = (files.Count + columns - 1) / columns;
            int sheetW = RoundUp4(columns * cellW);
            int sheetH = RoundUp4(rows * cellH);
            if (sheetW > MaxSheetSize || sheetH > MaxSheetSize)
            {
                throw new InvalidOperationException(name + ": folha " + sheetW + "x" + sheetH + " passa de " + MaxSheetSize);
            }

            // 2ª passada: recorta a célula de cada quadro, reduz e cola na folha.
            var sheet = new Image32 { Width = sheetW, Height = sheetH, Pixels = new int[sheetW * sheetH] };
            for (int i = 0; i < files.Count; i++)
            {
                Image32 cell = Image32.Load(files[i]).CropPadded(cellSource).Scale(scale);
                Paste(sheet, cell, (i % columns) * cellW + CellPadding, (i / columns) * cellH + CellPadding);
            }

            sheet.Save(Path.Combine(outFolder, name + ".png"));

            // Pés: meio da célula em X; em Y, a base do boneco parado (a morte pode descer um pouco mais).
            float pivotY = (cellH - CellPadding - (idleBox.Bottom - cellSource.Top) * scale) / cellH;
            var manifest = new StringBuilder();
            manifest.AppendLine("# Folha de " + name + " gerada por tools/art/ProcessThirdPartyArt.ps1. Não editar à mão.");
            manifest.AppendLine("cell " + cellW + " " + cellH + " " + columns);
            manifest.AppendLine("pivot 0.5 " + F(pivotY));
            manifest.AppendLine("idleHeight " + MonsterIdleHeight);
            for (int c = 0; c < ClipNames.Length; c++)
            {
                manifest.AppendLine("clip " + ClipNames[c] + " " + clipStart[c] + " " + clipCount[c]);
            }

            File.WriteAllText(Path.Combine(outFolder, name + ".txt"), manifest.ToString());
            Console.WriteLine(name + ": " + files.Count + " quadros, célula " + cellW + "x" + cellH + ", folha " + sheetW + "x" + sheetH);
        }

        // ---- Herói (GandalfHardcore Archer, pixel art) ---------------------------------------------

        // A folha do pacote já vem pronta: células de 64×64, uma animação por linha, na ordem abaixo.
        // Só copiamos a folha e escrevemos o manifesto (com os pés e as animações medidos na imagem).
        private const int HeroCellSize = 64;
        private static readonly string[] HeroClipNames = { "Idle", "Shoot", "Run", "Hit", "Death" };
        private const string HeroSheetFile = "GandalfHardcore Archer\\GandalfHardcore Archer sheet.png";

        public static void ProcessHero(string packFolder, string outFolder)
        {
            Directory.CreateDirectory(outFolder);
            Image32 sheet = Image32.Load(Path.Combine(packFolder, HeroSheetFile));
            int columns = sheet.Width / HeroCellSize;
            if (sheet.Height / HeroCellSize < HeroClipNames.Length)
            {
                throw new InvalidOperationException("Herói: a folha tem menos linhas que animações");
            }

            // Pés e altura medidos no primeiro quadro parado.
            Rectangle idleBox = AlphaBounds(sheet.Crop(new Rectangle(0, 0, HeroCellSize, HeroCellSize)), MeasureMinAlpha);
            int feetX = FeetCenter(sheet.Crop(new Rectangle(0, 0, HeroCellSize, HeroCellSize)), idleBox);
            var manifest = new StringBuilder();
            manifest.AppendLine("# Folha do herói gerada por tools/art/ProcessThirdPartyArt.ps1. Não editar à mão.");
            manifest.AppendLine("cell " + HeroCellSize + " " + HeroCellSize + " " + columns);
            manifest.AppendLine("pivot " + F((feetX + 0.5f) / HeroCellSize) + " " + F((HeroCellSize - idleBox.Bottom) / (float)HeroCellSize));
            manifest.AppendLine("idleHeight " + idleBox.Height);
            for (int row = 0; row < HeroClipNames.Length; row++)
            {
                manifest.AppendLine("clip " + HeroClipNames[row] + " " + row * columns + " " + FilledCells(sheet, row, columns));
            }

            sheet.Save(Path.Combine(outFolder, "Hero.png"));
            File.WriteAllText(Path.Combine(outFolder, "Hero.txt"), manifest.ToString());
            Console.WriteLine("Herói: folha " + sheet.Width + "x" + sheet.Height + ", altura parado " + idleBox.Height + " px");
        }

        // Quadros de uma linha: células com desenho, da esquerda até a primeira vazia.
        private static int FilledCells(Image32 sheet, int row, int columns)
        {
            int count = 0;
            while (count < columns)
            {
                var cell = new Rectangle(count * HeroCellSize, row * HeroCellSize, HeroCellSize, HeroCellSize);
                if (!HasPixels(sheet.Crop(cell)))
                {
                    break;
                }

                count++;
            }

            return count;
        }

        private static bool HasPixels(Image32 image)
        {
            for (int i = 0; i < image.Pixels.Length; i++)
            {
                if (Alpha(image.Pixels[i]) >= MeasureMinAlpha)
                {
                    return true;
                }
            }

            return false;
        }

        private static int FeetCenter(Image32 image, Rectangle box)
        {
            int bandTop = box.Bottom - Math.Max(1, (int)(box.Height * FeetBandFraction));
            long sum = 0;
            int count = 0;
            for (int y = bandTop; y < box.Bottom; y++)
            {
                for (int x = box.Left; x < box.Right; x++)
                {
                    if (Alpha(image.Pixels[y * image.Width + x]) >= MeasureMinAlpha)
                    {
                        sum += x;
                        count++;
                    }
                }
            }

            return count > 0 ? (int)(sum / count) : box.Left + box.Width / 2;
        }

        // ---- Cenários -------------------------------------------------------------------------------

        private sealed class BiomeSource
        {
            public string Name;
            public string Folder;
            public string[] Layers;   // do fundo para a frente; a última é o chão onde os bonecos pisam
            public float[] Parallax;  // 0 = parado com a câmera, 1 = anda junto com o chão
        }

        // Fração do tamanho original. 1920×1080 vira 1440×810: na tela a imagem tem ~1200 px de altura
        // num celular, e a arte cartunesca aguenta bem; economiza 44% de memória.
        private const float BackgroundScale = 0.75f;

        // Linha dos pés: primeira linha (de cima) da camada do chão com ao menos esta fração opaca.
        private const float FeetRowCoverage = 0.9f;
        private const int OpaqueAlpha = 200;

        // Pés um pouco abaixo da borda do chão (a borda tem grama e enfeites).
        private const float FeetBelowEdge = 0.012f;

        // Diferença média (0 a 255) entre a borda esquerda e a direita acima da qual a imagem não emenda
        // sozinha e precisa ser espelhada.
        private const float SeamMaxDifference = 24f;

        private static BiomeSource[] Biomes(string root)
        {
            string forest = Path.Combine(root, "cartoon-forest\\extracted\\PNG");
            string desert = Path.Combine(root, "desert\\extracted");
            string parallax = Path.Combine(root, "parallax\\extracted");
            return new[]
            {
                new BiomeSource
                {
                    Name = "Forest",
                    Folder = Path.Combine(forest, "Cartoon_Forest_BG_01\\Layers"),
                    Layers = new[] { "Sky", "BG_Decor", "Middle_Decor", "Foreground", "Ground" },
                    Parallax = new[] { 0f, 0.15f, 0.35f, 0.7f, 1f },
                },
                new BiomeSource
                {
                    Name = "Castle",
                    Folder = Path.Combine(parallax, "platformer_background_4\\Layers"),
                    Layers = new[] { "layer07_Sky", "layer06_Rocks", "layer05_Hills", "layer04_Clouds", "layer03_Hills_Castle", "layer02_Trees_rocks", "layer01_Ground" },
                    Parallax = new[] { 0f, 0.08f, 0.2f, 0.12f, 0.35f, 0.7f, 1f },
                },
                new BiomeSource
                {
                    Name = "Desert",
                    Folder = Path.Combine(desert, "2"),
                    Layers = new[] { "1", "2", "3", "4", "5" },
                    Parallax = new[] { 0f, 0.15f, 0.45f, 0.75f, 1f },
                },
                new BiomeSource
                {
                    Name = "MagicForest",
                    Folder = Path.Combine(forest, "Cartoon_Forest_BG_04\\Layers"),
                    Layers = new[] { "Sky", "BG_Decor", "Middle_Decor", "Foreground", "Ground" },
                    Parallax = new[] { 0f, 0.15f, 0.35f, 0.7f, 1f },
                },
            };
        }

        public static void ProcessBackgrounds(string thirdPartyRoot, string outFolder)
        {
            Directory.CreateDirectory(outFolder);
            var index = new StringBuilder();
            index.AppendLine("# Cenários gerados por tools/art/ProcessThirdPartyArt.ps1, na ordem do jogo. Não editar à mão.");
            foreach (BiomeSource biome in Biomes(thirdPartyRoot))
            {
                ProcessBiome(biome, outFolder);
                index.AppendLine(biome.Name);
            }

            File.WriteAllText(Path.Combine(outFolder, "Biomes.txt"), index.ToString());
        }

        private static void ProcessBiome(BiomeSource biome, string outFolder)
        {
            var manifest = new StringBuilder();
            manifest.AppendLine("# Camadas de " + biome.Name + " (do fundo para a frente). Não editar à mão.");
            manifest.AppendLine("# layer <arquivo> <paralaxe> <topo> (topo = fração da altura da imagem inteira, de cima)");
            int fullHeight = 0;
            float seam = 0f;
            float feetLine = 1f;
            for (int i = 0; i < biome.Layers.Length; i++)
            {
                Image32 layer = Image32.Load(Path.Combine(biome.Folder, biome.Layers[i] + ".png")).Scale(BackgroundScale);
                fullHeight = layer.Height;
                seam = Math.Max(seam, SeamDifference(layer));
                if (i == biome.Layers.Length - 1)
                {
                    feetLine = Math.Min(1f, FeetLine(layer) + FeetBelowEdge);
                }

                // Corta as linhas vazias de cima e de baixo (camadas de enfeite ocupam só uma faixa).
                int top, bottom;
                RowRange(layer, out top, out bottom);
                int height = Math.Min(layer.Height - top, RoundUp4(bottom - top));
                bottom = top + height;
                if (bottom > layer.Height)
                {
                    top = Math.Max(0, layer.Height - height);
                }

                string file = biome.Name + "_" + i + ".png";
                layer.Crop(new Rectangle(0, top, layer.Width, height)).Save(Path.Combine(outFolder, file));
                manifest.AppendLine("layer " + file + " " + F(biome.Parallax[i]) + " " + F(top / (float)layer.Height));
            }

            bool mirror = seam > SeamMaxDifference;
            manifest.AppendLine("height " + fullHeight);
            manifest.AppendLine("feet " + F(feetLine));
            manifest.AppendLine("mirror " + (mirror ? 1 : 0));
            File.WriteAllText(Path.Combine(outFolder, biome.Name + ".txt"), manifest.ToString());
            Console.WriteLine(biome.Name + ": " + biome.Layers.Length + " camadas, pés em " + F(feetLine) + ", emenda " + F(seam) + (mirror ? " (espelhar)" : ""));
        }

        private static float FeetLine(Image32 ground)
        {
            int need = (int)(ground.Width * FeetRowCoverage);
            for (int y = 0; y < ground.Height; y++)
            {
                int opaque = 0;
                for (int x = 0; x < ground.Width; x++)
                {
                    if (Alpha(ground.Pixels[y * ground.Width + x]) >= OpaqueAlpha)
                    {
                        opaque++;
                    }
                }

                if (opaque >= need)
                {
                    return y / (float)ground.Height;
                }
            }

            return 1f;
        }

        // Diferença média entre a primeira e a última coluna (cor pesada pela opacidade).
        private static float SeamDifference(Image32 image)
        {
            double sum = 0;
            int w = image.Width;
            for (int y = 0; y < image.Height; y++)
            {
                int a = image.Pixels[y * w];
                int b = image.Pixels[y * w + w - 1];
                for (int shift = 0; shift < 32; shift += 8)
                {
                    sum += Math.Abs(((a >> shift) & 0xFF) - ((b >> shift) & 0xFF));
                }
            }

            return (float)(sum / (image.Height * 4.0));
        }

        private static void RowRange(Image32 image, out int top, out int bottom)
        {
            top = image.Height;
            bottom = 0;
            for (int y = 0; y < image.Height; y++)
            {
                for (int x = 0; x < image.Width; x++)
                {
                    if (Alpha(image.Pixels[y * image.Width + x]) > 0)
                    {
                        top = Math.Min(top, y);
                        bottom = y + 1;
                        break;
                    }
                }
            }

            if (bottom <= top)
            {
                top = 0;
                bottom = image.Height;
            }
        }

        // ---- Utilidades -----------------------------------------------------------------------------

        private static Rectangle AlphaBounds(Image32 image, int minAlpha)
        {
            int left = image.Width, top = image.Height, right = 0, bottom = 0;
            for (int y = 0; y < image.Height; y++)
            {
                for (int x = 0; x < image.Width; x++)
                {
                    if (Alpha(image.Pixels[y * image.Width + x]) >= minAlpha)
                    {
                        left = Math.Min(left, x);
                        right = Math.Max(right, x + 1);
                        top = Math.Min(top, y);
                        bottom = Math.Max(bottom, y + 1);
                    }
                }
            }

            return right > left ? Rectangle.FromLTRB(left, top, right, bottom) : new Rectangle(0, 0, image.Width, image.Height);
        }

        private static void Paste(Image32 target, Image32 source, int left, int top)
        {
            for (int y = 0; y < source.Height; y++)
            {
                int ty = top + y;
                if (ty < 0 || ty >= target.Height)
                {
                    continue;
                }

                int width = Math.Min(source.Width, target.Width - left);
                Array.Copy(source.Pixels, y * source.Width, target.Pixels, ty * target.Width + left, width);
            }
        }

        private static int Alpha(int argb)
        {
            return (argb >> 24) & 0xFF;
        }

        private static int RoundUp4(int value)
        {
            return (value + 3) & ~3;
        }

        private static string F(float value)
        {
            return value.ToString("0.####", CultureInfo.InvariantCulture);
        }

        // ---- Efeitos das habilidades (Free Pixel Effects, cs5475, CC0) ------------------------------

        // Folhas usadas: caminho no pacote e nome no jogo. Cada folha é uma linha de quadros quadrados
        // (largura do quadro = altura da folha), então o Unity fatia só com a altura.
        private static readonly string[] EffectSources =
        {
            "explosions/explosion-fire-48-a.png", "explosions/explosion-frost-48.png", "magic/magic-holy-48.png",
            "hit-sparks/hit-spark-32-a.png", "hit-sparks/hit-spark-fire-24.png",
        };

        private static readonly string[] EffectNames = { "FireExplosion", "FrostExplosion", "HolyBurst", "HitSpark", "BurnSpark" };

        // Quadro de cada efeito usado de fundo no ícone (o momento mais cheio da animação).
        private const int IconFireFrame = 3;
        private const int IconFrostFrame = 3;
        private const int IconHolyFrame = 4;
        private const int IconSize = 48;

        // Cores da flecha desenhada nos ícones (madeira, ponta de metal, penas).
        private static readonly int ArrowShaft = Color.FromArgb(255, 150, 98, 52).ToArgb();
        private static readonly int ArrowShaftDark = Color.FromArgb(255, 92, 58, 30).ToArgb();
        private static readonly int ArrowTip = Color.FromArgb(255, 226, 230, 238).ToArgb();
        private static readonly int ArrowFeather = Color.FromArgb(255, 236, 236, 236).ToArgb();
        private static readonly int ArrowFeatherRed = Color.FromArgb(255, 200, 54, 48).ToArgb();

        // Copia as folhas dos efeitos e monta SkillIcons.png: quatro ícones 48×48 lado a lado, na ordem
        // das habilidades (Chuva de flechas, Flecha de fogo, Flecha de gelo, Foco do caçador).
        public static void ProcessEffects(string packFolder, string outFolder)
        {
            Directory.CreateDirectory(outFolder);
            var sheets = new Image32[EffectSources.Length];
            for (int i = 0; i < EffectSources.Length; i++)
            {
                sheets[i] = Image32.Load(Path.Combine(packFolder, EffectSources[i]));
                if (sheets[i].Width % sheets[i].Height != 0)
                {
                    throw new InvalidOperationException("Efeito " + EffectSources[i] + ": quadros não são quadrados");
                }

                sheets[i].Save(Path.Combine(outFolder, EffectNames[i] + ".png"));
            }

            var icons = new Image32 { Width = IconSize * 4, Height = IconSize, Pixels = new int[IconSize * 4 * IconSize] };
            DrawRainIcon(icons, 0);
            DrawEffectIcon(icons, 1, Frame(sheets[0], IconFireFrame));
            DrawEffectIcon(icons, 2, Frame(sheets[1], IconFrostFrame));
            DrawEffectIcon(icons, 3, Frame(sheets[2], IconHolyFrame));
            icons.Save(Path.Combine(outFolder, "SkillIcons.png"));

            File.Copy(Path.Combine(packFolder, "LICENSE.txt"), Path.Combine(outFolder, "LICENSE.txt"), true);
            Console.WriteLine("Efeitos: " + EffectSources.Length + " folhas e 4 ícones de habilidade");
        }

        private static Image32 Frame(Image32 sheet, int index)
        {
            int size = sheet.Height;
            return sheet.Crop(new Rectangle(index * size, 0, size, size));
        }

        // Ícone = quadro do efeito ao fundo e uma flecha na diagonal por cima, apontando para cima.
        private static void DrawEffectIcon(Image32 icons, int cell, Image32 background)
        {
            Paste(icons, background, cell * IconSize, 0);
            DrawArrow(icons, cell * IconSize + 8, IconSize - 9, 1, -1, 30);
        }

        // Chuva: três flechas caindo para a direita, em alturas diferentes.
        private static void DrawRainIcon(Image32 icons, int cell)
        {
            int left = cell * IconSize;
            // Caudas em diagonais diferentes (y − x = 0, −14 e +14) para as três não se sobreporem.
            DrawArrow(icons, left + 4, 4, 1, 1, 22);
            DrawArrow(icons, left + 18, 4, 1, 1, 16);
            DrawArrow(icons, left + 2, 16, 1, 1, 16);
        }

        // Flecha de pixel na diagonal: penas na cauda, haste de 2 px (clara em cima, escura embaixo) e
        // ponta de metal em triângulo. (dx, dy) é a direção, ±1 em cada eixo.
        private static void DrawArrow(Image32 image, int tailX, int tailY, int dx, int dy, int length)
        {
            for (int i = 0; i < length; i++)
            {
                int x = tailX + i * dx;
                int y = tailY + i * dy;
                bool feather = i < 4;
                SetPixel(image, x, y, feather ? (i % 2 == 0 ? ArrowFeatherRed : ArrowFeather) : ArrowShaft);
                SetPixel(image, x, y + 1, feather ? ArrowFeather : ArrowShaftDark);
                if (feather)
                {
                    SetPixel(image, x - dx, y + 1, ArrowFeatherRed);
                }
            }

            int tipX = tailX + length * dx;
            int tipY = tailY + length * dy;
            for (int i = 0; i < 4; i++)
            {
                SetPixel(image, tipX + i * dx, tipY + i * dy, ArrowTip);
                SetPixel(image, tipX + i * dx, tipY + i * dy + 1, ArrowTip);
            }

            SetPixel(image, tipX - dx, tipY + 2 * dy, ArrowTip);
            SetPixel(image, tipX + 2 * dx, tipY - dy, ArrowTip);
        }

        private static void SetPixel(Image32 image, int x, int y, int argb)
        {
            if (x >= 0 && x < image.Width && y >= 0 && y < image.Height)
            {
                image.Pixels[y * image.Width + x] = argb;
            }
        }
    }
}
