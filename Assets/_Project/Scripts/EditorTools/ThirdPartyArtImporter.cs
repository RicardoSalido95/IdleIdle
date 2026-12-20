using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using IdleIdle.Presentation;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace IdleIdle.EditorTools
{
    /// <summary>
    /// Importa no Unity a arte de terceiros já preparada por <c>tools/art/ProcessThirdPartyArt.ps1</c>:
    /// folhas de animação dos monstros (fatiadas em quadros) e cenários em camadas, lendo os manifestos
    /// <c>.txt</c> que o script escreve ao lado das imagens. Usado pelo <see cref="TestSceneBuilder"/>.
    /// Formato e licenças em <c>docs/regras/arte.md</c> e <c>docs/regras/arte-de-terceiros.md</c>.
    /// </summary>
    public static class ThirdPartyArtImporter
    {
        // Compressão (DXT5 no PC, ASTC/ETC2 no Android): ~1 byte por pixel em vez de 4. Sem ela, só as
        // folhas dos monstros ocupariam ~100 MB de memória.
        private const TextureImporterCompression ArtCompression = TextureImporterCompression.Compressed;

        /// <summary>
        /// Importa a folha de um monstro e monta a aparência com as animações.
        /// </summary>
        /// <param name="pathWithoutExtension">Caminho da folha sem extensão (o manifesto tem o mesmo nome, em .txt).</param>
        /// <param name="bodyHeight">Altura do corpo parado no mundo, em unidades.</param>
        /// <param name="clipNames">Animações a ler do manifesto: Walk, Idle, Attack, Hurt, Death.</param>
        /// <param name="clipFps">Quadros por segundo de cada animação, na mesma ordem.</param>
        /// <param name="maxTextureSize">Tamanho máximo da textura (as folhas passam de 2048).</param>
        public static EnemyView.EnemyLook ImportMonster(string pathWithoutExtension, float bodyHeight, string[] clipNames, float[] clipFps, int maxTextureSize)
        {
            SheetManifest manifest = SheetManifest.Read(pathWithoutExtension + ".txt");
            string texturePath = pathWithoutExtension + ".png";
            float pixelsPerUnit = manifest.IdleHeight / bodyHeight;
            Sprite[] frames = SliceSheet(texturePath, manifest, pixelsPerUnit, maxTextureSize);

            var clips = new FrameClip[clipNames.Length];
            for (int i = 0; i < clipNames.Length; i++)
            {
                clips[i] = manifest.Clip(clipNames[i], frames, clipFps[i]);
            }

            return new EnemyView.EnemyLook
            {
                Sprite = clips[1].Frames[0],
                Scale = 1f,
                HoverHeight = 0f,
                FacesRight = true,
                Walk = clips[0],
                Idle = clips[1],
                Attack = clips[2],
                Hurt = clips[3],
                Death = clips[4],
            };
        }

        /// <summary>
        /// Importa a folha de pixel art do herói e monta as animações quadro a quadro.
        /// </summary>
        /// <param name="pathWithoutExtension">Caminho da folha sem extensão (o manifesto tem o mesmo nome, em .txt).</param>
        /// <param name="bodyHeight">Altura do corpo parado no mundo, em unidades.</param>
        /// <param name="clipNames">Animações a ler do manifesto, nesta ordem: Idle, Run, Shoot, Hit, Death.</param>
        /// <param name="clipFps">Quadros por segundo de cada animação, na mesma ordem.</param>
        /// <param name="shootReleaseFrame">Quadro do disparo em que a flecha sai do arco.</param>
        public static HeroView.HeroClips ImportHero(string pathWithoutExtension, float bodyHeight, string[] clipNames, float[] clipFps, int shootReleaseFrame)
        {
            SheetManifest manifest = SheetManifest.Read(pathWithoutExtension + ".txt");
            float pixelsPerUnit = manifest.IdleHeight / bodyHeight;
            Sprite[] frames = SliceSheet(pathWithoutExtension + ".png", manifest, pixelsPerUnit, 2048, pixelArt: true);
            var clips = new FrameClip[clipNames.Length];
            for (int i = 0; i < clipNames.Length; i++)
            {
                clips[i] = manifest.Clip(clipNames[i], frames, clipFps[i]);
            }

            return new HeroView.HeroClips
            {
                Idle = clips[0],
                Run = clips[1],
                Shoot = clips[2],
                Hit = clips[3],
                Death = clips[4],
                ShootReleaseFrame = shootReleaseFrame,
            };
        }

        /// <summary>
        /// Importa os cenários em camadas listados em <paramref name="indexPath"/>, na ordem do jogo.
        /// </summary>
        /// <param name="folder">Pasta das imagens e manifestos (termina em /).</param>
        /// <param name="indexPath">Lista de cenários (um nome por linha).</param>
        /// <param name="worldHeight">Altura da imagem inteira de cada cenário no mundo.</param>
        public static ParallaxBackground.BiomeLook[] ImportLayeredBiomes(string folder, string indexPath, float worldHeight)
        {
            var biomes = new List<ParallaxBackground.BiomeLook>();
            foreach (string name in DataLines(indexPath))
            {
                biomes.Add(ImportBiome(folder, name, worldHeight));
            }

            return biomes.ToArray();
        }

        private static ParallaxBackground.BiomeLook ImportBiome(string folder, string name, float worldHeight)
        {
            var layers = new List<ParallaxBackground.BackgroundLayer>();
            var files = new List<string>();
            float imageHeight = 1f, feet = 1f;
            bool mirror = false;
            foreach (string line in DataLines(folder + name + ".txt"))
            {
                string[] parts = line.Split(' ');
                switch (parts[0])
                {
                    case "layer":
                        files.Add(folder + parts[1]);
                        layers.Add(new ParallaxBackground.BackgroundLayer { Parallax = Number(parts[2]), Top = Number(parts[3]) });
                        break;
                    case "height":
                        imageHeight = Number(parts[1]);
                        break;
                    case "feet":
                        feet = Number(parts[1]);
                        break;
                    case "mirror":
                        mirror = parts[1] == "1";
                        break;
                }
            }

            // Mesma densidade em todas as camadas: a imagem inteira (imageHeight px) vira worldHeight.
            float pixelsPerUnit = imageHeight / worldHeight;
            for (int i = 0; i < layers.Count; i++)
            {
                ParallaxBackground.BackgroundLayer layer = layers[i];
                layer.Sprite = ImportSingle(files[i], pixelsPerUnit, new Vector2(0.5f, 1f));
                layers[i] = layer;
            }

            return new ParallaxBackground.BiomeLook
            {
                Layers = layers.ToArray(),
                Height = worldHeight,
                FeetLine = feet,
                Mirror = mirror,
                Sky = EdgeRowColor(files[0], top: true),
                Dirt = EdgeRowColor(files[files.Count - 1], top: false),
            };
        }

        /// <summary>
        /// Importa uma tira de quadros quadrados (uma linha, quadro = altura da imagem) como pixel art,
        /// com o centro do quadro como pivô. Usado nos efeitos e nos ícones das habilidades.
        /// </summary>
        /// <param name="path">Caminho da imagem (.png).</param>
        /// <param name="pixelsPerUnit">Pixels por unidade do mundo (o tamanho na tela é ajustado depois).</param>
        public static Sprite[] ImportStrip(string path, float pixelsPerUnit)
        {
            int size = TextureHeight(path);
            var manifest = new SheetManifest
            {
                CellWidth = size,
                CellHeight = size,
                Columns = TextureWidth(path) / size,
                Pivot = new Vector2(0.5f, 0.5f),
                IdleHeight = size,
            };
            manifest.FrameCount = manifest.Columns;
            return SliceSheet(path, manifest, pixelsPerUnit, 2048, pixelArt: true);
        }

        // ---------- Importação ----------

        private static TextureImporter PrepareImporter(string path, float pixelsPerUnit, int maxTextureSize, bool pixelArt = false)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            // Pixel art: filtro Point (pixels nítidos, sem borrar) e sem compressão (a compressão mancha
            // as cores de poucos pixels; a folha do herói é pequena, então não pesa).
            importer.filterMode = pixelArt ? FilterMode.Point : FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = pixelArt ? TextureImporterCompression.Uncompressed : ArtCompression;
            importer.maxTextureSize = maxTextureSize;
            return importer;
        }

        private static Sprite ImportSingle(string path, float pixelsPerUnit, Vector2 pivot)
        {
            TextureImporter importer = PrepareImporter(path, pixelsPerUnit, 2048);
            importer.spriteImportMode = SpriteImportMode.Single;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // Fatia a folha em células iguais (da esquerda para a direita, de cima para baixo). Reaproveita o
        // id de cada quadro que já existia, para o .meta não mudar à toa a cada importação.
        private static Sprite[] SliceSheet(string path, SheetManifest manifest, float pixelsPerUnit, int maxTextureSize, bool pixelArt = false)
        {
            TextureImporter importer = PrepareImporter(path, pixelsPerUnit, maxTextureSize, pixelArt);
            importer.spriteImportMode = SpriteImportMode.Multiple;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var oldIds = new Dictionary<string, GUID>();
            foreach (SpriteRect old in provider.GetSpriteRects())
            {
                oldIds[old.name] = old.spriteID;
            }

            int count = manifest.FrameCount;
            int sheetHeight = manifest.Rows * manifest.CellHeight;
            int textureHeight = TextureHeight(path);
            var rects = new SpriteRect[count];
            var names = new string[count];
            var pairs = new List<SpriteNameFileIdPair>(count);
            for (int i = 0; i < count; i++)
            {
                int column = i % manifest.Columns;
                int row = i / manifest.Columns;
                // No Unity o Y do retângulo é contado de baixo; a folha pode ter sobra embaixo (múltiplo de 4).
                float y = textureHeight - (row + 1) * manifest.CellHeight;
                names[i] = Path.GetFileNameWithoutExtension(path) + "_" + i.ToString("000", CultureInfo.InvariantCulture);
                rects[i] = new SpriteRect
                {
                    name = names[i],
                    rect = new Rect(column * manifest.CellWidth, y, manifest.CellWidth, manifest.CellHeight),
                    alignment = SpriteAlignment.Custom,
                    pivot = manifest.Pivot,
                    spriteID = oldIds.TryGetValue(names[i], out GUID id) ? id : GUID.Generate(),
                };
                pairs.Add(new SpriteNameFileIdPair(names[i], rects[i].spriteID));
            }

            if (sheetHeight > textureHeight)
            {
                throw new InvalidOperationException(path + ": manifesto pede mais linhas que a imagem tem");
            }

            provider.SetSpriteRects(rects);
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(pairs);
            provider.Apply();
            importer.SaveAndReimport();

            var byName = new Dictionary<string, Sprite>();
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is Sprite sprite)
                {
                    byName[sprite.name] = sprite;
                }
            }

            var frames = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                frames[i] = byName[names[i]];
            }

            return frames;
        }

        // ---------- Leitura ----------

        private static int TextureHeight(string path)
        {
            Texture2D texture = ReadPng(path);
            int height = texture.height;
            UnityEngine.Object.DestroyImmediate(texture);
            return height;
        }

        private static int TextureWidth(string path)
        {
            Texture2D texture = ReadPng(path);
            int width = texture.width;
            UnityEngine.Object.DestroyImmediate(texture);
            return width;
        }

        // Cor média da primeira (topo) ou da última linha de pixels: preenche o céu acima e a terra abaixo.
        private static Color EdgeRowColor(string path, bool top)
        {
            Texture2D texture = ReadPng(path);
            int y = top ? texture.height - 1 : 0; // no Unity a linha 0 é a de baixo
            Color sum = Color.clear;
            int opaque = 0;
            for (int x = 0; x < texture.width; x++)
            {
                Color pixel = texture.GetPixel(x, y);
                if (pixel.a > 0.5f)
                {
                    sum += pixel;
                    opaque++;
                }
            }

            UnityEngine.Object.DestroyImmediate(texture);
            Color average = opaque > 0 ? sum / opaque : Color.black;
            average.a = 1f;
            return average;
        }

        private static Texture2D ReadPng(string path)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            texture.LoadImage(File.ReadAllBytes(path));
            return texture;
        }

        // Linhas com conteúdo, sem comentários (#) nem linhas vazias.
        private static IEnumerable<string> DataLines(string path)
        {
            foreach (string raw in File.ReadAllLines(path))
            {
                string line = raw.Trim();
                if (line.Length > 0 && line[0] != '#')
                {
                    yield return line;
                }
            }
        }

        private static float Number(string text)
        {
            return float.Parse(text, CultureInfo.InvariantCulture);
        }

        /// <summary>Manifesto de uma folha de animação: célula, pés e onde começa cada animação.</summary>
        private sealed class SheetManifest
        {
            public int CellWidth;
            public int CellHeight;
            public int Columns;
            public Vector2 Pivot;
            public float IdleHeight;
            public int FrameCount;
            private readonly Dictionary<string, Vector2Int> _clips = new Dictionary<string, Vector2Int>();

            public int Rows => (FrameCount + Columns - 1) / Columns;

            public static SheetManifest Read(string path)
            {
                var manifest = new SheetManifest();
                foreach (string line in DataLines(path))
                {
                    string[] parts = line.Split(' ');
                    switch (parts[0])
                    {
                        case "cell":
                            manifest.CellWidth = int.Parse(parts[1], CultureInfo.InvariantCulture);
                            manifest.CellHeight = int.Parse(parts[2], CultureInfo.InvariantCulture);
                            manifest.Columns = int.Parse(parts[3], CultureInfo.InvariantCulture);
                            break;
                        case "pivot":
                            manifest.Pivot = new Vector2(Number(parts[1]), Number(parts[2]));
                            break;
                        case "idleHeight":
                            manifest.IdleHeight = Number(parts[1]);
                            break;
                        case "clip":
                            int start = int.Parse(parts[2], CultureInfo.InvariantCulture);
                            int count = int.Parse(parts[3], CultureInfo.InvariantCulture);
                            manifest._clips[parts[1]] = new Vector2Int(start, count);
                            manifest.FrameCount = Math.Max(manifest.FrameCount, start + count);
                            break;
                    }
                }

                return manifest;
            }

            public FrameClip Clip(string name, Sprite[] frames, float fps)
            {
                if (!_clips.TryGetValue(name, out Vector2Int range))
                {
                    throw new InvalidOperationException("Animação " + name + " não está no manifesto");
                }

                var clipFrames = new Sprite[range.y];
                Array.Copy(frames, range.x, clipFrames, 0, range.y);
                return new FrameClip { Frames = clipFrames, FramesPerSecond = fps };
            }
        }
    }
}
