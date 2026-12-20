// Processamento da arte enviada. Compilado na hora pelo ProcessArt.ps1 (Add-Type), por isso usa
// só C# 5 e System.Drawing (o que vem no Windows, sem instalar nada).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace IdleIdleArt
{
    public static class ArtProcessor
    {
        // Pixel com os três canais acima disto e ligado à borda da imagem é fundo branco.
        private const int BackgroundMinChannel = 228;

        // Pixels da borda do recorte mais claros que isto ficam semitransparentes (tira o halo branco).
        private const int FringeMinChannel = 150;

        // Manchas de branco puro presas dentro do desenho, a partir deste tamanho, também são fundo.
        private const int EnclosedMinChannel = 240;
        private const int EnclosedMinPixels = 1500;

        private const int CropPadding = 2;

        // Folha de monstros: 3 colunas x 2 linhas; abaixo desta fração da altura fica o texto de crédito.
        private const int MonsterColumns = 3;
        private const int MonsterRows = 2;
        private const float MonsterSheetUsableHeight = 0.93f;

        // Paisagens: linha com mais desta fração de pixels não brancos faz parte de uma paisagem.
        private const float PanelRowFill = 0.5f;
        private const int PanelMinHeight = 60;
        private const int PanelInset = 2;

        // Onde cada paisagem é cortada entre "fundo" e "chão", em fração da altura (de cima para baixo).
        // Escolhido olhando cada imagem: logo acima da faixa de grama/estrada/rocha onde os bonecos pisam.
        private static readonly float[] GroundCut = { 0.74f, 0.80f, 0.84f };
        private static readonly string[] BiomeNames = { "Meadow", "Mountains", "Desert" };

        public static void Run(string sourceFolder, string artFolder)
        {
            ProcessHero(Path.Combine(sourceFolder, "Hero"), Path.Combine(artFolder, "Characters"));
            ProcessMonsters(Path.Combine(sourceFolder, "Monsters.png"), Path.Combine(artFolder, "Monsters"));
            ProcessLandscapes(Path.Combine(sourceFolder, "Landscapes.png"), Path.Combine(artFolder, "Backgrounds"));
        }

        // ---------- Herói (poses) ----------

        // Uma imagem por pose, já com fundo transparente (geradas por IA, ver docs/regras/arte-pedido-gpt.md).
        private static readonly string[] HeroPoses = { "Idle", "Run", "Shoot", "Hit", "Down" };

        // Poses paradas em pé têm o pivô no meio dos pés (o boneco não "escorrega" ao trocar de pose); as
        // outras (correndo com um pé no ar, no ar, caído) usam o meio do desenho.
        private static readonly bool[] HeroPoseStanding = { true, false, true, false, false };

        // Altura da pose parada na imagem final. O herói ocupa ~15% da altura da tela; num celular de
        // 2400 px isso dá ~360 px, então 512 sobra nitidez sem gastar memória à toa.
        private const int HeroIdleHeight = 512;

        // Faixa de baixo do desenho (fração da altura) usada para achar o meio dos pés.
        private const float FeetBandFraction = 0.06f;

        // Só pixels mais opacos que isto formam manchas: a névoa quase invisível que a IA deixa em volta
        // ligaria os traços de efeito ao boneco.
        private const int FigureMinAlpha = 48;

        // Todas as poses usam a mesma escala (a da pose parada), para o boneco não mudar de tamanho.
        private static void ProcessHero(string folder, string outFolder)
        {
            Directory.CreateDirectory(outFolder);
            float scale = 0f;
            for (int i = 0; i < HeroPoses.Length; i++)
            {
                Image32 image = Image32.Load(Path.Combine(folder, "Hero_" + HeroPoses[i] + ".png"));
                KeepMainFigure(image);
                Rectangle box = OpaqueBounds(image, new Rectangle(0, 0, image.Width, image.Height));
                if (i == 0)
                {
                    scale = (float)HeroIdleHeight / box.Height;
                }

                int pivotX = HeroPoseStanding[i] ? FeetCenterX(image, box) : box.Left + box.Width / 2;

                // Largura simétrica em volta do pivô: assim o pivô fica em (0,5; 0) da imagem final.
                int half = Math.Max(pivotX - box.Left, box.Right - pivotX) + CropPadding;
                var area = Rectangle.FromLTRB(pivotX - half, box.Top - CropPadding, pivotX + half, box.Bottom);
                Image32 result = image.CropPadded(area).Scale(scale);
                result.Save(Path.Combine(outFolder, "Hero_" + HeroPoses[i] + ".png"));
                Console.WriteLine("Hero_" + HeroPoses[i] + ": caixa=" + box + " pivoX=" + pivotX + " saida=" + result.Width + "x" + result.Height);
            }
        }

        // Fica só o boneco: a maior mancha e os pedaços cujo centro cai dentro dela (flechas da aljava,
        // arco solto). Somem os pedaços que tocam a borda da imagem (restos cortados) e os de fora
        // (traços de velocidade), que o jogo já faz com efeitos próprios.
        private static void KeepMainFigure(Image32 image)
        {
            int[] labels;
            List<Blob> blobs = LabelBlobs(image, FigureMinAlpha, out labels);
            if (blobs.Count == 0)
            {
                throw new InvalidOperationException("Imagem sem desenho.");
            }

            Blob main = blobs[0];
            foreach (Blob blob in blobs)
            {
                if (blob.Size > main.Size)
                {
                    main = blob;
                }
            }

            var keep = new bool[blobs.Count + 1];
            foreach (Blob blob in blobs)
            {
                Rectangle b = blob.Bounds;
                bool touchesBorder = b.Left == 0 || b.Top == 0 || b.Right == image.Width || b.Bottom == image.Height;
                keep[blob.Label] = blob == main || (!touchesBorder && main.Bounds.Contains(Center(b)));
            }

            // Pixels quase transparentes ficaram sem mancha (label 0): fica só a borda suave colada no
            // boneco, o resto (névoa dos traços removidos) some.
            int w = image.Width;
            int h = image.Height;
            var cleared = new int[labels.Length];
            for (int p = 0; p < labels.Length; p++)
            {
                bool kept = labels[p] != 0 ? keep[labels[p]] : TouchesKept(labels, keep, p, w, h);
                cleared[p] = kept ? image.Pixels[p] : 0;
            }

            image.Pixels = cleared;
        }

        private static bool TouchesKept(int[] labels, bool[] keep, int p, int w, int h)
        {
            int x = p % w;
            int y = p / w;
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx;
                    int ny = y + dy;
                    if (nx >= 0 && ny >= 0 && nx < w && ny < h)
                    {
                        int label = labels[ny * w + nx];
                        if (label != 0 && keep[label])
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        // Média do X dos pixels opacos na faixa de baixo do desenho (as botas).
        private static int FeetCenterX(Image32 image, Rectangle box)
        {
            int top = box.Bottom - Math.Max(1, (int)(box.Height * FeetBandFraction));
            long sum = 0;
            int count = 0;
            for (int y = top; y < box.Bottom; y++)
            {
                for (int x = box.Left; x < box.Right; x++)
                {
                    if (Alpha(image.Pixels[y * image.Width + x]) > 128)
                    {
                        sum += x;
                        count++;
                    }
                }
            }

            return count > 0 ? (int)(sum / count) : box.Left + box.Width / 2;
        }

        // ---------- Monstros ----------

        // Os monstros não cabem certinho numa grade (pontas de um invadem a célula do outro). Por isso
        // cada monstro é o conjunto de pedaços ligados: as 6 maiores manchas são os corpos e cada
        // pedaço menor (chifre, gota) vai para o corpo mais próximo.
        private static void ProcessMonsters(string path, string outFolder)
        {
            Image32 image = Image32.Load(path);
            RemoveWhiteBackground(image);
            Directory.CreateDirectory(outFolder);

            int usableHeight = (int)(image.Height * MonsterSheetUsableHeight);
            for (int p = usableHeight * image.Width; p < image.Pixels.Length; p++)
            {
                image.Pixels[p] = 0; // texto de crédito no rodapé
            }

            int[] labels;
            List<Blob> blobs = LabelBlobs(image, 1, out labels);
            blobs.Sort((a, b) => b.Size.CompareTo(a.Size));
            int bodyCount = MonsterColumns * MonsterRows;
            if (blobs.Count < bodyCount)
            {
                throw new InvalidOperationException("Esperava " + bodyCount + " monstros, achei " + blobs.Count);
            }

            List<Blob> bodies = blobs.GetRange(0, bodyCount);
            var owner = new Dictionary<int, Blob>();
            foreach (Blob blob in blobs)
            {
                Blob body = blob.Size >= bodies[bodyCount - 1].Size ? blob : Nearest(bodies, blob);
                owner[blob.Label] = body;
                body.Bounds = Rectangle.Union(body.Bounds, blob.Bounds);
            }

            // Ordem da folha: linha (metade de cima/baixo) e depois coluna.
            int half = usableHeight / MonsterRows;
            bodies.Sort((a, b) =>
            {
                int rowA = Center(a.Bounds).Y / half;
                int rowB = Center(b.Bounds).Y / half;
                return rowA != rowB ? rowA.CompareTo(rowB) : a.Bounds.X.CompareTo(b.Bounds.X);
            });

            for (int i = 0; i < bodies.Count; i++)
            {
                Blob body = bodies[i];
                var only = new Image32 { Width = image.Width, Height = image.Height, Pixels = new int[image.Pixels.Length] };
                for (int p = 0; p < labels.Length; p++)
                {
                    Blob blobOwner;
                    if (labels[p] > 0 && owner.TryGetValue(labels[p], out blobOwner) && blobOwner == body)
                    {
                        only.Pixels[p] = image.Pixels[p];
                    }
                }

                only.Crop(Pad(body.Bounds, image)).Save(Path.Combine(outFolder, "Monster" + (i + 1) + ".png"));
                Console.WriteLine("Monster" + (i + 1) + ": " + body.Bounds);
            }
        }

        private sealed class Blob
        {
            public int Label;
            public int Size;
            public Rectangle Bounds;
        }

        // Manchas ligadas (8 vizinhos) de pixels visíveis. labels[p] = número da mancha (0 = vazio).
        private static List<Blob> LabelBlobs(Image32 image, int minAlpha, out int[] labels)
        {
            int w = image.Width;
            int h = image.Height;
            labels = new int[w * h];
            var blobs = new List<Blob>();
            var stack = new Stack<int>();
            for (int start = 0; start < labels.Length; start++)
            {
                if (labels[start] != 0 || Alpha(image.Pixels[start]) < minAlpha)
                {
                    continue;
                }

                var blob = new Blob { Label = blobs.Count + 1 };
                int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
                labels[start] = blob.Label;
                stack.Push(start);
                while (stack.Count > 0)
                {
                    int p = stack.Pop();
                    int x = p % w;
                    int y = p / w;
                    blob.Size++;
                    minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
                    minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = x + dx;
                            int ny = y + dy;
                            if (nx < 0 || ny < 0 || nx >= w || ny >= h)
                            {
                                continue;
                            }

                            int n = ny * w + nx;
                            if (labels[n] == 0 && Alpha(image.Pixels[n]) >= minAlpha)
                            {
                                labels[n] = blob.Label;
                                stack.Push(n);
                            }
                        }
                    }
                }

                blob.Bounds = Rectangle.FromLTRB(minX, minY, maxX + 1, maxY + 1);
                blobs.Add(blob);
            }

            return blobs;
        }

        private static Blob Nearest(List<Blob> bodies, Blob piece)
        {
            Blob best = bodies[0];
            long bestDistance = long.MaxValue;
            Point c = Center(piece.Bounds);
            foreach (Blob body in bodies)
            {
                // Distância do centro do pedaço até a caixa do corpo (0 se estiver dentro).
                long dx = Math.Max(0, Math.Max(body.Bounds.Left - c.X, c.X - body.Bounds.Right));
                long dy = Math.Max(0, Math.Max(body.Bounds.Top - c.Y, c.Y - body.Bounds.Bottom));
                long distance = dx * dx + dy * dy;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = body;
                }
            }

            return best;
        }

        private static Point Center(Rectangle r)
        {
            return new Point(r.X + r.Width / 2, r.Y + r.Height / 2);
        }

        private static int Alpha(int argb)
        {
            return (argb >> 24) & 255;
        }

        // ---------- Paisagens ----------

        private static void ProcessLandscapes(string path, string outFolder)
        {
            Image32 image = Image32.Load(path);
            Directory.CreateDirectory(outFolder);
            List<Rectangle> panels = FindPanels(image);
            if (panels.Count != BiomeNames.Length)
            {
                throw new InvalidOperationException("Esperava " + BiomeNames.Length + " paisagens, achei " + panels.Count);
            }

            for (int i = 0; i < panels.Count; i++)
            {
                Rectangle panel = panels[i];
                Image32 full = image.Crop(panel);
                int cut = (int)(panel.Height * GroundCut[i]);
                full.Crop(new Rectangle(0, 0, panel.Width, cut)).Save(Path.Combine(outFolder, BiomeNames[i] + "Far.png"));
                full.Crop(new Rectangle(0, cut, panel.Width, panel.Height - cut)).Save(Path.Combine(outFolder, BiomeNames[i] + "Ground.png"));
                Console.WriteLine(BiomeNames[i] + ": " + panel + " corte=" + cut);
            }
        }

        private static List<Rectangle> FindPanels(Image32 image)
        {
            var panels = new List<Rectangle>();
            int start = -1;
            for (int y = 0; y <= image.Height; y++)
            {
                bool filled = y < image.Height && RowFill(image, y) > PanelRowFill;
                if (filled && start < 0)
                {
                    start = y;
                }
                else if (!filled && start >= 0)
                {
                    if (y - start >= PanelMinHeight)
                    {
                        int left = FirstFilledColumn(image, start, y, 1);
                        int right = FirstFilledColumn(image, start, y, -1);
                        panels.Add(Rectangle.FromLTRB(left + PanelInset, start + PanelInset, right - PanelInset + 1, y - PanelInset));
                    }

                    start = -1;
                }
            }

            return panels;
        }

        private static float RowFill(Image32 image, int y)
        {
            int count = 0;
            for (int x = 0; x < image.Width; x++)
            {
                if (!IsWhite(image.Pixels[y * image.Width + x]))
                {
                    count++;
                }
            }

            return (float)count / image.Width;
        }

        // Primeira coluna (da esquerda, direction = 1, ou da direita, direction = -1) com maioria não branca.
        private static int FirstFilledColumn(Image32 image, int top, int bottom, int direction)
        {
            int x = direction > 0 ? 0 : image.Width - 1;
            for (; x >= 0 && x < image.Width; x += direction)
            {
                int count = 0;
                for (int y = top; y < bottom; y++)
                {
                    if (!IsWhite(image.Pixels[y * image.Width + x]))
                    {
                        count++;
                    }
                }

                if (count > (bottom - top) / 2)
                {
                    return x;
                }
            }

            throw new InvalidOperationException("Paisagem sem colunas preenchidas.");
        }

        // ---------- Recorte do fundo ----------

        // Inunda a partir da borda tudo que é quase branco (fundo). Partes brancas DENTRO do desenho
        // (olhos, brilhos) não são tocadas, porque não estão ligadas à borda.
        private static void RemoveWhiteBackground(Image32 image)
        {
            int w = image.Width;
            int h = image.Height;
            var background = new bool[w * h];
            var queue = new Queue<int>();
            for (int x = 0; x < w; x++)
            {
                Seed(image, background, queue, x);
                Seed(image, background, queue, (h - 1) * w + x);
            }

            for (int y = 0; y < h; y++)
            {
                Seed(image, background, queue, y * w);
                Seed(image, background, queue, y * w + w - 1);
            }

            Flood(image, background, queue, BackgroundMinChannel);

            // Fundo preso dentro do desenho (ex.: entre a corda e o arco): manchas grandes de branco
            // puro. O limite de tamanho preserva olhos e dentes, que são pequenos.
            var visited = new bool[w * h];
            for (int start = 0; start < background.Length; start++)
            {
                if (background[start] || visited[start] || MinChannel(image.Pixels[start]) < EnclosedMinChannel)
                {
                    continue;
                }

                var region = new List<int>();
                var stack = new Stack<int>();
                visited[start] = true;
                stack.Push(start);
                while (stack.Count > 0)
                {
                    int p = stack.Pop();
                    region.Add(p);
                    int x = p % w;
                    int y = p / w;
                    if (x > 0) Visit(image, background, visited, stack, p - 1);
                    if (x < w - 1) Visit(image, background, visited, stack, p + 1);
                    if (y > 0) Visit(image, background, visited, stack, p - w);
                    if (y < h - 1) Visit(image, background, visited, stack, p + w);
                }

                if (region.Count >= EnclosedMinPixels)
                {
                    foreach (int p in region)
                    {
                        background[p] = true;
                        queue.Enqueue(p);
                    }
                }
            }

            // Expande as manchas internas removidas pelo mesmo critério da borda (pega o degradê).
            Flood(image, background, queue, BackgroundMinChannel);

            for (int p = 0; p < background.Length; p++)
            {
                if (background[p])
                {
                    image.Pixels[p] = 0;
                }
                else if (TouchesBackground(background, p, w, h))
                {
                    image.Pixels[p] = Defringe(image.Pixels[p]);
                }
            }
        }

        private static void Flood(Image32 image, bool[] background, Queue<int> queue, int minChannel)
        {
            int w = image.Width;
            int h = image.Height;
            while (queue.Count > 0)
            {
                int p = queue.Dequeue();
                int x = p % w;
                int y = p / w;
                if (x > 0) Seed(image, background, queue, p - 1);
                if (x < w - 1) Seed(image, background, queue, p + 1);
                if (y > 0) Seed(image, background, queue, p - w);
                if (y < h - 1) Seed(image, background, queue, p + w);
            }
        }

        private static void Visit(Image32 image, bool[] background, bool[] visited, Stack<int> stack, int p)
        {
            if (!background[p] && !visited[p] && MinChannel(image.Pixels[p]) >= EnclosedMinChannel)
            {
                visited[p] = true;
                stack.Push(p);
            }
        }

        private static void Seed(Image32 image, bool[] background, Queue<int> queue, int p)
        {
            if (!background[p] && MinChannel(image.Pixels[p]) >= BackgroundMinChannel)
            {
                background[p] = true;
                queue.Enqueue(p);
            }
        }

        private static bool TouchesBackground(bool[] background, int p, int w, int h)
        {
            int x = p % w;
            int y = p / w;
            return (x > 0 && background[p - 1]) || (x < w - 1 && background[p + 1])
                || (y > 0 && background[p - w]) || (y < h - 1 && background[p + w]);
        }

        // Pixel de borda claro = mistura do desenho com o branco. Vira semitransparente e tem o branco
        // descontado da cor: cor = (cor - 255 x (1 - a)) / a.
        private static int Defringe(int argb)
        {
            int min = MinChannel(argb);
            if (min <= FringeMinChannel)
            {
                return argb;
            }

            float alpha = 1f - (float)(min - FringeMinChannel) / (255 - FringeMinChannel);
            alpha = Math.Max(0.15f, alpha);
            int r = Unblend((argb >> 16) & 255, alpha);
            int g = Unblend((argb >> 8) & 255, alpha);
            int b = Unblend(argb & 255, alpha);
            return ((int)(alpha * 255) << 24) | (r << 16) | (g << 8) | b;
        }

        private static int Unblend(int channel, float alpha)
        {
            float value = (channel - 255f * (1f - alpha)) / alpha;
            return (int)Math.Max(0f, Math.Min(255f, value));
        }

        private static Rectangle OpaqueBounds(Image32 image, Rectangle area)
        {
            int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
            for (int y = area.Top; y < area.Bottom; y++)
            {
                for (int x = area.Left; x < area.Right; x++)
                {
                    if (((image.Pixels[y * image.Width + x] >> 24) & 255) > 128)
                    {
                        minX = Math.Min(minX, x);
                        minY = Math.Min(minY, y);
                        maxX = Math.Max(maxX, x);
                        maxY = Math.Max(maxY, y);
                    }
                }
            }

            if (maxX < 0)
            {
                throw new InvalidOperationException("Área sem desenho: " + area);
            }

            return Rectangle.FromLTRB(minX, minY, maxX + 1, maxY + 1);
        }

        private static Rectangle Pad(Rectangle box, Image32 image)
        {
            return Rectangle.FromLTRB(
                Math.Max(0, box.Left - CropPadding),
                Math.Max(0, box.Top - CropPadding),
                Math.Min(image.Width, box.Right + CropPadding),
                Math.Min(image.Height, box.Bottom + CropPadding));
        }

        private static bool IsWhite(int argb)
        {
            return MinChannel(argb) >= BackgroundMinChannel;
        }

        private static int MinChannel(int argb)
        {
            return Math.Min((argb >> 16) & 255, Math.Min((argb >> 8) & 255, argb & 255));
        }
    }

    // Imagem em memória como array de ARGB, para ler e escrever pixels rápido (GetPixel é lento demais).
    public sealed class Image32
    {
        public int Width;
        public int Height;
        public int[] Pixels;

        public static Image32 Load(string path)
        {
            using (var source = new Bitmap(path))
            using (var bitmap = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bitmap))
                {
                    g.DrawImage(source, 0, 0, source.Width, source.Height);
                }

                var image = new Image32 { Width = bitmap.Width, Height = bitmap.Height, Pixels = new int[bitmap.Width * bitmap.Height] };
                BitmapData data = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                for (int y = 0; y < image.Height; y++)
                {
                    Marshal.Copy(IntPtr.Add(data.Scan0, y * data.Stride), image.Pixels, y * image.Width, image.Width);
                }

                bitmap.UnlockBits(data);
                return image;
            }
        }

        public Image32 Crop(Rectangle area)
        {
            var result = new Image32 { Width = area.Width, Height = area.Height, Pixels = new int[area.Width * area.Height] };
            for (int y = 0; y < area.Height; y++)
            {
                Array.Copy(Pixels, (area.Top + y) * Width + area.Left, result.Pixels, y * area.Width, area.Width);
            }

            return result;
        }

        // Como Crop, mas a área pode passar da imagem: o que fica fora vira transparente.
        public Image32 CropPadded(Rectangle area)
        {
            var result = new Image32 { Width = area.Width, Height = area.Height, Pixels = new int[area.Width * area.Height] };
            for (int y = 0; y < area.Height; y++)
            {
                int sy = area.Top + y;
                if (sy < 0 || sy >= Height)
                {
                    continue;
                }

                for (int x = 0; x < area.Width; x++)
                {
                    int sx = area.Left + x;
                    if (sx >= 0 && sx < Width)
                    {
                        result.Pixels[y * area.Width + x] = Pixels[sy * Width + sx];
                    }
                }
            }

            return result;
        }

        // Redimensiona com bicúbico de alta qualidade. TileFlipXY evita a borda escura que o GDI+
        // puxa de fora da imagem ao interpolar os pixels da beirada.
        public Image32 Scale(float factor)
        {
            int width = Math.Max(1, (int)Math.Round(Width * factor));
            int height = Math.Max(1, (int)Math.Round(Height * factor));
            using (Bitmap source = ToBitmap())
            using (var target = new Bitmap(width, height, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(target))
                using (var attributes = new ImageAttributes())
                {
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                    g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                    attributes.SetWrapMode(System.Drawing.Drawing2D.WrapMode.TileFlipXY);
                    g.DrawImage(source, new Rectangle(0, 0, width, height), 0, 0, Width, Height, GraphicsUnit.Pixel, attributes);
                }

                return FromBitmap(target);
            }
        }

        private Bitmap ToBitmap()
        {
            var bitmap = new Bitmap(Width, Height, PixelFormat.Format32bppArgb);
            BitmapData data = bitmap.LockBits(new Rectangle(0, 0, Width, Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            for (int y = 0; y < Height; y++)
            {
                Marshal.Copy(Pixels, y * Width, IntPtr.Add(data.Scan0, y * data.Stride), Width);
            }

            bitmap.UnlockBits(data);
            return bitmap;
        }

        private static Image32 FromBitmap(Bitmap bitmap)
        {
            var image = new Image32 { Width = bitmap.Width, Height = bitmap.Height, Pixels = new int[bitmap.Width * bitmap.Height] };
            BitmapData data = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            for (int y = 0; y < image.Height; y++)
            {
                Marshal.Copy(IntPtr.Add(data.Scan0, y * data.Stride), image.Pixels, y * image.Width, image.Width);
            }

            bitmap.UnlockBits(data);
            return image;
        }

        public void Save(string path)
        {
            using (var bitmap = new Bitmap(Width, Height, PixelFormat.Format32bppArgb))
            {
                BitmapData data = bitmap.LockBits(new Rectangle(0, 0, Width, Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                for (int y = 0; y < Height; y++)
                {
                    Marshal.Copy(Pixels, y * Width, IntPtr.Add(data.Scan0, y * data.Stride), Width);
                }

                bitmap.UnlockBits(data);
                bitmap.Save(path, ImageFormat.Png);
            }
        }
    }
}
