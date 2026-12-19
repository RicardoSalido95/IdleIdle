using System;
using System.IO;
using IdleIdle.App;
using IdleIdle.Data;
using IdleIdle.Platform;
using IdleIdle.Presentation;
using IdleIdle.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace IdleIdle.EditorTools
{
    /// <summary>
    /// Monta uma cena de teste jogável com arte provisória gerada por código (herói = círculo azul,
    /// monstro = quadrado vermelho, chão xadrez), e gera o build de PC.
    /// </summary>
    /// <remarks>
    /// Serve para ver o jogo rodando antes de existir arte de verdade. Tudo é recriado ao rodar de
    /// novo, então não edite a cena gerada à mão: mude este script. Passo a passo no README
    /// ("Rodar a cena de teste"). Também roda pela linha de comando com <c>-executeMethod</c>.
    /// </remarks>
    public static class TestSceneBuilder
    {
        private const string ArtFolder = "Assets/_Project/Art/Placeholder";
        private const string DataFolder = "Assets/_Project/Data";
        private const string PrefabFolder = "Assets/_Project/Prefabs";
        private const string ScenePath = "Assets/_Project/Scenes/Game.unity";
        private const string WindowsBuildPath = "Builds/Windows/IdleIdle.exe";

        private const string UguiPackage = "Packages/com.unity.ugui";
        private const string TmpEssentialsFile = "Package Resources/TMP Essential Resources.unitypackage";
        private const string TmpDefaultFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        // Arte: sprites de 128 px = 1 unidade do mundo; chão em blocos de 1 unidade.
        private const int CharacterTextureSize = 128;
        private const int GroundTextureSize = 64;
        private const int GroundCellPixels = 32;
        private const float BorderFraction = 0.12f;

        // Cena
        private const float CameraOrthographicSize = 8f;   // 16 unidades de altura visíveis
        private const float CameraDepth = -10f;
        private const float GroundWorldSize = 200f;
        private const float EnemyScale = 0.9f;
        private const int GroundSortingOrder = -10;
        private const int CharacterSortingOrder = 0;
        private const float CanvasPlaneDistance = 5f;

        // HUD, em pixels da resolução de referência 1080×1920 (ver docs/plataformas/tela-e-entrada.md)
        private static readonly Vector2 ReferenceResolution = new Vector2(1080f, 1920f);
        private const float HudMargin = 40f;
        private const float TopBarHeight = 260f;
        private const float LargeFontSize = 64f;
        private const float SmallFontSize = 48f;
        private static readonly Vector2 ButtonSize = new Vector2(720f, 200f);
        private const float ButtonBottomMargin = 120f;

        private static readonly Color HeroColor = new Color(0.25f, 0.55f, 1f);
        private static readonly Color EnemyColor = new Color(0.9f, 0.25f, 0.25f);
        private static readonly Color OutlineColor = new Color(0.08f, 0.08f, 0.12f);
        private static readonly Color GroundLight = new Color(0.36f, 0.62f, 0.32f);
        private static readonly Color GroundDark = new Color(0.31f, 0.55f, 0.28f);
        private static readonly Color SkyColor = new Color(0.12f, 0.14f, 0.18f);
        private static readonly Color TopBarColor = new Color(0f, 0f, 0f, 0.45f);
        private static readonly Color ButtonColor = new Color(0.95f, 0.7f, 0.15f);
        private static readonly Color ButtonTextColor = new Color(0.15f, 0.1f, 0f);

        /// <summary>
        /// Importa as fontes padrão do TextMeshPro (uma vez por projeto).
        /// </summary>
        /// <remarks>
        /// A importação termina de forma assíncrona. Na linha de comando, rodar <b>sem</b> <c>-quit</c>:
        /// o Unity fecha sozinho quando a importação acaba (ou falha).
        /// </remarks>
        [MenuItem("IdleIdle/Teste/1. Importar fontes do TextMeshPro")]
        public static void ImportTextMeshProEssentials()
        {
            if (File.Exists(TmpDefaultFontPath))
            {
                Debug.Log("IdleIdle: fontes do TextMeshPro já importadas.");
                ExitIfBatchMode(0);
                return;
            }

            AssetDatabase.importPackageCompleted += OnTmpImportCompleted;
            AssetDatabase.importPackageFailed += OnTmpImportFailed;

            var ugui = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(UguiPackage);
            UnityEditor.AssetPackage.Package.Import(Path.Combine(ugui.resolvedPath, TmpEssentialsFile), false);
        }

        private static void OnTmpImportCompleted(string packageName)
        {
            StopListeningTmpImport();
            AssetDatabase.Refresh();
            Debug.Log("IdleIdle: fontes do TextMeshPro importadas.");
            ExitIfBatchMode(0);
        }

        private static void OnTmpImportFailed(string packageName, string error)
        {
            StopListeningTmpImport();
            Debug.LogError("IdleIdle: falha ao importar as fontes do TextMeshPro: " + error);
            ExitIfBatchMode(1);
        }

        private static void StopListeningTmpImport()
        {
            AssetDatabase.importPackageCompleted -= OnTmpImportCompleted;
            AssetDatabase.importPackageFailed -= OnTmpImportFailed;
        }

        private static void ExitIfBatchMode(int exitCode)
        {
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(exitCode);
            }
        }

        /// <summary>Cria (ou recria) a arte provisória, os assets de dados, o prefab do monstro e a cena de teste.</summary>
        [MenuItem("IdleIdle/Teste/2. Criar cena de teste")]
        public static void CreateTestScene()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpDefaultFontPath);
            if (font == null)
            {
                throw new InvalidOperationException("Rode antes 'IdleIdle/Teste/1. Importar fontes do TextMeshPro'.");
            }

            // A cena nova vem PRIMEIRO: abrir uma cena no modo Single descarrega da memória os assets
            // carregados antes, e as referências guardadas viram nulas (a cena salvaria campos vazios).
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpDefaultFontPath);

            Sprite heroSprite = CreateCharacterSprite("Hero", HeroColor, roundShape: true);
            Sprite enemySprite = CreateCharacterSprite("Enemy", EnemyColor, roundShape: false);
            Sprite groundSprite = CreateGroundSprite();

            var balance = CreateOrLoadAsset<GameBalance>(DataFolder + "/GameBalance.asset");
            var platformSettings = CreateOrLoadAsset<PlatformSettings>(DataFolder + "/PlatformSettings.asset");
            EnemyView enemyPrefab = CreateEnemyPrefab(enemySprite);

            BuildScene(font, heroSprite, groundSprite, balance, platformSettings, enemyPrefab);
            Debug.Log("IdleIdle: cena de teste criada em " + ScenePath);
        }

        /// <summary>Gera o executável de PC (Windows x64) da cena de teste em <c>Builds/Windows</c>.</summary>
        [MenuItem("IdleIdle/Teste/3. Gerar build de PC (Windows)")]
        public static void BuildWindows()
        {
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = WindowsBuildPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException("Build de PC falhou: " + report.summary.result);
            }

            Debug.Log("IdleIdle: build de PC gerado em " + WindowsBuildPath);
        }

        // ---------- Arte provisória ----------

        private static Sprite CreateCharacterSprite(string name, Color fill, bool roundShape)
        {
            int size = CharacterTextureSize;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = size * 0.5f;
            float border = size * BorderFraction;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Distância ao centro: euclidiana para o círculo, "de Chebyshev" (o maior eixo) para o quadrado.
                    float dx = Mathf.Abs(x + 0.5f - half);
                    float dy = Mathf.Abs(y + 0.5f - half);
                    float distance = roundShape ? Mathf.Sqrt(dx * dx + dy * dy) : Mathf.Max(dx, dy);

                    Color color = distance > half ? Color.clear
                        : distance > half - border ? OutlineColor
                        : fill;
                    texture.SetPixel(x, y, color);
                }
            }

            DrawEyes(texture);
            return SaveSprite(texture, name, CharacterTextureSize, FilterMode.Bilinear, fullRect: false);
        }

        // Dois olhos para o boneco ter "cara" e dar para distinguir de um botão.
        private static void DrawEyes(Texture2D texture)
        {
            int size = texture.width;
            int eyeRadius = size / 14;
            int eyeY = size * 58 / 100;
            int[] eyeXs = { size * 38 / 100, size * 62 / 100 };

            foreach (int eyeX in eyeXs)
            {
                for (int y = -eyeRadius; y <= eyeRadius; y++)
                {
                    for (int x = -eyeRadius; x <= eyeRadius; x++)
                    {
                        if (x * x + y * y <= eyeRadius * eyeRadius)
                        {
                            texture.SetPixel(eyeX + x, eyeY + y, Color.white);
                        }
                    }
                }
            }
        }

        private static Sprite CreateGroundSprite()
        {
            int size = GroundTextureSize;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool light = ((x / GroundCellPixels) + (y / GroundCellPixels)) % 2 == 0;
                    texture.SetPixel(x, y, light ? GroundLight : GroundDark);
                }
            }

            return SaveSprite(texture, "Ground", GroundCellPixels, FilterMode.Point, fullRect: true);
        }

        private static Sprite SaveSprite(Texture2D texture, string name, int pixelsPerUnit, FilterMode filter, bool fullRect)
        {
            Directory.CreateDirectory(ArtFolder);
            string path = ArtFolder + "/" + name + ".png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.filterMode = filter;
            importer.mipmapEnabled = false;
            importer.wrapMode = fullRect ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;

            // O chão usa desenho "Tiled", que exige malha retangular cheia.
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = fullRect ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ---------- Assets e prefab ----------

        private static T CreateOrLoadAsset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                return asset; // mantém o balanceamento que alguém já ajustou
            }

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static EnemyView CreateEnemyPrefab(Sprite sprite)
        {
            var enemy = new GameObject("Enemy");
            enemy.transform.localScale = Vector3.one * EnemyScale;
            SpriteRenderer renderer = AddSprite(enemy, sprite, CharacterSortingOrder);
            var view = enemy.AddComponent<EnemyView>();
            SetReference(view, "_spriteRenderer", renderer);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(enemy, PrefabFolder + "/Enemy.prefab");
            Object.DestroyImmediate(enemy);
            return prefab.GetComponent<EnemyView>();
        }

        // ---------- Cena ----------

        private static void BuildScene(
            TMP_FontAsset font,
            Sprite heroSprite,
            Sprite groundSprite,
            GameBalance balance,
            PlatformSettings platformSettings,
            EnemyView enemyPrefab)
        {
            Camera camera = CreateCamera();
            CreateGround(groundSprite);
            HeroView heroView = CreateHero(heroSprite);
            SetReference(camera.GetComponent<CameraFollow>(), "_target", heroView.transform);

            WorldPresenter worldPresenter = CreateWorld(heroView, enemyPrefab);
            HudPresenter hudPresenter = CreateHud(camera, font);

            var platform = new GameObject("Platform").AddComponent<PlatformRuntime>();
            SetReference(platform, "_settings", platformSettings);

            var bootstrap = new GameObject("Game Bootstrap").AddComponent<GameBootstrap>();
            SetReference(bootstrap, "_balance", balance);
            SetReference(bootstrap, "_worldPresenter", worldPresenter);
            SetReference(bootstrap, "_hudPresenter", hudPresenter);

            EnsureNoMissingReferences(
                platform,
                bootstrap,
                worldPresenter,
                worldPresenter.GetComponentInChildren<EnemyViewPool>(),
                hudPresenter,
                camera.GetComponent<CameraFollow>());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        private static Camera CreateCamera()
        {
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.transform.position = new Vector3(0f, 0f, CameraDepth);

            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = CameraOrthographicSize;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = SkyColor;

            cameraObject.AddComponent<CameraAspectFitter>();
            cameraObject.AddComponent<CameraFollow>();
            return camera;
        }

        private static void CreateGround(Sprite sprite)
        {
            var ground = new GameObject("Ground");
            SpriteRenderer renderer = AddSprite(ground, sprite, GroundSortingOrder);
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = new Vector2(GroundWorldSize, GroundWorldSize);
        }

        private static HeroView CreateHero(Sprite sprite)
        {
            var hero = new GameObject("Hero");
            SpriteRenderer renderer = AddSprite(hero, sprite, CharacterSortingOrder + 1);
            var view = hero.AddComponent<HeroView>();
            SetReference(view, "_spriteRenderer", renderer);
            return view;
        }

        private static WorldPresenter CreateWorld(HeroView heroView, EnemyView enemyPrefab)
        {
            var world = new GameObject("World");

            var poolObject = new GameObject("Enemy Pool");
            poolObject.transform.SetParent(world.transform, false);
            var pool = poolObject.AddComponent<EnemyViewPool>();
            SetReference(pool, "_prefab", enemyPrefab);

            var presenter = world.AddComponent<WorldPresenter>();
            SetReference(presenter, "_heroView", heroView);
            SetReference(presenter, "_enemyPool", pool);
            return presenter;
        }

        private static HudPresenter CreateHud(Camera camera, TMP_FontAsset font)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var canvasObject = new GameObject("HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = CanvasPlaneDistance;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;

            RectTransform safeArea = CreateRect("Safe Area", canvasObject.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var safeAreaFitter = safeArea.gameObject.AddComponent<SafeAreaFitter>();
            SetReference(safeAreaFitter, "_canvasCamera", camera);

            // Barra do topo, escura e translúcida, para o texto ler bem sobre o chão.
            RectTransform topBar = CreateRect("Top Bar", safeArea, new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, TopBarHeight));
            topBar.gameObject.AddComponent<Image>().color = TopBarColor;

            TMP_Text gold = CreateText("Gold", topBar, font, new Vector2(0f, 1f), new Vector2(HudMargin, -HudMargin), LargeFontSize, TextAlignmentOptions.TopLeft);
            TMP_Text stage = CreateText("Stage", topBar, font, new Vector2(0.5f, 1f), new Vector2(0f, -HudMargin), LargeFontSize, TextAlignmentOptions.Top);
            TMP_Text level = CreateText("Hero Level", topBar, font, new Vector2(1f, 1f), new Vector2(-HudMargin, -HudMargin), LargeFontSize, TextAlignmentOptions.TopRight);
            TMP_Text health = CreateText("Hero Health", topBar, font, new Vector2(0.5f, 1f), new Vector2(0f, -HudMargin - LargeFontSize * 2f), SmallFontSize, TextAlignmentOptions.Top);

            Button button = CreateButton(safeArea, font, out TMP_Text cost);

            var hud = canvasObject.AddComponent<HudPresenter>();
            SetReference(hud, "_goldText", gold);
            SetReference(hud, "_stageText", stage);
            SetReference(hud, "_heroLevelText", level);
            SetReference(hud, "_levelUpCostText", cost);
            SetReference(hud, "_levelUpButton", button);
            SetReference(hud, "_heroHealthText", health);
            return hud;
        }

        private static Button CreateButton(Transform parent, TMP_FontAsset font, out TMP_Text costText)
        {
            RectTransform rect = CreateRect("Level Up Button", parent, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, ButtonBottomMargin), ButtonSize);
            rect.gameObject.AddComponent<Image>().color = ButtonColor;
            var button = rect.gameObject.AddComponent<Button>();

            TMP_Text label = CreateText("Label", rect, font, new Vector2(0.5f, 1f), new Vector2(0f, -HudMargin * 0.5f), SmallFontSize, TextAlignmentOptions.Top);
            label.text = "Subir nível";
            label.color = ButtonTextColor;

            costText = CreateText("Cost", rect, font, new Vector2(0.5f, 0f), new Vector2(0f, HudMargin * 0.5f), SmallFontSize, TextAlignmentOptions.Bottom);
            costText.color = ButtonTextColor;
            return button;
        }

        private static TMP_Text CreateText(string name, Transform parent, TMP_FontAsset font, Vector2 anchor, Vector2 position, float fontSize, TextAlignmentOptions alignment)
        {
            Vector2 size = new Vector2(ReferenceResolution.x * 0.5f, fontSize * 1.5f);
            RectTransform rect = CreateRect(name, parent, anchor, anchor, anchor, position, size);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = FontStyles.Bold;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false; // texto não recebe clique: menos trabalho para o EventSystem
            text.text = name;
            return text;
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static SpriteRenderer AddSprite(GameObject target, Sprite sprite, int sortingOrder)
        {
            var renderer = target.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        // Falha na hora, no editor, se algum campo de referência ficou vazio — em vez de o jogo
        // abrir e quebrar com NullReferenceException.
        private static void EnsureNoMissingReferences(params Object[] components)
        {
            foreach (Object component in components)
            {
                SerializedProperty property = new SerializedObject(component).GetIterator();
                while (property.NextVisible(true))
                {
                    if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue == null
                        && property.name.StartsWith("_", StringComparison.Ordinal))
                    {
                        throw new InvalidOperationException($"Referência vazia: {component.GetType().Name}.{property.name}");
                    }
                }
            }
        }

        // Os campos dos componentes são privados ([SerializeField]); o SerializedObject é o jeito
        // oficial de preenchê-los por código, igual a arrastar no Inspector.
        private static void SetReference(Object component, string fieldName, Object value)
        {
            var serialized = new SerializedObject(component);
            SerializedProperty property = serialized.FindProperty(fieldName);
            if (property == null)
            {
                throw new InvalidOperationException($"Campo '{fieldName}' não existe em {component.GetType().Name}.");
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
