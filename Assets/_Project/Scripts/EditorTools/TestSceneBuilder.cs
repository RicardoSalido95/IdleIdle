using System;
using System.IO;
using IdleIdle.App;
using IdleIdle.Core.Attributes;
using IdleIdle.Core.Skills;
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
    /// Monta a cena jogável a partir da arte em <c>Assets/_Project/Art</c>: arqueiro, monstros, cenário
    /// com paralaxe, flechas, HUD e aba de atributos. Também gera o build de PC.
    /// </summary>
    /// <remarks>
    /// Tudo é recriado ao rodar de novo, então não edite a cena gerada à mão: mude este script. Passo a
    /// passo no README ("Rodar a cena"). Também roda pela linha de comando com <c>-executeMethod</c>.
    /// A arte vem pronta do <c>tools/art/ProcessArt.ps1</c> (ver <c>docs/regras/arte.md</c>).
    /// </remarks>
    public static class TestSceneBuilder
    {
        private const string ArtFolder = "Assets/_Project/Art";
        private const string GeneratedArtFolder = ArtFolder + "/Generated";
        private const string DataFolder = "Assets/_Project/Data";
        private const string PrefabFolder = "Assets/_Project/Prefabs";
        private const string ScenePath = "Assets/_Project/Scenes/Game.unity";
        private const string WindowsBuildPath = "Builds/Windows/IdleIdle.exe";

        private const string UguiPackage = "Packages/com.unity.ugui";
        private const string TmpEssentialsFile = "Package Resources/TMP Essential Resources.unitypackage";
        private const string TmpDefaultFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        // ---------- Arte ----------
        // Herói: uma imagem por pose (tools/art/ProcessArt.ps1). A pose parada tem 2,4 unidades de altura
        // e todas usam a mesma densidade, então o boneco não muda de tamanho ao trocar de pose. O script
        // já deixa o pivô no meio de baixo de cada imagem (meio dos pés nas poses em pé).
        private const string HeroPoseFolder = ArtFolder + "/Characters/";
        private const float HeroHeight = 2.4f;
        private static readonly Vector2 HeroPivot = new Vector2(0.5f, 0f);

        // Ponta da flecha no desenho de disparo, em fração da imagem (medido na arte: mão do arco).
        private static readonly Vector2 HeroArrowLaunchFraction = new Vector2(0.79f, 0.52f);

        // Herói em pixel art animado quadro a quadro (pacote GandalfHardcore Archer; fora do Git, ver
        // docs/regras/arte-de-terceiros.md). Sem a folha, a cena usa as poses soltas acima.
        private const string HeroSheetPath = ArtFolder + "/ThirdParty/GandalfHardcore/Hero/Hero";
        private const float HeroSheetBodyHeight = 2f;

        // Velocidade de cada animação (corrida: 8 quadros em ~0,67 s). O disparo segue o ritmo dos
        // ataques (HeroView); este valor é só o máximo, para soltar a flecha sem pressa.
        private static readonly string[] HeroClipNames = { "Idle", "Run", "Shoot", "Hit", "Death" };
        private static readonly float[] HeroClipFps = { 6f, 12f, 16f, 16f, 10f };

        // No disparo, o quadro 8 é o primeiro com a flecha saindo do arco (medido na folha).
        private const int HeroShootReleaseFrame = 8;

        // Ponta da flecha no quadro de mira, em pixels da célula a partir do canto de cima à esquerda.
        private static readonly Vector2 HeroSheetArrowLaunchPixel = new Vector2(50f, 37f);

        // A folha já se mexe sozinha: os balanços procedurais ficam bem mais leves que nas poses soltas,
        // para não brigar com o desenho (pixel art esticada ou girada fica feia).
        private const float HeroSheetRunBobHeight = 0.03f;
        private const float HeroSheetBreathScale = 0.008f;
        private const float HeroSheetRecoilDistance = 0.05f;
        private const float HeroSheetRecoilBend = 0.03f;
        private const float HeroSheetRecoilSquash = 0.02f;

        // Monstros animados (pacote Orc/Ogre/Goblin, OGA-BY): uma folha por monstro com manifesto
        // (tools/art/ProcessThirdPartyArt.ps1). Altura do corpo parado no mundo (o herói tem 2,4).
        private const string MonsterSheetFolder = ArtFolder + "/ThirdParty/OpenGameArt/Monsters/";
        private static readonly string[] MonsterNames = { "Orc", "Ogre", "Goblin" };
        private static readonly float[] MonsterHeights = { 1.7f, 1.9f, 1.5f };

        // Ordem das aparências = ordem do EnemyKind do Core: comum (Orc), tanque (Ogro), rápido (Goblin) e
        // atirador. O atirador não tem arte própria: reaproveita a folha do Orc, um pouco menor e arroxeado.
        private const int RangedLookSource = 0;
        private const float RangedLookScale = 0.94f;
        private static readonly Color RangedLookTint = new Color(0.72f, 0.55f, 1f);

        // Velocidade de cada animação da folha, em quadros por segundo (andar: 24 quadros em 0,8 s).
        private static readonly string[] MonsterClipNames = { "Walk", "Idle", "Attack", "Hurt", "Death" };
        private static readonly float[] MonsterClipFps = { 30f, 20f, 24f, 30f, 20f };

        // Folhas grandes (até ~3500 px): o padrão de 2048 do Unity reduziria a imagem.
        private const int SheetMaxTextureSize = 4096;

        // Cenários em camadas da CraftPix (fora do Git; ver docs/regras/arte-de-terceiros.md). Sem eles,
        // usa os cenários antigos (fundo + chão) de Art/Backgrounds.
        private const string LayeredBiomeFolder = ArtFolder + "/ThirdParty/CraftPix/Backgrounds/";
        private const string LayeredBiomeIndex = LayeredBiomeFolder + "Biomes.txt";

        // Altura da imagem inteira do cenário no mundo: com 8 unidades de largura visível, a imagem
        // (16:9) fica com o dobro da largura da tela e o chão para cima ocupa ~metade da tela.
        private const float LayeredBiomeHeight = 9f;
        private const int BackgroundTiles = 4;
        private const int MaxBackgroundLayers = 7;
        private static readonly Vector2 TopCenterPivot = new Vector2(0.5f, 1f);

        // Cenários antigos: 225 px de altura viram 8,6 unidades.
        private const float BackgroundPixelsPerUnit = 26f;
        private static readonly string[] BiomeNames = { "Meadow", "Mountains", "Desert" };
        private const float LegacyFarParallax = 0.35f;

        // Linha dos pés em cada chão antigo, em fração da altura da imagem do chão (de cima), medida olhando a arte.
        private static readonly float[] BiomeFeetLine = { 0.5f, 0.25f, 0.18f };

        // Sprites gerados por código (cores sólidas, barra de vida, flecha, seta da aba).
        private const int SolidTextureSize = 4;
        private const int ArrowTextureWidth = 96;
        private const int ArrowTextureHeight = 15;
        private const float ArrowPixelsPerUnit = 100f;
        private const int ChevronTextureSize = 64;
        private const int CircleTextureSize = 128;

        // Sombra dos bonecos: elipse 2:1, de 1 unidade de largura (cada boneco escala a sua).
        private const int ShadowTextureWidth = 64;
        private const int ShadowTextureHeight = 32;
        private static readonly Color ShadowColor = new Color(0f, 0f, 0f, 0.38f);

        // Volume "3D" dos bonecos (ver Shaders/Character3D.shader).
        private const string CharacterShaderPath = "Assets/_Project/Shaders/Character3D.shader";
        private const string CharacterMaterialName = "Character3D.mat";

        // O desenho do arqueiro inclui o arco esticado à frente: a sombra usa só parte da largura.
        private const float HeroShadowWidthFactor = 0.6f;

        // Efeitos de combate (ver docs/regras/efeitos-de-combate.md).
        private const int SparkTextureSize = 32;
        private const int StarTextureSize = 64;
        private const string AdditiveParticleShader = "Legacy Shaders/Particles/Additive";
        private const string AlphaParticleShader = "Legacy Shaders/Particles/Alpha Blended";
        private const int SparkMaxParticles = 240;
        private const int FlashMaxParticles = 40;
        private const int PuffMaxParticles = 120;
        private const float ArrowTrailSeconds = 0.12f;
        private const float ArrowTrailWidth = 0.08f;
        private const float ArrowTrailVertexDistance = 0.04f;
        private static readonly Color ArrowTrailColor = new Color(1f, 0.95f, 0.8f, 0.6f);
        private const float DamageFontSize = 56f;
        private const float DamageOutlineWidth = 0.25f;

        // Subida de nível: brilhos que sobem do herói (ver docs/regras/efeitos-de-combate.md).
        private const int RiseMaxParticles = 60;

        // Partículas de clima, presas à câmera (ver docs/regras/cenario.md).
        private const int AmbientMaxParticles = 40;
        private const float AmbientRate = 6f;
        private const float AmbientLifetime = 7f;
        private const int AmbientSortingOrder = -20; // na frente do cenário, atrás dos bonecos
        private static readonly Vector3 AmbientBoxSize = new Vector3(10f, 15f, 0.1f);

        // Um clima por cenário, na ordem de Biomes.txt: floresta (vaga-lumes), castelo (brasas),
        // deserto (areia ao vento) e floresta mágica (faíscas lilás). Os cenários antigos usam os três primeiros.
        private static readonly AmbientParticles.BiomeWeather[] AmbientWeathers =
        {
            new AmbientParticles.BiomeWeather { Color = new Color(0.8f, 1f, 0.45f, 0.7f), Gravity = -0.02f, Wind = 0.15f, Size = 0.13f },
            new AmbientParticles.BiomeWeather { Color = new Color(1f, 0.55f, 0.2f, 0.75f), Gravity = -0.05f, Wind = 0.3f, Size = 0.1f },
            new AmbientParticles.BiomeWeather { Color = new Color(1f, 0.85f, 0.55f, 0.45f), Gravity = 0.02f, Wind = -1.2f, Size = 0.08f },
            new AmbientParticles.BiomeWeather { Color = new Color(0.85f, 0.5f, 1f, 0.75f), Gravity = -0.04f, Wind = 0.1f, Size = 0.12f },
        };

        // ---------- Cena ----------
        private const float CameraDepth = -10f;
        private const float CanvasPlaneDistance = 5f;
        private const int DirtSortingOrder = -40;
        private const int FirstBackgroundSortingOrder = -35; // camadas do cenário: −35 a −29
        private const int ShadowSortingOrder = -5;
        private const int EnemySortingOrder = 0;
        private const int HeroSortingOrder = 5;
        private const int ArrowSortingOrder = 10;
        private const int EffectSortingOrder = 15;
        private const int HealthBarSortingOrder = 20;
        private const int EnemyPoolSize = 8;
        private const int ArrowPoolSize = 24;
        private static readonly Vector2 HealthBarSize = new Vector2(1f, 0.12f);
        private const float HealthBarBorder = 0.03f;

        // ---------- HUD, em pixels da resolução de referência 1080×1920 ----------
        private static readonly Vector2 ReferenceResolution = new Vector2(1080f, 1920f);
        private const float HudMargin = 40f;
        private const float TopBarHeight = 270f;
        private const float LargeFontSize = 60f;
        private const float MediumFontSize = 46f;
        private const float SmallFontSize = 38f;
        private const float SheetCollapsedHeight = 200f;
        private const float RowHeight = 150f;
        private const float AmountRowHeight = 120f;
        private const float AmountButtonSpacing = 16f;
        private static readonly Vector2 AmountButtonSize = new Vector2(150f, 84f);
        private static readonly Vector2 PlusButtonSize = new Vector2(220f, 110f);
        private const float BuyCountFontSize = 32f;

        // Tela "Como jogar": botão ⓘ no topo e janela com rolagem por cima de tudo.
        private const float InfoButtonSize = 88f;
        private const float InfoButtonGap = 20f;
        private const float InfoFontSize = 58f;
        private const float RulesHeaderHeight = 150f;
        private const float RulesCloseSize = 120f;
        private const float RulesFontSize = 40f;
        private const float RulesPadding = 44f;
        private const float RulesLineSpacing = 8f;
        private const float RulesScrollSensitivity = 160f;
        // Acima de tudo do mundo (bonecos, efeitos) e da HUD: sem isso o herói aparecia por cima da janela.
        private const int RulesSortingOrder = 100;
        private static readonly Vector2 RulesWindowMarginFraction = new Vector2(0.04f, 0.06f);
        private static readonly Color RulesBackdropColor = new Color(0f, 0f, 0f, 0.65f);
        private static readonly Color RulesCloseColor = new Color(1f, 1f, 1f, 0.08f);
        private static readonly Color InfoButtonColor = new Color(0.22f, 0.17f, 0.12f, 0.95f);

        // Faixa da fase, logo abaixo da barra do topo: [Conquistas] andamento [Renascer] e, em treino,
        // o botão "Enfrentar chefe" numa segunda linha. Cobre só o céu, nunca o chão da batalha.
        private const float StatusStripGap = 16f;
        private const float StatusStripHeight = 96f;
        private const float StripButtonWidth = 250f;
        private const float StripFontSize = 40f;
        private const float StripButtonFontSize = 34f;
        private static readonly Vector2 ChallengeButtonSize = new Vector2(460f, 96f);
        private static readonly Vector2 SpeedButtonSize = new Vector2(140f, 84f);
        private static readonly Color StripBackColor = new Color(0f, 0f, 0f, 0.5f);
        private static readonly Color ChallengeButtonColor = new Color(0.9f, 0.3f, 0.2f);

        // Anúncio no meio do campo ("Fase 12", "CHEFE!"), acima da luta.
        private const float BannerTitleFontSize = 110f;
        private const float BannerSubtitleFontSize = 44f;
        private const float BannerOutlineWidth = 0.25f;
        private const float BannerHeight = 260f;
        private const float BannerCenterY = 0.68f; // fração da altura da tela, de baixo
        private static readonly Color BannerSubtitleColor = new Color(1f, 1f, 1f, 0.95f);

        // Moedas que voam até o ouro.
        private const int CoinTextureSize = 48;
        private const float CoinSize = 44f;

        // Aviso de conquista, abaixo da faixa.
        private const float ToastHeight = 84f;
        private const float ToastFontSize = 36f;
        private static readonly Color ToastBackColor = new Color(0.1f, 0.08f, 0.05f, 0.9f);

        // Janelas novas: Renascer, conquistas e "Bem-vindo de volta" (esta por cima de todas).
        private const int OfflineSortingOrder = 110;
        private const float WindowButtonHeight = 140f;
        private const float WindowFontSize = 44f;
        private static readonly Vector2 SmallWindowMarginFraction = new Vector2(0.06f, 0.22f);

        // Barra de XP, no pé da barra do topo, e os números "+X XP".
        private const float ExperienceBarHeight = 46f;
        private const float ExperienceBarBottomMargin = 22f;
        private const float ExperienceBarInset = 4f;
        private const float ExperienceFontSize = 30f;
        private const float ExperienceFlyoutFontSize = 44f;
        private const float ExperienceOutlineWidth = 0.2f;
        private static readonly Color ExperienceBackColor = new Color(0.05f, 0.05f, 0.12f, 0.9f);
        private static readonly Color ExperienceFillColor = new Color(0.35f, 0.6f, 1f);
        private static readonly Color ExperienceTextColor = new Color(0.55f, 0.8f, 1f);
        private static readonly Vector2 ChevronSize = new Vector2(56f, 40f);

        private static readonly Color TopBarColor = new Color(0f, 0f, 0f, 0.45f);
        // Habilidades: efeitos (Free Pixel Effects, CC0) e barra de botões no cabeçalho da aba de atributos.
        // A barra fica à direita do título, dentro da aba: sobe junto com ela e não cobre a luta.
        private const string SkillArtFolder = ArtFolder + "/ThirdParty/FreePixelEffects/";
        private const string SkillIconsPath = SkillArtFolder + "SkillIcons.png";
        private const float SkillArtPixelsPerUnit = 48f; // o tamanho na tela é ajustado pelo SkillEffectPlayer
        private const int SkillEffectPoolSize = 24;
        private const float SkillButtonSize = 116f;
        private const float SkillButtonGap = 10f;
        private const float SkillAutoWidth = 96f;
        private const float SkillActiveFrameBorder = 6f;
        private const float SkillKeyFontSize = 26f;
        private const float SkillAutoFontSize = 30f;

        // Na ordem do enum SkillEffectPlayer.Kind: arquivo e quadros por segundo.
        private static readonly string[] SkillEffectFiles = { "FireExplosion", "FrostExplosion", "HolyBurst", "HitSpark", "BurnSpark" };
        private static readonly float[] SkillEffectFps = { 12f, 12f, 14f, 20f, 18f };

        // Quantos quadros usar de cada folha (0 = todos). As explosões terminam em fumaça escura que
        // cobriria o monstro: ficam só os 8 primeiros quadros (a parte clara), 8 / 12 fps ≈ 0,67 s.
        private static readonly int[] SkillEffectFrames = { 8, 8, 0, 0, 0 };

        // Na ordem das teclas 1 a 4 (e dos ícones em SkillIcons.png).
        private static readonly SkillId[] SkillOrder = { SkillId.ArrowRain, SkillId.FireArrow, SkillId.FrostArrow, SkillId.HunterFocus };

        private static readonly Color SkillSlotColor = new Color(0.12f, 0.09f, 0.07f, 1f);
        private static readonly Color SkillCooldownColor = new Color(0f, 0f, 0f, 0.62f);

        private static readonly Color SheetColor = new Color(0.14f, 0.11f, 0.09f, 0.97f);
        private static readonly Color SheetHeaderColor = new Color(0.22f, 0.17f, 0.12f, 1f);
        private static readonly Color RowColor = new Color(1f, 1f, 1f, 0.04f);
        private static readonly Color AccentTextColor = new Color(1f, 0.82f, 0.35f);
        private static readonly Color ButtonColor = new Color(0.95f, 0.7f, 0.15f);
        private static readonly Color ButtonTextColor = new Color(0.15f, 0.1f, 0f);
        private static readonly Color PlusButtonColor = new Color(0.35f, 0.75f, 0.3f);
        private static readonly Color HealthBackColor = new Color(0.1f, 0.05f, 0.05f, 0.85f);
        private static readonly Color HealthFillColor = new Color(0.9f, 0.2f, 0.2f);
        private static readonly Color ArrowShaftColor = new Color(0.55f, 0.36f, 0.2f);
        private static readonly Color ArrowHeadColor = new Color(0.2f, 0.2f, 0.22f);
        private static readonly Color ArrowFletchColor = new Color(0.85f, 0.25f, 0.2f);

        private static readonly Color AmountNormalColor = new Color(1f, 1f, 1f, 0.12f);

        // Opções de quantidade da aba de atributos: quantos pontos o "+" gasta por toque.
        private static readonly int[] AttributeAmounts = { 1, 10, 100, AttributeSpendAmounts.All };
        private static readonly string[] AttributeAmountLabels = { "+1", "+10", "+100", "Máx" };

        private static readonly string[] AttributeNames =
            { "Força", "Vida", "Defesa", "Vel. de ataque", "Precisão", "Golpe fatal", "Roubo de vida", "Ganância", "Tiro múltiplo", "Flecha perfurante", "Ricochete" };
        private static readonly HeroAttribute[] AttributeOrder =
        {
            HeroAttribute.Strength, HeroAttribute.Vitality, HeroAttribute.Defense, HeroAttribute.AttackSpeed,
            HeroAttribute.Precision, HeroAttribute.CritDamage, HeroAttribute.LifeSteal, HeroAttribute.Greed,
            HeroAttribute.MultiShot, HeroAttribute.Piercing, HeroAttribute.Ricochet,
        };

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

        /// <summary>Configura a arte, cria os assets de dados, os prefabs e a cena do jogo.</summary>
        [MenuItem("IdleIdle/Teste/2. Criar cena do jogo")]
        public static void CreateTestScene()
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpDefaultFontPath) == null)
            {
                throw new InvalidOperationException("Rode antes 'IdleIdle/Teste/1. Importar fontes do TextMeshPro'.");
            }

            // A cena nova vem PRIMEIRO: abrir uma cena no modo Single descarrega da memória os assets
            // carregados antes, e as referências guardadas viram nulas (a cena salvaria campos vazios).
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var art = new ArtSet();
            art.Font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpDefaultFontPath);
            ImportArt(art);

            var balance = CreateOrLoadAsset<GameBalance>(DataFolder + "/GameBalance.asset");
            var platformSettings = CreateOrLoadAsset<PlatformSettings>(DataFolder + "/PlatformSettings.asset");
            EnemyView enemyPrefab = CreateEnemyPrefab(art);
            ArrowView arrowPrefab = CreateArrowPrefab(art);

            BuildScene(art, balance, platformSettings, enemyPrefab, arrowPrefab);
            Debug.Log("IdleIdle: cena do jogo criada em " + ScenePath);
        }

        /// <summary>Gera o executável de PC (Windows x64) da cena em <c>Builds/Windows</c>.</summary>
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

        // ---------- Arte ----------

        // Tudo o que a cena usa, carregado uma vez.
        private sealed class ArtSet
        {
            public TMP_FontAsset Font;
            public Sprite HeroIdle;
            public Sprite HeroRun;
            public Sprite HeroShoot;
            public Sprite HeroHit;
            public Sprite HeroDown;
            public HeroView.HeroClips HeroClips;
            public EnemyView.EnemyLook[] MonsterLooks;
            public ParallaxBackground.BiomeLook[] Biomes;
            public Sprite Solid;
            public Sprite BarFill;
            public Sprite Arrow;
            public Sprite Chevron;
            public Sprite Circle;
            public Sprite Shadow;
            public Material Character;
            public Material SparkEffect;
            public Material StarEffect;
            public Material PuffEffect;
            public Material TrailEffect;
            public Sprite Coin;
            public FrameClip[] SkillEffects;
            public Sprite[] SkillIcons;
        }

        private static void ImportArt(ArtSet art)
        {
            Texture2D idleTexture = ReadPng(HeroPoseFolder + "Hero_Idle.png");
            float heroPixelsPerUnit = idleTexture.height / HeroHeight;
            Object.DestroyImmediate(idleTexture);
            art.HeroIdle = ImportHeroPose("Idle", heroPixelsPerUnit);
            art.HeroRun = ImportHeroPose("Run", heroPixelsPerUnit);
            art.HeroShoot = ImportHeroPose("Shoot", heroPixelsPerUnit);
            art.HeroHit = ImportHeroPose("Hit", heroPixelsPerUnit);
            art.HeroDown = ImportHeroPose("Down", heroPixelsPerUnit);
            if (File.Exists(HeroSheetPath + ".png"))
            {
                art.HeroClips = ThirdPartyArtImporter.ImportHero(HeroSheetPath, HeroSheetBodyHeight, HeroClipNames, HeroClipFps, HeroShootReleaseFrame);
            }

            // Uma aparência por folha e, no fim, a do atirador (variação de cor de uma das folhas).
            art.MonsterLooks = new EnemyView.EnemyLook[MonsterNames.Length + 1];
            for (int i = 0; i < MonsterNames.Length; i++)
            {
                art.MonsterLooks[i] = ThirdPartyArtImporter.ImportMonster(
                    MonsterSheetFolder + MonsterNames[i], MonsterHeights[i], MonsterClipNames, MonsterClipFps, SheetMaxTextureSize);
            }

            EnemyView.EnemyLook ranged = art.MonsterLooks[RangedLookSource];
            ranged.Scale *= RangedLookScale;
            ranged.Tint = RangedLookTint;
            art.MonsterLooks[MonsterNames.Length] = ranged;

            art.Biomes = File.Exists(LayeredBiomeIndex)
                ? ThirdPartyArtImporter.ImportLayeredBiomes(LayeredBiomeFolder, LayeredBiomeIndex, LayeredBiomeHeight)
                : ImportLegacyBiomes();

            art.Solid = CreateGeneratedSprite("Solid", SolidTextureSize, SolidTextureSize, SolidTextureSize, new Vector2(0.5f, 0.5f), (x, y) => Color.white);
            art.BarFill = CreateGeneratedSprite("BarFill", SolidTextureSize, SolidTextureSize, SolidTextureSize, new Vector2(0f, 0.5f), (x, y) => Color.white);
            art.Arrow = CreateGeneratedSprite("Arrow", ArrowTextureWidth, ArrowTextureHeight, ArrowPixelsPerUnit, new Vector2(0.85f, 0.5f), ArrowPixel);
            art.Chevron = CreateGeneratedSprite("Chevron", ChevronTextureSize, ChevronTextureSize, ChevronTextureSize, new Vector2(0.5f, 0.5f), ChevronPixel);
            art.Circle = CreateGeneratedSprite("Circle", CircleTextureSize, CircleTextureSize, CircleTextureSize, new Vector2(0.5f, 0.5f), CirclePixel);
            art.Shadow = CreateGeneratedSprite("Shadow", ShadowTextureWidth, ShadowTextureHeight, ShadowTextureWidth, new Vector2(0.5f, 0.5f), ShadowPixel);
            art.Character = CreateCharacterMaterial();

            Sprite spark = CreateGeneratedSprite("Spark", SparkTextureSize, SparkTextureSize, SparkTextureSize, new Vector2(0.5f, 0.5f), SparkPixel);
            Sprite star = CreateGeneratedSprite("Star", StarTextureSize, StarTextureSize, StarTextureSize, new Vector2(0.5f, 0.5f), StarPixel);
            art.SparkEffect = CreateEffectMaterial("SparkEffect.mat", AdditiveParticleShader, spark.texture);
            art.StarEffect = CreateEffectMaterial("StarEffect.mat", AdditiveParticleShader, star.texture);
            art.PuffEffect = CreateEffectMaterial("PuffEffect.mat", AlphaParticleShader, spark.texture);
            art.TrailEffect = CreateEffectMaterial("TrailEffect.mat", AdditiveParticleShader, art.Solid.texture);
            art.Coin = CreateGeneratedSprite("Coin", CoinTextureSize, CoinTextureSize, CoinTextureSize, new Vector2(0.5f, 0.5f), CoinPixel);
            ImportSkillArt(art);
        }

        // Efeitos e ícones das habilidades, preparados pelo tools/art/ProcessThirdPartyArt.ps1 (CC0, no Git).
        private static void ImportSkillArt(ArtSet art)
        {
            art.SkillEffects = new FrameClip[SkillEffectFiles.Length];
            for (int i = 0; i < SkillEffectFiles.Length; i++)
            {
                Sprite[] frames = ThirdPartyArtImporter.ImportStrip(SkillArtFolder + SkillEffectFiles[i] + ".png", SkillArtPixelsPerUnit);
                int used = SkillEffectFrames[i];
                if (used > 0 && used < frames.Length)
                {
                    Array.Resize(ref frames, used);
                }

                art.SkillEffects[i] = new FrameClip { Frames = frames, FramesPerSecond = SkillEffectFps[i] };
            }

            art.SkillIcons = ThirdPartyArtImporter.ImportStrip(SkillIconsPath, SkillArtPixelsPerUnit);
            if (art.SkillIcons.Length != SkillOrder.Length)
            {
                throw new InvalidOperationException("SkillIcons.png deveria ter um ícone por habilidade");
            }
        }

        // Moeda de ouro: disco com aro mais escuro, brilho no alto à esquerda e borda suave de 1 pixel.
        private static Color CoinPixel(int x, int y)
        {
            float r = CenteredRadius(x, y, CoinTextureSize);
            float edge = 1f / (CoinTextureSize * 0.5f);
            float alpha = Mathf.Clamp01((1f - r) / edge);
            Color rim = new Color(0.78f, 0.5f, 0.1f);
            Color face = new Color(1f, 0.8f, 0.25f);
            Color color = r > 0.78f ? rim : face;

            // Brilho: mais claro perto de (−0,35; 0,35), em coordenadas de −1 a 1.
            float half = CoinTextureSize * 0.5f;
            float dx = (x + 0.5f - half) / half + 0.35f;
            float dy = (y + 0.5f - half) / half - 0.35f;
            float shine = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) * 2.5f);
            color = Color.Lerp(color, Color.white, shine * 0.7f);
            color.a = alpha;
            return color;
        }

        // Ponto de luz redondo e macio: alfa = (1 − r)², com r = distância ao centro (0 a 1).
        private static Color SparkPixel(int x, int y)
        {
            float r = CenteredRadius(x, y, SparkTextureSize);
            float alpha = r >= 1f ? 0f : (1f - r) * (1f - r);
            return new Color(1f, 1f, 1f, alpha);
        }

        // Estrela de quatro pontas: um miolo redondo mais dois raios finos (horizontal e vertical)
        // que afinam para as pontas. alfa = máx(miolo, raios).
        private static Color StarPixel(int x, int y)
        {
            float half = StarTextureSize * 0.5f;
            float dx = Mathf.Abs((x + 0.5f - half) / half);
            float dy = Mathf.Abs((y + 0.5f - half) / half);
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            float core = Mathf.Pow(Mathf.Clamp01(1f - r * 2.5f), 2f);
            float rays = Mathf.Clamp01(1f - Mathf.Min(dx, dy) * 14f) * Mathf.Pow(Mathf.Clamp01(1f - r), 1.5f);
            return new Color(1f, 1f, 1f, Mathf.Max(core, rays));
        }

        private static float CenteredRadius(int x, int y, int size)
        {
            float half = size * 0.5f;
            float dx = (x + 0.5f - half) / half;
            float dy = (y + 0.5f - half) / half;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        // Material de partícula com um dos shaders nativos (aditivo = brilho que soma luz; alfa =
        // fumaça). Recriado a cada montagem para seguir a textura gerada.
        private static Material CreateEffectMaterial(string fileName, string shaderName, Texture texture)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                throw new InvalidOperationException("Shader de partícula não encontrado: " + shaderName);
            }

            string path = GeneratedArtFolder + "/" + fileName;
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.mainTexture = texture;
            EditorUtility.SetDirty(material);
            return material;
        }

        // Flecha apontando para a direita: penas vermelhas, haste de madeira e ponta escura.
        private static Color ArrowPixel(int x, int y)
        {
            int middle = ArrowTextureHeight / 2;
            int distance = Math.Abs(y - middle);
            const int FletchEnd = 18;
            const int HeadStart = 78;
            if (x >= HeadStart)
            {
                // Triângulo: a meia-altura diminui até a ponta.
                int halfHeight = (ArrowTextureWidth - x) * middle / (ArrowTextureWidth - HeadStart);
                return distance <= halfHeight ? ArrowHeadColor : Color.clear;
            }

            if (x < FletchEnd)
            {
                return distance <= middle - (x % 6) / 2 && distance >= 1 ? ArrowFletchColor : (distance <= 1 ? ArrowShaftColor : Color.clear);
            }

            return distance <= 1 ? ArrowShaftColor : Color.clear;
        }

        // Sombra: elipse branca com borda suave (a cor e a transparência vêm do SpriteRenderer).
        // alfa = (1 − r²)^1,5, com r = distância ao centro normalizada pela elipse.
        private static Color ShadowPixel(int x, int y)
        {
            float dx = (x + 0.5f) / ShadowTextureWidth * 2f - 1f;
            float dy = (y + 0.5f) / ShadowTextureHeight * 2f - 1f;
            float r2 = dx * dx + dy * dy;
            float alpha = r2 >= 1f ? 0f : Mathf.Pow(1f - r2, 1.5f);
            return new Color(1f, 1f, 1f, alpha);
        }

        // Material único dos bonecos com o shader de volume. Recriado a cada montagem para seguir o shader.
        private static Material CreateCharacterMaterial()
        {
            AssetDatabase.ImportAsset(CharacterShaderPath, ImportAssetOptions.ForceUpdate);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(CharacterShaderPath);
            if (shader == null)
            {
                throw new InvalidOperationException("Shader dos bonecos não encontrado em " + CharacterShaderPath);
            }

            string path = GeneratedArtFolder + "/" + CharacterMaterialName;
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = shader;
                EditorUtility.SetDirty(material);
            }

            return material;
        }

        // Boneco com o material de volume e uma sombra no chão (filha da raiz, não do visual animado).
        private static SpriteRenderer AddCharacterSprite(GameObject root, Transform visual, ArtSet art, Sprite sprite, int sortingOrder, out SpriteRenderer shadow)
        {
            SpriteRenderer renderer = AddSprite(visual.gameObject, sprite, sortingOrder);
            renderer.sharedMaterial = art.Character;

            Transform shadowTransform = CreateChild("Shadow", root.transform);
            shadowTransform.SetAsFirstSibling();
            shadow = AddSprite(shadowTransform.gameObject, art.Shadow, ShadowSortingOrder);
            shadow.color = ShadowColor;
            return renderer;
        }

        // Triângulo apontando para cima (a aba gira 180° quando aberta).
        private static Color ChevronPixel(int x, int y)
        {
            int size = ChevronTextureSize;
            int halfWidth = (size - y) / 2;
            return Math.Abs(x - size / 2) <= halfWidth && y < size - 8 && y > 8 ? Color.white : Color.clear;
        }

        // Disco cheio com borda suave de 2 pixels (botão redondo ⓘ).
        private static Color CirclePixel(int x, int y)
        {
            const float EdgePixels = 2f;
            float r = CenteredRadius(x, y, CircleTextureSize);
            float edge = EdgePixels / (CircleTextureSize * 0.5f);
            return new Color(1f, 1f, 1f, Mathf.Clamp01((1f - r) / edge));
        }

        private static Texture2D ReadPng(string path)
        {
            var texture = new Texture2D(2, 2);
            texture.LoadImage(File.ReadAllBytes(path));
            return texture;
        }

        // Cor média da primeira (topo) ou última (base) linha da imagem: preenche o céu acima do fundo
        // e a terra abaixo do chão com a cor que continua a imagem.
        private static Color AverageRowColor(string path, bool top)
        {
            Texture2D texture = ReadPng(path);
            int y = top ? texture.height - 1 : 0; // no Unity a linha 0 é a de baixo
            Color sum = Color.clear;
            for (int x = 0; x < texture.width; x++)
            {
                sum += texture.GetPixel(x, y);
            }

            Color average = sum / texture.width;
            Object.DestroyImmediate(texture);
            average.a = 1f;
            return average;
        }

        // Cenários antigos (fundo distante + chão) no formato de camadas: o fundo encosta em cima do chão.
        private static ParallaxBackground.BiomeLook[] ImportLegacyBiomes()
        {
            var biomes = new ParallaxBackground.BiomeLook[BiomeNames.Length];
            for (int i = 0; i < BiomeNames.Length; i++)
            {
                string farPath = ArtFolder + "/Backgrounds/" + BiomeNames[i] + "Far.png";
                string groundPath = ArtFolder + "/Backgrounds/" + BiomeNames[i] + "Ground.png";
                Sprite far = ImportSprite(farPath, BackgroundPixelsPerUnit, TopCenterPivot, TextureWrapMode.Clamp);
                Sprite ground = ImportSprite(groundPath, BackgroundPixelsPerUnit, TopCenterPivot, TextureWrapMode.Clamp);
                float farHeight = far.bounds.size.y;
                float groundHeight = ground.bounds.size.y;
                float height = farHeight + groundHeight;
                biomes[i] = new ParallaxBackground.BiomeLook
                {
                    Layers = new[]
                    {
                        new ParallaxBackground.BackgroundLayer { Sprite = far, Parallax = LegacyFarParallax, Top = 0f },
                        new ParallaxBackground.BackgroundLayer { Sprite = ground, Parallax = 1f, Top = farHeight / height },
                    },
                    Height = height,
                    FeetLine = (farHeight + BiomeFeetLine[i] * groundHeight) / height,
                    Mirror = true,
                    Sky = AverageRowColor(farPath, top: true),
                    Dirt = AverageRowColor(groundPath, top: false),
                };
            }

            return biomes;
        }

        private static Sprite ImportHeroPose(string pose, float pixelsPerUnit)
        {
            return ImportSprite(HeroPoseFolder + "Hero_" + pose + ".png", pixelsPerUnit, HeroPivot, TextureWrapMode.Clamp);
        }

        private static Sprite ImportSprite(string path, float pixelsPerUnit, Vector2 pivot, TextureWrapMode wrap)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = wrap;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite CreateGeneratedSprite(string name, int width, int height, float pixelsPerUnit, Vector2 pivot, Func<int, int, Color> pixel)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    texture.SetPixel(x, y, pixel(x, y));
                }
            }

            Directory.CreateDirectory(GeneratedArtFolder);
            string path = GeneratedArtFolder + "/" + name + ".png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            return ImportSprite(path, pixelsPerUnit, pivot, TextureWrapMode.Clamp);
        }

        // ---------- Assets e prefabs ----------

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

        // Monstro: raiz nos pés (EnemyView) → Visual (sprite) e Health Bar (fundo + preenchimento).
        private static EnemyView CreateEnemyPrefab(ArtSet art)
        {
            var enemy = new GameObject("Enemy");
            Transform visual = CreateChild("Visual", enemy.transform);
            SpriteRenderer renderer = AddCharacterSprite(enemy, visual, art, art.MonsterLooks[0].Idle.Frames[0], EnemySortingOrder, out SpriteRenderer shadow);

            Transform bar = CreateChild("Health Bar", enemy.transform);
            Transform back = CreateChild("Back", bar);
            AddSprite(back.gameObject, art.Solid, HealthBarSortingOrder).color = HealthBackColor;
            back.localScale = new Vector3(HealthBarSize.x + HealthBarBorder * 2f, HealthBarSize.y + HealthBarBorder * 2f, 1f);

            Transform fill = CreateChild("Fill", bar);
            AddSprite(fill.gameObject, art.BarFill, HealthBarSortingOrder + 1).color = HealthFillColor;
            fill.localPosition = new Vector3(-HealthBarSize.x * 0.5f, 0f, 0f);
            fill.localScale = new Vector3(HealthBarSize.x, HealthBarSize.y, 1f);
            Transform fillPivot = CreateChild("Fill Pivot", bar);
            fillPivot.localPosition = fill.localPosition;
            fill.SetParent(fillPivot, true); // a escala X do pivô (0 a 1) encolhe a barra a partir da esquerda
            bar.gameObject.SetActive(false);

            var view = enemy.AddComponent<EnemyView>();
            SetReference(view, "_visual", visual);
            SetReference(view, "_spriteRenderer", renderer);
            SetReference(view, "_shadow", shadow);
            SetReference(view, "_healthBar", bar);
            SetReference(view, "_healthFill", fillPivot);

            // As aparências têm listas de quadros dentro de structs: mais simples gravar o campo direto
            // (o objeto ainda não é prefab, então o SaveAsPrefabAsset serializa o valor atual).
            SetPrivateField(view, "_looks", art.MonsterLooks);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(enemy, PrefabFolder + "/Enemy.prefab");
            Object.DestroyImmediate(enemy);
            return prefab.GetComponent<EnemyView>();
        }

        private static ArrowView CreateArrowPrefab(ArtSet art)
        {
            var arrow = new GameObject("Arrow");
            SpriteRenderer sprite = AddSprite(arrow, art.Arrow, ArrowSortingOrder);
            var view = arrow.AddComponent<ArrowView>();
            SetReference(view, "_trail", CreateArrowTrail(arrow, art));
            SetReference(view, "_sprite", sprite);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(arrow, PrefabFolder + "/Arrow.prefab");
            Object.DestroyImmediate(arrow);
            return prefab.GetComponent<ArrowView>();
        }

        // Rastro de luz curto atrás da flecha: afina e some até a cauda. Começa desligado; a ArrowView
        // liga quando a flecha já está na saída do arco.
        private static TrailRenderer CreateArrowTrail(GameObject arrow, ArtSet art)
        {
            var trail = arrow.AddComponent<TrailRenderer>();
            trail.time = ArrowTrailSeconds;
            trail.minVertexDistance = ArrowTrailVertexDistance;
            trail.widthMultiplier = ArrowTrailWidth;
            trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            trail.colorGradient = FadeGradient(ArrowTrailColor, ArrowTrailColor.a);
            trail.sharedMaterial = art.TrailEffect;
            trail.sortingOrder = ArrowSortingOrder - 1;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.autodestruct = false;
            trail.emitting = false;
            return trail;
        }

        // Gradiente de uma cor só, com o alfa caindo do valor inicial até 0.
        private static Gradient FadeGradient(Color color, float startAlpha)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(startAlpha, 0f), new GradientAlphaKey(0f, 1f) });
            return gradient;
        }

        // ---------- Efeitos de combate ----------

        // Os três sistemas de partícula do combate, filhos de um objeto com o CombatEffects.
        private static CombatEffects CreateCombatEffects(Transform parent, ArtSet art, SideScrollCamera camera)
        {
            Transform root = CreateChild("Combat Effects", parent);
            var effects = root.gameObject.AddComponent<CombatEffects>();
            SetReference(effects, "_sparks", CreateSparks(root, art));
            SetReference(effects, "_flash", CreateFlash(root, art));
            SetReference(effects, "_puff", CreatePuff(root, art));
            SetReference(effects, "_rise", CreateRise(root, art));
            SetReference(effects, "_camera", camera);
            return effects;
        }

        // Sistema base: espaço do mundo, sem emissão própria (o CombatEffects chama Emit), sempre
        // tocando em laço para as partículas soltas serem simuladas.
        private static ParticleSystem CreateEffectSystem(string name, Transform parent, Material material, int maxParticles)
        {
            Transform child = CreateChild(name, parent);
            var system = child.gameObject.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = system.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;

            var renderer = child.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = EffectSortingOrder;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return system;
        }

        // Faíscas: riscos que voam para todos os lados, caem com a gravidade e encolhem.
        private static ParticleSystem CreateSparks(Transform parent, ArtSet art)
        {
            ParticleSystem system = CreateEffectSystem("Sparks", parent, art.SparkEffect, SparkMaxParticles);
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.38f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.16f);
            main.gravityModifier = 1.4f;

            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.05f;

            SetFadeAndShrink(system, 1f, 0.2f);
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.035f;
            renderer.lengthScale = 1.5f;
            return system;
        }

        // Clarão: uma estrela parada que cresce e some num piscar (o tamanho vem de quem emite).
        private static ParticleSystem CreateFlash(Transform parent, ArtSet art)
        {
            ParticleSystem system = CreateEffectSystem("Flash", parent, art.StarEffect, FlashMaxParticles);
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = 0.14f;
            main.startSpeed = 0f;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;

            SetFadeAndShrink(system, 0.5f, 1.2f);
            return system;
        }

        // Nuvem da morte: bolas macias e claras que se espalham devagar, sobem um pouco e crescem.
        private static ParticleSystem CreatePuff(Transform parent, ArtSet art)
        {
            ParticleSystem system = CreateEffectSystem("Puff", parent, art.PuffEffect, PuffMaxParticles);
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(1f, 1f, 1f, 0.8f);
            main.gravityModifier = -0.15f;

            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.25f;

            SetFadeAndShrink(system, 0.6f, 1.4f);
            return system;
        }

        // Brilhos da subida de nível: estrelinhas que nascem num anel em volta dos pés e sobem
        // desacelerando, como uma coluna de luz dourada (a cor vem de quem emite).
        private static ParticleSystem CreateRise(Transform parent, ArtSet art)
        {
            ParticleSystem system = CreateEffectSystem("Level Up Rise", parent, art.StarEffect, RiseMaxParticles);
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.1f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.32f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = -0.35f; // gravidade invertida: sobe cada vez mais rápido

            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(1.1f, 0.3f, 0.1f);

            SetFadeAndShrink(system, 1f, 0.3f);
            return system;
        }

        // Partículas de clima: caixa do tamanho da tela presa à câmera, emissão contínua e lenta,
        // simuladas no mundo. Cor, vento e gravidade vêm do bioma (AmbientParticles.SetBiome).
        private static AmbientParticles CreateAmbient(Camera camera, ArtSet art)
        {
            Transform child = CreateChild("Ambient Particles", camera.transform);
            child.localPosition = new Vector3(0f, 0f, -CameraDepth); // no plano z = 0, com o mundo
            var system = child.gameObject.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = system.main;
            main.loop = true;
            main.playOnAwake = true;
            main.prewarm = true; // já começa com o ar cheio, sem esperar as primeiras partículas
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = AmbientMaxParticles;
            main.startLifetime = AmbientLifetime;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.25f);

            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = AmbientRate;

            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = AmbientBoxSize;

            // Piscam devagar: aparecem, brilham e somem (alfa 0 → 1 → 0 na vida).
            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            color.color = new ParticleSystem.MinMaxGradient(gradient);

            // Balanço leve de um lado para o outro, como poeira no ar.
            ParticleSystem.NoiseModule noise = system.noise;
            noise.enabled = true;
            noise.strength = 0.35f;
            noise.frequency = 0.3f;
            noise.scrollSpeed = 0.2f;

            var renderer = child.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = art.SparkEffect;
            renderer.sortingOrder = AmbientSortingOrder;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            var ambient = child.gameObject.AddComponent<AmbientParticles>();
            SetReference(ambient, "_system", system);
            SetPrivateField(ambient, "_weathers", AmbientWeathers);
            return ambient;
        }

        // Alfa cai de 1 a 0 durante a vida; o tamanho vai de startScale a endScale.
        private static void SetFadeAndShrink(ParticleSystem system, float startScale, float endScale)
        {
            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = true;
            color.color = new ParticleSystem.MinMaxGradient(FadeGradient(Color.white, 1f));

            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, startScale, 1f, endScale));
        }

        // ---------- Cena ----------

        private static void BuildScene(ArtSet art, GameBalance balance, PlatformSettings platformSettings, EnemyView enemyPrefab, ArrowView arrowPrefab)
        {
            Camera camera = CreateCamera();
            ParallaxBackground background = CreateBackground(art, camera);
            HeroView heroView = CreateHero(art);

            var sideScroll = camera.GetComponent<SideScrollCamera>();
            SetReference(sideScroll, "_target", heroView.transform);
            SetReference(sideScroll, "_background", background);

            WorldPresenter worldPresenter = CreateWorld(art, heroView, enemyPrefab, arrowPrefab, sideScroll, background);
            Hud hud = CreateHud(camera, art);

            var platform = new GameObject("Platform").AddComponent<PlatformRuntime>();
            SetReference(platform, "_settings", platformSettings);

            var bootstrap = new GameObject("Game Bootstrap").AddComponent<GameBootstrap>();
            SetReference(bootstrap, "_balance", balance);
            SetReference(bootstrap, "_worldPresenter", worldPresenter);
            SetReference(bootstrap, "_hudPresenter", hud.Presenter);
            SetReference(bootstrap, "_attributePanel", hud.AttributePanel);
            SetReference(bootstrap, "_rulesPanel", hud.RulesPanel);
            SetReference(bootstrap, "_stageStatusBar", hud.StatusBar);
            SetReference(bootstrap, "_achievementsPanel", hud.AchievementsPanel);
            SetReference(bootstrap, "_achievementToast", hud.Toast);
            SetReference(bootstrap, "_rebirthPanel", hud.RebirthPanel);
            SetReference(bootstrap, "_skillBar", hud.SkillBar);
            SetReference(bootstrap, "_speedButton", hud.SpeedButton);
            SetReference(bootstrap, "_offlinePanel", hud.OfflinePanel);
            SetReference(bootstrap, "_worldCamera", sideScroll);
            SetReference(bootstrap, "_topInsetProbe", hud.TopProbe);
            SetReference(bootstrap, "_bottomInsetProbe", hud.BottomProbe);

            EnsureNoMissingReferences(
                platform,
                bootstrap,
                worldPresenter,
                worldPresenter.GetComponentInChildren<EnemyViewPool>(),
                worldPresenter.GetComponentInChildren<ArrowViewPool>(),
                worldPresenter.GetComponentInChildren<CombatEffects>(),
                worldPresenter.GetComponentInChildren<SkillEffectPlayer>(),
                arrowPrefab,
                hud.SkillBar,
                hud.SpeedButton,
                hud.Presenter,
                hud.DamageNumbers,
                hud.AttributePanel,
                hud.RulesPanel,
                hud.StatusBar,
                hud.Toast,
                hud.AchievementsPanel,
                hud.AchievementsWindow,
                hud.RebirthPanel,
                hud.RebirthWindow,
                hud.OfflinePanel, // a janela dele não tem botão de abrir (abre sozinha): fica fora da checagem
                hud.ExperienceBar,
                hud.ExperienceFlyout,
                hud.GoldFlyout,
                hud.Announcements,
                hud.TopProbe,
                hud.BottomProbe,
                sideScroll,
                background);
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
            camera.clearFlags = CameraClearFlags.SolidColor;

            cameraObject.AddComponent<CameraAspectFitter>();
            cameraObject.AddComponent<SideScrollCamera>();
            return camera;
        }

        // Cenário: até MaxBackgroundLayers camadas × BackgroundTiles cópias, em sequência no array.
        // Cada camada tem a sua ordem de desenho, do fundo (céu) para a frente (chão); todas atrás dos bonecos.
        private static ParallaxBackground CreateBackground(ArtSet art, Camera camera)
        {
            var root = new GameObject("Background");
            var background = root.AddComponent<ParallaxBackground>();

            var tiles = new SpriteRenderer[MaxBackgroundLayers * BackgroundTiles];
            for (int layer = 0; layer < MaxBackgroundLayers; layer++)
            {
                for (int i = 0; i < BackgroundTiles; i++)
                {
                    GameObject tile = CreateChild("Layer " + layer + " Tile " + i, root.transform).gameObject;
                    tiles[layer * BackgroundTiles + i] = AddSprite(tile, null, FirstBackgroundSortingOrder + layer);
                }
            }

            SpriteRenderer dirt = AddSprite(CreateChild("Dirt", root.transform).gameObject, art.Solid, DirtSortingOrder);
            dirt.sprite = art.Solid;

            SetReferenceArray(background, "_tiles", tiles);
            SetInt(background, "_tilesPerLayer", BackgroundTiles);
            SetReference(background, "_dirtFill", dirt);
            SetReference(background, "_camera", camera);
            SetPrivateField(background, "_biomes", art.Biomes);
            return background;
        }

        private static HeroView CreateHero(ArtSet art)
        {
            var hero = new GameObject("Hero");
            Transform visual = CreateChild("Visual", hero.transform);
            bool animated = art.HeroClips.HasFrames;
            Sprite firstSprite = animated ? art.HeroClips.Idle.Frames[0] : art.HeroIdle;
            SpriteRenderer renderer = AddCharacterSprite(hero, visual, art, firstSprite, HeroSortingOrder, out SpriteRenderer shadow);
            var view = hero.AddComponent<HeroView>();
            SetReference(view, "_visual", visual);
            SetReference(view, "_spriteRenderer", renderer);
            SetReference(view, "_shadow", shadow);

            if (animated)
            {
                SetPrivateField(view, "_clips", art.HeroClips);
            }

            var serialized = new SerializedObject(view);
            serialized.FindProperty("_arrowLaunchOffset").vector2Value = animated ? SheetArrowLaunch(firstSprite) : PoseArrowLaunch(art.HeroShoot);
            if (animated)
            {
                serialized.FindProperty("_runBobHeight").floatValue = HeroSheetRunBobHeight;
                serialized.FindProperty("_runSquash").floatValue = 0f;
                serialized.FindProperty("_runLeanDegrees").floatValue = 0f;
                serialized.FindProperty("_runBend").floatValue = 0f;
                serialized.FindProperty("_breathScale").floatValue = HeroSheetBreathScale;
                serialized.FindProperty("_idleSwayBend").floatValue = 0f;
                serialized.FindProperty("_idleTurnDegrees").floatValue = 0f;
                serialized.FindProperty("_recoilDistance").floatValue = HeroSheetRecoilDistance;
                serialized.FindProperty("_recoilBend").floatValue = HeroSheetRecoilBend;
                serialized.FindProperty("_recoilSquash").floatValue = HeroSheetRecoilSquash;
            }

            serialized.FindProperty("_idleSprite").objectReferenceValue = art.HeroIdle;
            serialized.FindProperty("_runSprite").objectReferenceValue = art.HeroRun;
            serialized.FindProperty("_shootSprite").objectReferenceValue = art.HeroShoot;
            serialized.FindProperty("_hitSprite").objectReferenceValue = art.HeroHit;
            serialized.FindProperty("_downSprite").objectReferenceValue = art.HeroDown;
            serialized.FindProperty("_shadowWidthFactor").floatValue = HeroShadowWidthFactor;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // Ponta da flecha em relação aos pés, medida no desenho de disparo (fração da imagem).
        private static Vector2 PoseArrowLaunch(Sprite shoot)
        {
            Bounds bounds = shoot.bounds;
            return new Vector2(
                bounds.min.x + bounds.size.x * HeroArrowLaunchFraction.x,
                bounds.min.y + bounds.size.y * HeroArrowLaunchFraction.y);
        }

        // Ponta da flecha em relação aos pés na folha: pixel da célula (Y de cima) menos o pivô (Y de baixo).
        private static Vector2 SheetArrowLaunch(Sprite frame)
        {
            float cellHeight = frame.rect.height;
            var pixel = new Vector2(HeroSheetArrowLaunchPixel.x, cellHeight - HeroSheetArrowLaunchPixel.y);
            return (pixel - frame.pivot) / frame.pixelsPerUnit;
        }

        private static WorldPresenter CreateWorld(ArtSet art, HeroView heroView, EnemyView enemyPrefab, ArrowView arrowPrefab, SideScrollCamera camera, ParallaxBackground background)
        {
            var world = new GameObject("World");

            var enemyPool = CreateChild("Enemy Pool", world.transform).gameObject.AddComponent<EnemyViewPool>();
            SetReference(enemyPool, "_prefab", enemyPrefab);
            SetInt(enemyPool, "_prewarmCount", EnemyPoolSize);

            var arrowPool = CreateChild("Arrow Pool", world.transform).gameObject.AddComponent<ArrowViewPool>();
            SetReference(arrowPool, "_prefab", arrowPrefab);
            SetInt(arrowPool, "_prewarmCount", ArrowPoolSize);

            var presenter = world.AddComponent<WorldPresenter>();
            SetReference(presenter, "_heroView", heroView);
            SetReference(presenter, "_enemyPool", enemyPool);
            SetReference(presenter, "_arrowPool", arrowPool);
            SetReference(presenter, "_camera", camera);
            SetReference(presenter, "_background", background);
            SetReference(presenter, "_effects", CreateCombatEffects(world.transform, art, camera));
            SetReference(presenter, "_skillEffects", CreateSkillEffects(world.transform, art));
            SetReference(presenter, "_ambient", CreateAmbient(camera.GetComponent<Camera>(), art));
            return presenter;
        }

        // Tocador das explosões e brilhos das habilidades (pool de sprites, acima dos bonecos).
        private static SkillEffectPlayer CreateSkillEffects(Transform parent, ArtSet art)
        {
            var player = CreateChild("Skill Effects", parent).gameObject.AddComponent<SkillEffectPlayer>();
            SetPrivateField(player, "_clips", art.SkillEffects);
            SetInt(player, "_poolSize", SkillEffectPoolSize);
            SetInt(player, "_sortingOrder", EffectSortingOrder);
            return player;
        }

        // ---------- HUD ----------

        private struct Hud
        {
            public HudPresenter Presenter;
            public AttributePanel AttributePanel;
            public ViewportInsetProbe TopProbe;
            public ViewportInsetProbe BottomProbe;
            public ExperienceBar ExperienceBar;
            public ExperienceFlyout ExperienceFlyout;
            public GoldFlyout GoldFlyout;
            public AnnouncementBanner Announcements;
            public DamageNumbers DamageNumbers;
            public RulesPanel RulesPanel;
            public StageStatusBar StatusBar;
            public AchievementToast Toast;
            public AchievementsPanel AchievementsPanel;
            public OverlayWindow AchievementsWindow;
            public RebirthPanel RebirthPanel;
            public OverlayWindow RebirthWindow;
            public OfflinePanel OfflinePanel;
            public SkillBar SkillBar;
            public SpeedButton SpeedButton;
        }

        private static Hud CreateHud(Camera camera, ArtSet art)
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
            SetReference(safeArea.gameObject.AddComponent<SafeAreaFitter>(), "_canvasCamera", camera);

            var hud = new Hud();
            // Primeiro: os números de dano ficam por baixo de toda a HUD.
            hud.DamageNumbers = CreateDamageNumbers(safeArea, canvas, camera, art.Font);

            TMP_Text gold, stage, level, health;
            hud.TopProbe = CreateTopBar(safeArea, camera, art, out gold, out stage, out level, out health, out ExperienceBar experienceBar, out Button infoButton);
            hud.AttributePanel = CreateAttributePanel(safeArea, camera, art, out hud.BottomProbe, out hud.SkillBar);
            hud.StatusBar = CreateStageStatusBar(safeArea, art, out Button achievementsButton, out Button rebirthButton, out hud.SpeedButton);
            hud.Toast = CreateAchievementToast(safeArea, art);
            hud.Announcements = CreateAnnouncementBanner(safeArea, art);

            // Por último: os números de XP voam por cima da barra do topo e da aba.
            ExperienceFlyout flyout = CreateExperienceFlyout(safeArea, canvas, camera, art.Font, experienceBar);
            SetReference(experienceBar, "_flyout", flyout);
            hud.GoldFlyout = CreateGoldFlyout(safeArea, canvas, camera, art, gold);

            // Por cima de tudo: as janelas ("Como jogar" pelo ⓘ, conquistas, Renascer, "Bem-vindo de volta").
            hud.RulesPanel = CreateRulesPanel(canvasObject.transform, camera, art, infoButton);
            hud.AchievementsPanel = CreateAchievementsPanel(canvasObject.transform, camera, art, achievementsButton, out hud.AchievementsWindow);
            hud.RebirthPanel = CreateRebirthPanel(canvasObject.transform, camera, art, rebirthButton, out hud.RebirthWindow);
            hud.OfflinePanel = CreateOfflinePanel(canvasObject.transform, camera, art);

            hud.Presenter = canvasObject.AddComponent<HudPresenter>();
            SetReference(hud.Presenter, "_goldText", gold);
            SetReference(hud.Presenter, "_stageText", stage);
            SetReference(hud.Presenter, "_heroLevelText", level);
            SetReference(hud.Presenter, "_heroHealthText", health);
            SetReference(hud.Presenter, "_experienceBar", experienceBar);
            SetReference(hud.Presenter, "_experienceFlyout", flyout);
            SetReference(hud.Presenter, "_damageNumbers", hud.DamageNumbers);
            SetReference(hud.Presenter, "_goldFlyout", hud.GoldFlyout);
            SetReference(hud.Presenter, "_announcements", hud.Announcements);
            SetReference(hud.Presenter, "_levelPunch", level.gameObject.AddComponent<UiPunch>());
            hud.ExperienceBar = experienceBar;
            hud.ExperienceFlyout = flyout;
            return hud;
        }

        // Barra de XP: fundo escuro, preenchimento que cresce da esquerda e o texto "12 / 30 XP" por cima.
        private static ExperienceBar CreateExperienceBar(RectTransform topBar, ArtSet art)
        {
            float bottom = ExperienceBarBottomMargin;
            RectTransform frame = CreateRect("Experience Bar", topBar, Vector2.zero, new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, bottom), new Vector2(-HudMargin * 2f, ExperienceBarHeight));
            var background = frame.gameObject.AddComponent<Image>();
            background.sprite = art.Solid;
            background.color = ExperienceBackColor;
            background.raycastTarget = false;

            RectTransform fill = CreateRect("Fill", frame, Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            fill.offsetMin = new Vector2(ExperienceBarInset, ExperienceBarInset);
            fill.offsetMax = new Vector2(-ExperienceBarInset, -ExperienceBarInset);
            var fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.sprite = art.Solid;
            fillImage.color = ExperienceFillColor;
            fillImage.raycastTarget = false;

            TMP_Text text = CreateText("Text", frame, art.Font, new Vector2(0.5f, 0.5f), Vector2.zero, ExperienceFontSize, TextAlignmentOptions.Center);
            text.rectTransform.sizeDelta = new Vector2(ReferenceResolution.x - HudMargin * 2f, ExperienceBarHeight);

            var bar = frame.gameObject.AddComponent<ExperienceBar>();
            SetReference(bar, "_fill", fill);
            SetReference(bar, "_text", text);
            SetReference(bar, "_punchTarget", frame);
            return bar;
        }

        // Camada dos números de dano, com Canvas próprio: os números se mexem todo quadro e, assim,
        // só esta camada é refeita (a HUD parada não). Fica atrás da barra do topo e da aba.
        private static DamageNumbers CreateDamageNumbers(RectTransform safeArea, Canvas canvas, Camera camera, TMP_FontAsset font)
        {
            RectTransform layer = CreateRect("Damage Numbers", safeArea, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            layer.gameObject.AddComponent<Canvas>();
            TMP_Text template = CreateText("Damage Number", layer, font, new Vector2(0.5f, 0.5f), Vector2.zero, DamageFontSize, TextAlignmentOptions.Center);
            template.outlineWidth = DamageOutlineWidth;
            template.outlineColor = Color.black;

            var numbers = layer.gameObject.AddComponent<DamageNumbers>();
            SetReference(numbers, "_worldCamera", camera);
            SetReference(numbers, "_canvas", canvas);
            SetReference(numbers, "_template", template);
            return numbers;
        }

        // Camada que cobre a tela inteira com o pool de números "+X XP" (não recebe toque).
        private static ExperienceFlyout CreateExperienceFlyout(RectTransform safeArea, Canvas canvas, Camera camera, TMP_FontAsset font, ExperienceBar bar)
        {
            RectTransform layer = CreateRect("Experience Flyout", safeArea, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            TMP_Text template = CreateText("XP Number", layer, font, new Vector2(0.5f, 0.5f), Vector2.zero, ExperienceFlyoutFontSize, TextAlignmentOptions.Center);
            template.color = ExperienceTextColor;
            template.outlineWidth = ExperienceOutlineWidth;
            template.outlineColor = Color.black;

            var flyout = layer.gameObject.AddComponent<ExperienceFlyout>();
            SetReference(flyout, "_worldCamera", camera);
            SetReference(flyout, "_canvas", canvas);
            SetReference(flyout, "_target", (RectTransform)bar.transform);
            SetReference(flyout, "_bar", bar);
            SetReference(flyout, "_template", template);
            return flyout;
        }

        // Camada das moedas que voam do monstro ao ouro (não recebe toque). O texto do ouro ganha o pulo.
        private static GoldFlyout CreateGoldFlyout(RectTransform safeArea, Canvas canvas, Camera camera, ArtSet art, TMP_Text gold)
        {
            RectTransform layer = CreateRect("Gold Flyout", safeArea, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            layer.gameObject.AddComponent<Canvas>(); // Canvas próprio: as moedas em voo não refazem a HUD toda
            RectTransform coinRect = CreateRect("Coin", layer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(CoinSize, CoinSize));
            var coin = coinRect.gameObject.AddComponent<Image>();
            coin.sprite = art.Coin;
            coin.raycastTarget = false;

            // O ouro fica alinhado à esquerda: o alvo é um ponto no começo do texto, não o centro da caixa.
            RectTransform target = CreateRect("Coin Target", gold.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(LargeFontSize, 0f), new Vector2(LargeFontSize, LargeFontSize));

            var flyout = layer.gameObject.AddComponent<GoldFlyout>();
            SetReference(flyout, "_worldCamera", camera);
            SetReference(flyout, "_canvas", canvas);
            SetReference(flyout, "_target", target);
            SetReference(flyout, "_targetPunch", gold.gameObject.AddComponent<UiPunch>());
            SetReference(flyout, "_template", coin);
            return flyout;
        }

        // Anúncio grande ("Fase 12" e o subtítulo) no meio do campo de batalha, sem fundo e com contorno
        // preto para ler sobre qualquer cenário. Começa invisível; não recebe toque.
        private static AnnouncementBanner CreateAnnouncementBanner(RectTransform safeArea, ArtSet art)
        {
            Vector2 anchor = new Vector2(0.5f, BannerCenterY);
            RectTransform rect = CreateRect("Announcement", safeArea, new Vector2(0f, BannerCenterY), new Vector2(1f, BannerCenterY), anchor, Vector2.zero, new Vector2(0f, BannerHeight));
            rect.gameObject.AddComponent<Canvas>(); // Canvas próprio: a animação não refaz a HUD toda
            var group = rect.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            RectTransform content = CreateRect("Content", rect, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            TMP_Text title = CreateText("Title", content, art.Font, new Vector2(0.5f, 0.5f), new Vector2(0f, BannerSubtitleFontSize * 0.6f), BannerTitleFontSize, TextAlignmentOptions.Center);
            title.rectTransform.sizeDelta = new Vector2(ReferenceResolution.x, BannerTitleFontSize * 1.4f);
            title.outlineWidth = BannerOutlineWidth;
            title.outlineColor = Color.black;
            title.fontStyle = FontStyles.Bold;

            TMP_Text subtitle = CreateText("Subtitle", content, art.Font, new Vector2(0.5f, 0.5f), new Vector2(0f, -BannerTitleFontSize * 0.55f), BannerSubtitleFontSize, TextAlignmentOptions.Center);
            subtitle.rectTransform.sizeDelta = new Vector2(ReferenceResolution.x - HudMargin * 2f, BannerSubtitleFontSize * 1.5f);
            subtitle.color = BannerSubtitleColor;
            subtitle.outlineWidth = BannerOutlineWidth;
            subtitle.outlineColor = Color.black;

            var banner = rect.gameObject.AddComponent<AnnouncementBanner>();
            SetReference(banner, "_group", group);
            SetReference(banner, "_content", content);
            SetReference(banner, "_title", title);
            SetReference(banner, "_subtitle", subtitle);
            return banner;
        }

        // Barra do topo, escura e translúcida, para o texto ler bem sobre o céu.
        private static ViewportInsetProbe CreateTopBar(RectTransform safeArea, Camera camera, ArtSet art, out TMP_Text gold, out TMP_Text stage, out TMP_Text level, out TMP_Text health, out ExperienceBar experienceBar, out Button infoButton)
        {
            TMP_FontAsset font = art.Font;
            RectTransform topBar = CreateRect("Top Bar", safeArea, new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, TopBarHeight));
            topBar.gameObject.AddComponent<Image>().color = TopBarColor;

            gold = CreateText("Gold", topBar, font, new Vector2(0f, 1f), new Vector2(HudMargin, -HudMargin), LargeFontSize, TextAlignmentOptions.TopLeft);
            gold.color = AccentTextColor;
            stage = CreateText("Stage", topBar, font, new Vector2(0.5f, 1f), new Vector2(0f, -HudMargin), LargeFontSize, TextAlignmentOptions.Top);
            // O nível fica à esquerda do botão ⓘ, que ocupa o canto direito da primeira linha.
            level = CreateText("Hero Level", topBar, font, new Vector2(1f, 1f), new Vector2(-HudMargin - InfoButtonSize - InfoButtonGap, -HudMargin), LargeFontSize, TextAlignmentOptions.TopRight);
            health = CreateText("Hero Health", topBar, font, new Vector2(0.5f, 1f), new Vector2(0f, -HudMargin - LargeFontSize * 1.6f), SmallFontSize, TextAlignmentOptions.Top);
            experienceBar = CreateExperienceBar(topBar, art);
            infoButton = CreateInfoButton(topBar, art);

            var probe = topBar.gameObject.AddComponent<ViewportInsetProbe>();
            SetEnum(probe, "_edge", (int)ViewportInsetProbe.Edge.Top);
            SetReference(probe, "_camera", camera);
            return probe;
        }

        // Botão redondo "i" no canto direito da primeira linha do topo, na altura do texto do nível.
        private static Button CreateInfoButton(RectTransform topBar, ArtSet art)
        {
            Vector2 position = new Vector2(-HudMargin, -HudMargin - LargeFontSize * 0.75f);
            RectTransform rect = CreateRect("Info Button", topBar, Vector2.one, Vector2.one, new Vector2(1f, 0.5f), position, new Vector2(InfoButtonSize, InfoButtonSize));
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = art.Circle;
            image.color = InfoButtonColor;
            var button = rect.gameObject.AddComponent<Button>();

            TMP_Text label = CreateText("Label", rect, art.Font, new Vector2(0.5f, 0.5f), Vector2.zero, InfoFontSize, TextAlignmentOptions.Center);
            label.rectTransform.sizeDelta = new Vector2(InfoButtonSize, InfoButtonSize);
            label.color = AccentTextColor;
            label.text = "i";
            return button;
        }

        // Peças de uma janela por cima do jogo, devolvidas pelo CreateOverlay.
        private struct OverlayParts
        {
            public RectTransform Root;
            public RectTransform Overlay;
            public RectTransform Body;
            public Button Close;
            public Button Backdrop;
        }

        // Janela por cima de tudo: fundo escuro na tela inteira (tocar fecha) e, dentro da área segura, a
        // janela com título, X e o corpo (Body) livre para o conteúdo. Canvas próprio: abrir, fechar e
        // rolar não refazem o resto da HUD. Começa fechada.
        private static OverlayParts CreateOverlay(Transform canvasRoot, Camera camera, ArtSet art, string name, string titleText, Vector2 margin, int sortingOrder)
        {
            var parts = new OverlayParts();
            parts.Root = CreateRect(name, canvasRoot, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            parts.Overlay = CreateRect("Overlay", parts.Root, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var overlayCanvas = parts.Overlay.gameObject.AddComponent<Canvas>();
            overlayCanvas.overrideSorting = true;
            overlayCanvas.sortingOrder = sortingOrder;
            parts.Overlay.gameObject.AddComponent<GraphicRaycaster>(); // Canvas filho precisa do seu para receber toque

            RectTransform backdrop = CreateRect("Backdrop", parts.Overlay, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var backdropImage = backdrop.gameObject.AddComponent<Image>();
            backdropImage.sprite = art.Solid;
            backdropImage.color = RulesBackdropColor;
            parts.Backdrop = backdrop.gameObject.AddComponent<Button>();
            parts.Backdrop.transition = Selectable.Transition.None;

            RectTransform safe = CreateRect("Safe Area", parts.Overlay, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            SetReference(safe.gameObject.AddComponent<SafeAreaFitter>(), "_canvasCamera", camera);

            RectTransform window = CreateRect("Window", safe, margin, Vector2.one - margin, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            window.gameObject.AddComponent<Image>().color = SheetColor; // a janela segura o toque: só o fundo fecha

            RectTransform header = CreateRect("Header", window, new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, RulesHeaderHeight));
            header.gameObject.AddComponent<Image>().color = SheetHeaderColor;
            TMP_Text title = CreateText("Title", header, art.Font, new Vector2(0f, 0.5f), new Vector2(RulesPadding, 0f), MediumFontSize, TextAlignmentOptions.Left);
            title.rectTransform.pivot = new Vector2(0f, 0.5f);
            title.color = AccentTextColor;
            title.text = titleText;

            float closeInset = (RulesHeaderHeight - RulesCloseSize) * 0.5f;
            RectTransform close = CreateRect("Close", header, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-closeInset, 0f), new Vector2(RulesCloseSize, RulesCloseSize));
            close.gameObject.AddComponent<Image>().color = RulesCloseColor;
            parts.Close = close.gameObject.AddComponent<Button>();
            TMP_Text closeLabel = CreateText("Label", close, art.Font, new Vector2(0.5f, 0.5f), Vector2.zero, LargeFontSize, TextAlignmentOptions.Center);
            closeLabel.rectTransform.sizeDelta = new Vector2(RulesCloseSize, RulesCloseSize);
            closeLabel.text = "X";

            parts.Body = CreateRect("Body", window, Vector2.zero, Vector2.one, new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            parts.Body.offsetMax = new Vector2(0f, -RulesHeaderHeight);
            parts.Body.offsetMin = Vector2.zero;
            parts.Overlay.gameObject.SetActive(false); // começa fechada
            return parts;
        }

        // Componente que abre e fecha a janela (X, toque fora, Esc/Voltar); o botão de abrir é opcional.
        private static OverlayWindow AddOverlayWindow(in OverlayParts parts, Button openButton)
        {
            var window = parts.Root.gameObject.AddComponent<OverlayWindow>();
            if (openButton != null)
            {
                SetReference(window, "_openButton", openButton);
            }

            SetReference(window, "_closeButton", parts.Close);
            SetReference(window, "_backdropButton", parts.Backdrop);
            SetReference(window, "_overlay", parts.Overlay.gameObject);
            return window;
        }

        // Texto com rolagem ocupando a área informada: arrastar com o dedo ou o mouse, ou a roda do mouse no PC.
        private static ScrollRect CreateScrollText(RectTransform area, ArtSet art, out TMP_Text body)
        {
            RectTransform viewport = CreateRect("Viewport", area, Vector2.zero, Vector2.one, new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            viewport.gameObject.AddComponent<Image>().color = Color.clear; // recebe o arrasto
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = CreateRect("Content", viewport, new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            int padding = Mathf.RoundToInt(RulesPadding);
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            body = CreateText("Text", content, art.Font, new Vector2(0f, 1f), Vector2.zero, RulesFontSize, TextAlignmentOptions.TopLeft);
            body.fontStyle = FontStyles.Normal;
            body.textWrappingMode = TextWrappingModes.Normal;
            body.richText = true;
            body.lineSpacing = RulesLineSpacing;

            var scroll = area.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = RulesScrollSensitivity;
            return scroll;
        }

        // Texto fixo (sem rolagem) preenchendo a parte de cima da área, acima do botão do rodapé.
        private static TMP_Text CreateWindowText(RectTransform area, ArtSet art)
        {
            TMP_Text text = CreateText("Text", area, art.Font, new Vector2(0f, 1f), Vector2.zero, WindowFontSize, TextAlignmentOptions.TopLeft);
            RectTransform rect = text.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(RulesPadding, WindowButtonHeight + RulesPadding * 2f);
            rect.offsetMax = new Vector2(-RulesPadding, -RulesPadding);
            text.fontStyle = FontStyles.Normal;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.richText = true;
            text.lineSpacing = RulesLineSpacing;
            return text;
        }

        // Botão largo no rodapé da janela (Renascer, Coletar).
        private static Button CreateWindowButton(RectTransform area, ArtSet art, string labelText, Color color, out TMP_Text label)
        {
            RectTransform rect = CreateRect("Button", area, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, RulesPadding), new Vector2(-RulesPadding * 2f, WindowButtonHeight));
            rect.gameObject.AddComponent<Image>().color = color;
            var button = rect.gameObject.AddComponent<Button>();
            label = CreateText("Label", rect, art.Font, new Vector2(0.5f, 0.5f), Vector2.zero, MediumFontSize, TextAlignmentOptions.Center);
            label.rectTransform.sizeDelta = new Vector2(ReferenceResolution.x, WindowButtonHeight);
            label.color = ButtonTextColor;
            label.text = labelText;
            return button;
        }

        // Tela "Como jogar": janela com o texto das regras, com rolagem.
        private static RulesPanel CreateRulesPanel(Transform canvasRoot, Camera camera, ArtSet art, Button openButton)
        {
            OverlayParts parts = CreateOverlay(canvasRoot, camera, art, "Rules", "Como jogar", RulesWindowMarginFraction, RulesSortingOrder);
            ScrollRect scroll = CreateScrollText(parts.Body, art, out TMP_Text body);

            var panel = parts.Root.gameObject.AddComponent<RulesPanel>();
            SetReference(panel, "_openButton", openButton);
            SetReference(panel, "_closeButton", parts.Close);
            SetReference(panel, "_backdropButton", parts.Backdrop);
            SetReference(panel, "_overlay", parts.Overlay.gameObject);
            SetReference(panel, "_content", body);
            SetReference(panel, "_scroll", scroll);
            return panel;
        }

        // Tela de conquistas: lista com rolagem, aberta pelo botão "Conquistas" da faixa da fase.
        private static AchievementsPanel CreateAchievementsPanel(Transform canvasRoot, Camera camera, ArtSet art, Button openButton, out OverlayWindow window)
        {
            OverlayParts parts = CreateOverlay(canvasRoot, camera, art, "Achievements", "Conquistas", RulesWindowMarginFraction, RulesSortingOrder);
            window = AddOverlayWindow(parts, openButton);
            ScrollRect scroll = CreateScrollText(parts.Body, art, out TMP_Text body);

            var panel = parts.Root.gameObject.AddComponent<AchievementsPanel>();
            SetReference(panel, "_window", window);
            SetReference(panel, "_content", body);
            SetReference(panel, "_scroll", scroll);
            return panel;
        }

        // Tela do Renascer: Almas, ganho e o botão (que pede confirmação).
        private static RebirthPanel CreateRebirthPanel(Transform canvasRoot, Camera camera, ArtSet art, Button openButton, out OverlayWindow window)
        {
            OverlayParts parts = CreateOverlay(canvasRoot, camera, art, "Rebirth", "Renascer", SmallWindowMarginFraction, RulesSortingOrder);
            window = AddOverlayWindow(parts, openButton);
            TMP_Text text = CreateWindowText(parts.Body, art);
            Button button = CreateWindowButton(parts.Body, art, "Renascer", ButtonColor, out TMP_Text label);

            var panel = parts.Root.gameObject.AddComponent<RebirthPanel>();
            SetReference(panel, "_window", window);
            SetReference(panel, "_content", text);
            SetReference(panel, "_rebirthButton", button);
            SetReference(panel, "_rebirthButtonLabel", label);
            return panel;
        }

        // Tela "Bem-vindo de volta": abre sozinha com o resumo offline, por cima das outras janelas.
        private static OfflinePanel CreateOfflinePanel(Transform canvasRoot, Camera camera, ArtSet art)
        {
            OverlayParts parts = CreateOverlay(canvasRoot, camera, art, "Offline Report", "Bem-vindo de volta!", SmallWindowMarginFraction, OfflineSortingOrder);
            OverlayWindow window = AddOverlayWindow(parts, null);
            TMP_Text text = CreateWindowText(parts.Body, art);
            Button collect = CreateWindowButton(parts.Body, art, "Coletar", PlusButtonColor, out _);

            var panel = parts.Root.gameObject.AddComponent<OfflinePanel>();
            SetReference(panel, "_window", window);
            SetReference(panel, "_content", text);
            SetReference(panel, "_collectButton", collect);
            return panel;
        }

        // Faixa da fase abaixo da barra do topo: [Conquistas] andamento [Renascer] e o "Enfrentar chefe"
        // embaixo (só aparece em treino). Os botões são do uGUI: toque e clique funcionam igual.
        private static StageStatusBar CreateStageStatusBar(RectTransform safeArea, ArtSet art, out Button achievementsButton, out Button rebirthButton, out SpeedButton speedButton)
        {
            float top = -TopBarHeight - StatusStripGap;
            RectTransform strip = CreateRect("Stage Status", safeArea, new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), new Vector2(0f, top), new Vector2(-HudMargin * 2f, StatusStripHeight));

            achievementsButton = CreateStripButton(strip, art, "Conquistas", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
            rebirthButton = CreateStripButton(strip, art, "Renascer", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));

            float statusInset = StripButtonWidth + StatusStripGap;
            RectTransform statusBack = CreateRect("Status", strip, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            statusBack.offsetMin = new Vector2(statusInset, 0f);
            statusBack.offsetMax = new Vector2(-statusInset, 0f);
            var back = statusBack.gameObject.AddComponent<Image>();
            back.sprite = art.Solid;
            back.color = StripBackColor;
            back.raycastTarget = false;
            TMP_Text status = CreateText("Text", statusBack, art.Font, new Vector2(0.5f, 0.5f), Vector2.zero, StripFontSize, TextAlignmentOptions.Center);
            status.richText = true;

            RectTransform challengeRect = CreateRect("Challenge Boss", strip, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -StatusStripGap), ChallengeButtonSize);
            challengeRect.gameObject.AddComponent<Image>().color = ChallengeButtonColor;
            var challenge = challengeRect.gameObject.AddComponent<Button>();
            TMP_Text challengeLabel = CreateText("Label", challengeRect, art.Font, new Vector2(0.5f, 0.5f), Vector2.zero, StripFontSize, TextAlignmentOptions.Center);
            challengeLabel.rectTransform.sizeDelta = ChallengeButtonSize;
            challengeLabel.text = "Enfrentar chefe";
            challengeRect.gameObject.SetActive(false); // só em treino

            speedButton = CreateSpeedButton(strip, art);

            var bar = strip.gameObject.AddComponent<StageStatusBar>();
            SetReference(bar, "_statusText", status);
            SetReference(bar, "_challengeButton", challenge);
            return bar;
        }

        // Botão 1x/2x/3x logo abaixo de "Conquistas", no canto esquerdo do campo de batalha (céu e copas
        // das árvores: não cobre o herói nem os monstros). O "Enfrentar chefe" fica no meio, sem encostar.
        private static SpeedButton CreateSpeedButton(RectTransform strip, ArtSet art)
        {
            RectTransform rect = CreateRect("Speed", strip, Vector2.zero, Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, -StatusStripGap), SpeedButtonSize);
            var background = rect.gameObject.AddComponent<Image>();
            background.sprite = art.Solid;
            var button = rect.gameObject.AddComponent<Button>();
            TMP_Text label = CreateText("Label", rect, art.Font, new Vector2(0.5f, 0.5f), Vector2.zero, StripButtonFontSize, TextAlignmentOptions.Center);
            label.rectTransform.sizeDelta = SpeedButtonSize;
            label.text = "1x";

            var speed = rect.gameObject.AddComponent<SpeedButton>();
            SetReference(speed, "_button", button);
            SetReference(speed, "_label", label);
            SetReference(speed, "_background", background);
            return speed;
        }

        private static Button CreateStripButton(RectTransform strip, ArtSet art, string labelText, Vector2 anchor, Vector2 pivot)
        {
            RectTransform rect = CreateRect(labelText, strip, anchor, anchor, pivot, Vector2.zero, new Vector2(StripButtonWidth, StatusStripHeight));
            rect.gameObject.AddComponent<Image>().color = InfoButtonColor;
            var button = rect.gameObject.AddComponent<Button>();
            TMP_Text label = CreateText("Label", rect, art.Font, new Vector2(0.5f, 0.5f), Vector2.zero, StripButtonFontSize, TextAlignmentOptions.Center);
            label.rectTransform.sizeDelta = new Vector2(StripButtonWidth, StatusStripHeight);
            label.color = AccentTextColor;
            label.text = labelText;
            return button;
        }

        // Aviso de conquista: faixa escura abaixo da faixa da fase, transparente até uma conquista sair.
        // Não recebe toque (não atrapalha nada embaixo).
        private static AchievementToast CreateAchievementToast(RectTransform safeArea, ArtSet art)
        {
            float top = -TopBarHeight - StatusStripGap * 3f - StatusStripHeight - ChallengeButtonSize.y;
            RectTransform rect = CreateRect("Achievement Toast", safeArea, new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), new Vector2(0f, top), new Vector2(-HudMargin * 2f, ToastHeight));
            var back = rect.gameObject.AddComponent<Image>();
            back.sprite = art.Solid;
            back.color = ToastBackColor;
            back.raycastTarget = false;
            var group = rect.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            TMP_Text text = CreateText("Text", rect, art.Font, new Vector2(0.5f, 0.5f), Vector2.zero, ToastFontSize, TextAlignmentOptions.Center);
            text.rectTransform.sizeDelta = new Vector2(ReferenceResolution.x - HudMargin * 4f, ToastHeight);
            text.richText = true;
            text.textWrappingMode = TextWrappingModes.Normal;

            var toast = rect.gameObject.AddComponent<AchievementToast>();
            SetReference(toast, "_group", group);
            SetReference(toast, "_text", text);
            return toast;
        }

        // Aba de atributos: cabeçalho (abre/fecha, ouro disponível) e uma linha por atributo.
        private static AttributePanel CreateAttributePanel(RectTransform safeArea, Camera camera, ArtSet art, out ViewportInsetProbe probe, out SkillBar skillBar)
        {
            TMP_FontAsset font = art.Font;
            RectTransform sheet = CreateRect("Attribute Panel", safeArea, Vector2.zero, new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, SheetCollapsedHeight));
            sheet.gameObject.AddComponent<Image>().color = SheetColor;
            sheet.gameObject.AddComponent<RectMask2D>(); // linhas abaixo da altura atual ficam recortadas

            // Cabeçalho, sempre visível.
            RectTransform header = CreateRect("Header", sheet, new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, SheetCollapsedHeight));
            header.gameObject.AddComponent<Image>().color = SheetHeaderColor;

            RectTransform toggleRect = CreateRect("Toggle", header, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            toggleRect.gameObject.AddComponent<Image>().color = Color.clear; // área de toque invisível
            var toggle = toggleRect.gameObject.AddComponent<Button>();

            RectTransform chevron = CreateRect("Chevron", toggleRect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(HudMargin + ChevronSize.x * 0.5f, 0f), ChevronSize);
            var chevronImage = chevron.gameObject.AddComponent<Image>();
            chevronImage.sprite = art.Chevron;
            chevronImage.color = AccentTextColor;
            chevronImage.raycastTarget = false;

            float textLeft = HudMargin * 2f + ChevronSize.x;
            TMP_Text title = CreateText("Title", toggleRect, font, new Vector2(0f, 0.5f), new Vector2(textLeft, MediumFontSize * 0.55f), MediumFontSize, TextAlignmentOptions.Left);
            title.rectTransform.pivot = new Vector2(0f, 0.5f);
            title.text = "Atributos";
            TMP_Text goldText = CreateText("Gold", toggleRect, font, new Vector2(0f, 0.5f), new Vector2(textLeft, -SmallFontSize * 0.7f), SmallFontSize, TextAlignmentOptions.Left);
            goldText.rectTransform.pivot = new Vector2(0f, 0.5f);
            goldText.color = AccentTextColor;

            // Criada depois do botão de abrir/fechar: fica por cima dele e recebe o toque primeiro.
            skillBar = CreateSkillBar(header, art);

            // Corpo com as linhas; só recebe toque com a aba aberta (CanvasGroup controlado pela aba).
            RectTransform body = CreateRect("Body", sheet, Vector2.zero, Vector2.one, new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            body.offsetMax = new Vector2(0f, -SheetCollapsedHeight);
            body.offsetMin = Vector2.zero;
            var bodyGroup = body.gameObject.AddComponent<CanvasGroup>();

            var panel = sheet.gameObject.AddComponent<AttributePanel>();
            var serialized = new SerializedObject(panel);
            SerializedProperty rows = serialized.FindProperty("_rows");
            rows.arraySize = AttributeOrder.Length;
            RectTransform rowsContent = CreateAttributeScroll(body);
            for (int i = 0; i < AttributeOrder.Length; i++)
            {
                CreateAttributeRow(rowsContent, font, i, out TMP_Text value, out TMP_Text spent, out Button plus, out TMP_Text count, out TMP_Text cost);
                SerializedProperty row = rows.GetArrayElementAtIndex(i);
                row.FindPropertyRelative("Attribute").intValue = (int)AttributeOrder[i];
                row.FindPropertyRelative("ValueText").objectReferenceValue = value;
                row.FindPropertyRelative("SpentText").objectReferenceValue = spent;
                row.FindPropertyRelative("PlusButton").objectReferenceValue = plus;
                row.FindPropertyRelative("CountText").objectReferenceValue = count;
                row.FindPropertyRelative("CostText").objectReferenceValue = cost;
            }

            RectTransform amountRow = CreateAmountRow(body, font);
            SerializedProperty amounts = serialized.FindProperty("_amountOptions");
            amounts.arraySize = AttributeAmounts.Length;
            for (int i = 0; i < AttributeAmounts.Length; i++)
            {
                Button button = CreateAmountButton(amountRow, font, i, out Image background);
                SerializedProperty option = amounts.GetArrayElementAtIndex(i);
                option.FindPropertyRelative("Amount").intValue = AttributeAmounts[i];
                option.FindPropertyRelative("Button").objectReferenceValue = button;
                option.FindPropertyRelative("Background").objectReferenceValue = background;
            }

            serialized.FindProperty("_amountSelectedColor").colorValue = ButtonColor;
            serialized.FindProperty("_amountNormalColor").colorValue = AmountNormalColor;
            serialized.FindProperty("_collapsedHeight").floatValue = SheetCollapsedHeight;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            SetReference(panel, "_sheet", sheet);
            SetReference(panel, "_heightReference", safeArea);
            SetReference(panel, "_toggleButton", toggle);
            SetReference(panel, "_chevron", chevron);
            SetReference(panel, "_body", bodyGroup);
            SetReference(panel, "_goldText", goldText);

            probe = sheet.gameObject.AddComponent<ViewportInsetProbe>();
            SetEnum(probe, "_edge", (int)ViewportInsetProbe.Edge.Bottom);
            SetReference(probe, "_camera", camera);
            return panel;
        }

        // Área das linhas de atributo, abaixo da linha de quantidade, com rolagem vertical: com oito
        // atributos as linhas passam da altura da aba aberta. Rola arrastando (toque ou mouse) e com a
        // roda do mouse; os botões "+" continuam funcionando porque o ScrollRect só rouba o toque depois
        // que o dedo se move além do limite de arrasto do EventSystem.
        private static RectTransform CreateAttributeScroll(RectTransform body)
        {
            RectTransform viewport = CreateRect("Rows Viewport", body, Vector2.zero, Vector2.one, new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            viewport.offsetMax = new Vector2(0f, -AmountRowHeight);
            viewport.offsetMin = Vector2.zero;
            viewport.gameObject.AddComponent<Image>().color = Color.clear; // recebe o arrasto entre as linhas
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = CreateRect("Rows", viewport, new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, AttributeOrder.Length * RowHeight));

            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = RulesScrollSensitivity;
            return content;
        }

        // Linha no topo do corpo da aba: "Quantidade" e os botões +1/+10/+100/Máx, alinhados à direita
        // (na coluna dos "+", para o polegar ir direto de um para o outro).
        private static RectTransform CreateAmountRow(RectTransform body, TMP_FontAsset font)
        {
            RectTransform row = CreateRect("Amount", body, new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, AmountRowHeight));
            TMP_Text label = CreateText("Label", row, font, new Vector2(0f, 0.5f), new Vector2(HudMargin, 0f), SmallFontSize, TextAlignmentOptions.Left);
            label.rectTransform.pivot = new Vector2(0f, 0.5f);
            label.text = "Quantidade";
            label.color = new Color(1f, 1f, 1f, 0.8f);
            return row;
        }

        // Barra das habilidades na direita do cabeçalho: quatro botões quadrados e o botão Auto na ponta.
        private static SkillBar CreateSkillBar(RectTransform header, ArtSet art)
        {
            float width = SkillOrder.Length * (SkillButtonSize + SkillButtonGap) + SkillAutoWidth;
            RectTransform bar = CreateRect("Skill Bar", header, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-HudMargin, 0f), new Vector2(width, SkillButtonSize));
            var skillBar = bar.gameObject.AddComponent<SkillBar>();
            var serialized = new SerializedObject(skillBar);
            SerializedProperty buttons = serialized.FindProperty("_buttons");
            buttons.arraySize = SkillOrder.Length;
            for (int i = 0; i < SkillOrder.Length; i++)
            {
                SerializedProperty item = buttons.GetArrayElementAtIndex(i);
                CreateSkillButton(bar, art, i, item);
            }

            RectTransform autoRect = CreateRect("Auto", bar, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(SkillAutoWidth, SkillButtonSize));
            var autoBackground = autoRect.gameObject.AddComponent<Image>();
            var autoButton = autoRect.gameObject.AddComponent<Button>();
            TMP_Text autoLabel = CreateText("Label", autoRect, art.Font, new Vector2(0.5f, 0.5f), Vector2.zero, SkillAutoFontSize, TextAlignmentOptions.Center);
            autoLabel.rectTransform.sizeDelta = new Vector2(SkillAutoWidth, SkillButtonSize);
            autoLabel.text = "Auto";
            serialized.FindProperty("_autoButton").objectReferenceValue = autoButton;
            serialized.FindProperty("_autoBackground").objectReferenceValue = autoBackground;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return skillBar;
        }

        private static void CreateSkillButton(RectTransform bar, ArtSet art, int index, SerializedProperty item)
        {
            float x = -SkillAutoWidth - SkillButtonGap - (SkillOrder.Length - 1 - index) * (SkillButtonSize + SkillButtonGap);
            var size = new Vector2(SkillButtonSize, SkillButtonSize);
            RectTransform rect = CreateRect(SkillOrder[index].ToString(), bar, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(x, 0f), size);

            // Moldura dourada atrás do botão, acesa só enquanto o Foco do caçador vale.
            RectTransform frameRect = CreateRect("Active", rect, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * (SkillActiveFrameBorder * 2f));
            var frame = frameRect.gameObject.AddComponent<Image>();
            frame.color = AccentTextColor;
            frame.raycastTarget = false;
            frame.enabled = false;

            var slot = rect.gameObject.AddComponent<Image>();
            slot.color = SkillSlotColor;
            var button = rect.gameObject.AddComponent<Button>();

            RectTransform iconRect = CreateRect("Icon", rect, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var icon = iconRect.gameObject.AddComponent<Image>();
            icon.sprite = art.SkillIcons[index];
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            // Sombra da recarga: some no sentido horário a partir do topo, como um relógio.
            RectTransform fillRect = CreateRect("Cooldown", rect, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var fill = fillRect.gameObject.AddComponent<Image>();
            fill.sprite = art.Solid;
            fill.color = SkillCooldownColor;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Radial360;
            fill.fillOrigin = (int)Image.Origin360.Top;
            fill.fillClockwise = false;
            fill.fillAmount = 0f;
            fill.raycastTarget = false;

            TMP_Text label = CreateText("Label", rect, art.Font, new Vector2(0.5f, 0.5f), Vector2.zero, SmallFontSize, TextAlignmentOptions.Center);
            label.rectTransform.sizeDelta = size;
            label.text = string.Empty;

            // Tecla do atalho (só no PC; o SkillBar esconde no celular).
            TMP_Text key = CreateText("Key", rect, art.Font, new Vector2(1f, 0f), new Vector2(-6f, 2f), SkillKeyFontSize, TextAlignmentOptions.BottomRight);
            key.rectTransform.pivot = new Vector2(1f, 0f);
            key.rectTransform.sizeDelta = new Vector2(SkillButtonSize * 0.5f, SkillKeyFontSize * 1.3f);
            key.color = AccentTextColor;
            key.text = (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);

            item.FindPropertyRelative("Skill").intValue = (int)SkillOrder[index];
            item.FindPropertyRelative("Button").objectReferenceValue = button;
            item.FindPropertyRelative("Icon").objectReferenceValue = icon;
            item.FindPropertyRelative("CooldownFill").objectReferenceValue = fill;
            item.FindPropertyRelative("Label").objectReferenceValue = label;
            item.FindPropertyRelative("KeyHint").objectReferenceValue = key;
            item.FindPropertyRelative("ActiveFrame").objectReferenceValue = frame;
        }

        private static Button CreateAmountButton(RectTransform amountRow, TMP_FontAsset font, int index, out Image background)
        {
            // Da direita para a esquerda: a última opção (Máx) fica na borda direita.
            int fromRight = AttributeAmounts.Length - 1 - index;
            float x = -HudMargin - fromRight * (AmountButtonSize.x + AmountButtonSpacing);
            RectTransform rect = CreateRect(AttributeAmountLabels[index], amountRow, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(x, 0f), AmountButtonSize);
            background = rect.gameObject.AddComponent<Image>();
            background.color = AmountNormalColor;
            var button = rect.gameObject.AddComponent<Button>();

            TMP_Text label = CreateText("Label", rect, font, new Vector2(0.5f, 0.5f), Vector2.zero, SmallFontSize, TextAlignmentOptions.Center);
            label.rectTransform.sizeDelta = AmountButtonSize;
            label.text = AttributeAmountLabels[index];
            return button;
        }

        private static void CreateAttributeRow(RectTransform body, TMP_FontAsset font, int index, out TMP_Text value, out TMP_Text spent, out Button plus, out TMP_Text count, out TMP_Text cost)
        {
            // Linhas uma embaixo da outra dentro do conteúdo que rola.
            float top = -index * RowHeight;
            RectTransform row = CreateRect(AttributeNames[index], body, new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), new Vector2(0f, top), new Vector2(0f, RowHeight));
            if (index % 2 == 0)
            {
                var stripe = row.gameObject.AddComponent<Image>();
                stripe.color = RowColor;
                stripe.raycastTarget = false;
            }

            TMP_Text name = CreateText("Name", row, font, new Vector2(0f, 0.5f), new Vector2(HudMargin, MediumFontSize * 0.45f), MediumFontSize, TextAlignmentOptions.Left);
            name.rectTransform.pivot = new Vector2(0f, 0.5f);
            name.text = AttributeNames[index];

            value = CreateText("Value", row, font, new Vector2(0f, 0.5f), new Vector2(HudMargin, -SmallFontSize * 0.65f), SmallFontSize, TextAlignmentOptions.Left);
            value.rectTransform.pivot = new Vector2(0f, 0.5f);
            value.fontStyle = FontStyles.Normal;
            value.color = new Color(1f, 1f, 1f, 0.8f);

            spent = CreateText("Spent", row, font, new Vector2(1f, 0.5f), new Vector2(-HudMargin * 2f - PlusButtonSize.x, 0f), MediumFontSize, TextAlignmentOptions.Right);
            spent.rectTransform.pivot = new Vector2(1f, 0.5f);
            spent.rectTransform.sizeDelta = new Vector2(200f, MediumFontSize * 1.5f);
            spent.color = AccentTextColor;

            RectTransform plusRect = CreateRect("Plus", row, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-HudMargin, 0f), PlusButtonSize);
            plusRect.gameObject.AddComponent<Image>().color = PlusButtonColor;
            plus = plusRect.gameObject.AddComponent<Button>();

            // Botão de compra em duas linhas: quantos pontos ("+10") e o preço em ouro.
            Vector2 lineSize = new Vector2(PlusButtonSize.x, PlusButtonSize.y * 0.5f);
            count = CreateText("Count", plusRect, font, new Vector2(0.5f, 0.5f), new Vector2(0f, lineSize.y * 0.45f), BuyCountFontSize, TextAlignmentOptions.Center);
            count.rectTransform.sizeDelta = lineSize;
            count.text = "+1";
            cost = CreateText("Cost", plusRect, font, new Vector2(0.5f, 0.5f), new Vector2(0f, -lineSize.y * 0.4f), SmallFontSize, TextAlignmentOptions.Center);
            cost.rectTransform.sizeDelta = lineSize;
            cost.color = ButtonTextColor;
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

        private static Transform CreateChild(string name, Transform parent)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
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
            FindPropertyOrThrow(serialized, component, fieldName).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetReferenceArray(Object component, string fieldName, Object[] values)
        {
            var serialized = new SerializedObject(component);
            SerializedProperty property = FindPropertyOrThrow(serialized, component, fieldName);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // Grava um campo privado por reflexão (para structs com listas dentro, que o SerializedObject
        // deixaria verboso). Só para objetos novos da cena, antes de salvar.
        private static void SetPrivateField(Object component, string fieldName, object value)
        {
            System.Reflection.FieldInfo field = component.GetType().GetField(fieldName, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (field == null)
            {
                throw new InvalidOperationException(component.GetType().Name + " não tem o campo " + fieldName);
            }

            field.SetValue(component, value);
            EditorUtility.SetDirty(component);
        }

        private static void SetInt(Object component, string fieldName, int value)
        {
            var serialized = new SerializedObject(component);
            FindPropertyOrThrow(serialized, component, fieldName).intValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetEnum(Object component, string fieldName, int value)
        {
            var serialized = new SerializedObject(component);
            FindPropertyOrThrow(serialized, component, fieldName).enumValueIndex = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SerializedProperty FindPropertyOrThrow(SerializedObject serialized, Object component, string fieldName)
        {
            SerializedProperty property = serialized.FindProperty(fieldName);
            if (property == null)
            {
                throw new InvalidOperationException($"Campo '{fieldName}' não existe em {component.GetType().Name}.");
            }

            return property;
        }
    }
}
