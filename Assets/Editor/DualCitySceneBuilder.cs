using System;
using System.IO;
using DualCity;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace DualCity.Editor
{
    public static class DualCitySceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/BotHome.unity";
        private const string PixelDir = "Assets/PixelArt";
        private const string ScenesArtDir = "Assets/PixelArt/Scenes";
        private const string BlinksArtDir = "Assets/PixelArt/Blinks";
        private const string ChineseFontPath = "Assets/Fonts/BotHomeCN.ttf";
        private const float UiPPU = 16f;
        private const float BadgePPU = 54f;
        private const float ScenePPU = 960f / (360f / 26f); // 960x720 -> 13.846 x 10.385 world units

        // Warm Cozy Cream & Espresso Wood Palette (ZERO cold dark purple!)
        private static readonly Color WarmBgEspresso = new Color(0.141f, 0.106f, 0.090f, 1f);  // #241b17
        private static readonly Color WarmCardCream  = new Color(1.000f, 0.969f, 0.925f, 0.96f); // #fff7ec
        private static readonly Color WarmInkCocoa   = new Color(0.300f, 0.205f, 0.160f, 1f);  // #4c3429
        private static readonly Color WarmSubText    = new Color(0.560f, 0.370f, 0.290f, 1f);  // #8f5e4a
        private static readonly Color WarmCoralHz    = new Color(0.902f, 0.490f, 0.400f, 1f);  // #e67d66
        private static readonly Color WarmSageSg     = new Color(0.369f, 0.659f, 0.580f, 1f);  // #5ea894
        private static readonly Color WarmCaramelBtn = new Color(0.750f, 0.560f, 0.430f, 1f);

        [MenuItem("BotHome2.0/1. Rebuild 2D Pixel Shell Scene & Settings")]
        public static void RebuildAll()
        {
            ConfigureProjectSettings();
            ConfigurePixelArtImporters();
            BuildLoFiPixelScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[BotHome2.0] v2.0.0 Warm Cozy Chinese UI + Sleep Scenes + Counters rebuilt!");
        }

        [MenuItem("BotHome2.0/2. Build iPhone WebGL")]
        public static void BuildWebGL()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                Debug.LogError("[BotHome2.0] Web Build Support (WebGL) module is not installed locally. Use GitHub Actions workflow instead!");
                return;
            }

            ConfigureProjectSettings();
            ConfigurePixelArtImporters();
            BuildLoFiPixelScene();

            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
            EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.ASTC;

            string outputDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Build", "WebGL"));
            Directory.CreateDirectory(outputDir);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outputDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.LogError($"[BotHome2.0] WebGL build failed: {report.summary.result}");
                return;
            }

            CopyCloudflareHeaders(outputDir);
            Debug.Log($"[BotHome2.0] WebGL build succeeded -> {outputDir}");
        }

        public static void BuildWebGLForCI()
        {
            try
            {
                ConfigureProjectSettings();
                ConfigurePixelArtImporters();
                BuildLoFiPixelScene();

                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
                EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.ASTC;

                string outputDir = GetCommandLineArg("-customBuildPath");
                if (string.IsNullOrWhiteSpace(outputDir))
                {
                    outputDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "build", "WebGL", "WebGL"));
                }
                Directory.CreateDirectory(outputDir);

                var options = new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = outputDir,
                    target = BuildTarget.WebGL,
                    options = BuildOptions.None
                };

                Debug.Log($"[BotHome2.0 CI] Starting v2.0.0 Warm Cozy Chinese WebGL build -> {outputDir}");
                var report = BuildPipeline.BuildPlayer(options);
                if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                {
                    Debug.LogError($"[BotHome2.0 CI] WebGL build failed: {report.summary.result}");
                    EditorApplication.Exit(1);
                    return;
                }

                CopyCloudflareHeaders(outputDir);
                Debug.Log($"[BotHome2.0 CI] WebGL build succeeded ({report.summary.totalSize} bytes) -> {outputDir}");
                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }

        [MenuItem("BotHome2.0/3. Build Windows Quick Preview")]
        public static void BuildWindowsPreview()
        {
            ConfigureProjectSettings();
            ConfigurePixelArtImporters();
            BuildLoFiPixelScene();

            string outputDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Build", "WindowsPreview"));
            Directory.CreateDirectory(outputDir);
            string exePath = Path.Combine(outputDir, "BotHome2.0.exe");

            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 460;
            PlayerSettings.defaultScreenHeight = 996;
            PlayerSettings.resizableWindow = true;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[BotHome2.0] Windows Preview build result: {report.summary.result} -> {exePath}");
        }

        private static void CopyCloudflareHeaders(string outputDir)
        {
            string headersSrc = Path.Combine(Application.dataPath, "WebGLTemplates", "iPhonePWA", "_headers");
            string headersDst = Path.Combine(outputDir, "_headers");
            if (File.Exists(headersSrc)) File.Copy(headersSrc, headersDst, true);
        }

        private static string GetCommandLineArg(string argName)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], argName, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            }
            return null;
        }

        private static void ConfigureProjectSettings()
        {
            PlayerSettings.companyName = "BotHome";
            PlayerSettings.productName = "BotHome2.0";
            PlayerSettings.bundleVersion = "2.0.0";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.resizableWindow = true;

            PlayerSettings.WebGL.template = "PROJECT:iPhonePWA";
            PlayerSettings.WebGL.nameFilesAsHashes = true;
            // Brotli + native Cloudflare _headers cuts download size dramatically & avoids slow iOS JS gunzip!
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Medium);

            var mobileRp = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            if (mobileRp != null)
            {
                QualitySettings.renderPipeline = mobileRp;
                GraphicsSettings.defaultRenderPipeline = mobileRp;
            }
        }

        private static void ConfigurePixelArtImporters()
        {
            string fullPixelDir = Path.Combine(Application.dataPath, "PixelArt");
            if (!Directory.Exists(fullPixelDir)) return;

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            string[] pngs = Directory.GetFiles(fullPixelDir, "*.png", SearchOption.AllDirectories);
            foreach (string fullPath in pngs)
            {
                string relPath = "Assets" + fullPath.Substring(Application.dataPath.Length).Replace('\\', '/');
                var importer = AssetImporter.GetAtPath(relPath) as TextureImporter;
                if (importer == null) continue;

                bool isPortrait = relPath.Contains("portrait_");
                bool isSceneArt = relPath.StartsWith(ScenesArtDir + "/") && !isPortrait;
                bool isBlinkPatch = relPath.StartsWith(BlinksArtDir + "/");
                bool isCnBadge = relPath.EndsWith("/tag_hz.png") || relPath.EndsWith("/tag_sg.png") ||
                                 relPath.EndsWith("/badge_me.png") || relPath.EndsWith("/badge_ta.png");
                bool isNineSliceBtn = relPath.EndsWith("/ui_pixel_btn.png");
                bool isSoftFx = relPath.Contains("fx_glow_soft") || relPath.Contains("fx_steam") ||
                                relPath.Contains("fx_mote") || relPath.Contains("fx_cloud") || relPath.Contains("fx_zzz");

                float targetPpu = (isSceneArt || isBlinkPatch) ? ScenePPU : (isCnBadge ? BadgePPU : UiPPU);
                FilterMode targetFilter = (isSceneArt || isPortrait || isBlinkPatch || isSoftFx || isCnBadge || isNineSliceBtn)
                    ? FilterMode.Bilinear
                    : FilterMode.Point;
                // ASTC 6x6 (Compressed) for 960x720 scenes cuts mobile data size in HALF while staying crisp!
                TextureImporterCompression targetComp = isSceneArt
                    ? TextureImporterCompression.Compressed
                    : (isPortrait ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed);
                int targetMaxSize = isSceneArt ? 1024 : (isPortrait ? 512 : 256);

                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; changed = true; }
                if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; changed = true; }
                if (Mathf.Abs(importer.spritePixelsPerUnit - targetPpu) > 0.01f) { importer.spritePixelsPerUnit = targetPpu; changed = true; }
                if (importer.filterMode != targetFilter) { importer.filterMode = targetFilter; changed = true; }
                if (importer.textureCompression != targetComp) { importer.textureCompression = targetComp; changed = true; }
                if (importer.maxTextureSize < targetMaxSize) { importer.maxTextureSize = targetMaxSize; changed = true; }
                if (importer.npotScale != TextureImporterNPOTScale.None) { importer.npotScale = TextureImporterNPOTScale.None; changed = true; }
                if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
                if (importer.anisoLevel != 1) { importer.anisoLevel = 1; changed = true; }
                if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; changed = true; }

                if (isNineSliceBtn)
                {
                    Vector4 border = new Vector4(16f, 16f, 16f, 16f);
                    if (importer.spriteBorder != border) { importer.spriteBorder = border; changed = true; }
                }

                if (isSceneArt || isBlinkPatch)
                {
                    var settings = new TextureImporterSettings();
                    importer.ReadTextureSettings(settings);
                    if (settings.spriteMeshType != SpriteMeshType.FullRect)
                    {
                        settings.spriteMeshType = SpriteMeshType.FullRect;
                        importer.SetTextureSettings(settings);
                        changed = true;
                    }
                }

                if (changed) importer.SaveAndReimport();
            }
        }

        private static Sprite LoadSpr(string relPath)
        {
            string full = $"{PixelDir}/{relPath}";
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(full);
            if (s == null) Debug.LogWarning($"[BotHome2.0] Sprite not found: {full}");
            return s;
        }

        private static Sprite[] LoadFrames(string prefix, int count)
        {
            var arr = new Sprite[count];
            for (int i = 0; i < count; i++) arr[i] = LoadSpr($"Frames/{prefix}_{i}.png");
            return arr;
        }

        private static Sprite LoadSprOptional(string relPath)
        {
            string full = $"{PixelDir}/{relPath}";
            return AssetDatabase.LoadAssetAtPath<Sprite>(full);
        }

        private static SceneIllustrationPreset MakePreset(
            string file,
            string skyKey,
            bool isOutdoor,
            bool isSleep,
            float cu, float cv,
            float bu, float bv,
            Rect windowRect,
            Vector2 blinkNorm,
            Vector2 glowNorm,
            float glowScale,
            Color glowCol,
            bool hasSteam = false,
            Vector2 steamNorm = default,
            Vector2 zzzNorm = default)
        {
            return new SceneIllustrationPreset
            {
                isOutdoor = isOutdoor,
                isSleep = isSleep,
                skySprite = !string.IsNullOrEmpty(skyKey) ? LoadSpr($"Scenes/{skyKey}_sky.png") : null,
                artSprite = LoadSpr($"Scenes/{file}.png"),
                throwSprite = isSleep ? null : LoadSprOptional($"Scenes/{file}_throw.png"),
                happySprite = isSleep ? null : LoadSprOptional($"Scenes/{file}_happy.png"),
                blinkSprite = isSleep ? null : LoadSprOptional($"Blinks/blink_{file}.png"),
                blinkNormPos = blinkNorm,
                charNormPos = new Vector2(cu, cv),
                bubbleNormPos = new Vector2(bu, bv),
                windowNormRect = windowRect,
                glowNormPos = glowNorm,
                glowScale = glowScale,
                glowColor = glowCol,
                hasSteam = hasSteam,
                steamNormPos = steamNorm,
                zzzNormPos = zzzNorm
            };
        }

        private static void BuildLoFiPixelScene()
        {
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Scenes"));
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            var cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 15.35f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = WarmBgEspresso;
            cam.nearClipPlane = -10f;
            cam.farClipPlane = 20f;
            camObj.transform.position = new Vector3(0f, 0.65f, -10f);
            camObj.AddComponent<AudioListener>();

            // Shared UI & FX Sprites
            Sprite whiteSq = LoadSpr("pixel_white.png");
            Sprite planeSpr = LoadSpr("pixel_plane.png");
            Sprite heartSpr = LoadSpr("pixel_heart.png");
            Sprite bubbleSpr = LoadSpr("pixel_heart_bubble.png");
            Sprite rainSpr = LoadSpr("pixel_rain.png");
            Sprite badgeMe = LoadSpr("badge_me.png");
            Sprite badgeTa = LoadSpr("badge_ta.png");
            Sprite tagHz = LoadSpr("tag_hz.png");
            Sprite tagSg = LoadSpr("tag_sg.png");
            Sprite[] starFrames = LoadFrames("star", 2);

            Sprite fxWhoosh = LoadSprOptional("FX/fx_whoosh.png");
            Sprite fxSparkle = LoadSprOptional("FX/fx_sparkle_0.png");
            Sprite fxMusicNote = LoadSprOptional("FX/fx_music_note.png");
            Sprite fxGlow = LoadSprOptional("FX/fx_glow_soft.png");
            Sprite fxSteam = LoadSprOptional("FX/fx_steam.png");
            Sprite fxMote = LoadSprOptional("FX/fx_mote.png");
            Sprite fxCloud = LoadSprOptional("FX/fx_cloud.png");
            Sprite fxGoldHeart = LoadSprOptional("FX/fx_heart_gold.png");
            Sprite fxZzz = LoadSprOptional("FX/fx_zzz.png");

            Sprite portraitHz = LoadSpr("Scenes/portrait_hz.png");
            Sprite portraitSg = LoadSpr("Scenes/portrait_sg.png");

            // ===== WARM HONEY-GOLD BACKGROUND TWINKLES =====
            var starsRoot = new GameObject("WarmTwinkles").transform;
            Vector2[] starPositions =
            {
                new Vector2(-6.1f, 13.8f), new Vector2(-3.2f, 14.5f), new Vector2(3.5f, 14.2f),
                new Vector2(6.0f, 13.2f), new Vector2(-6.3f, -0.2f), new Vector2(6.3f, -0.6f),
                new Vector2(-5.8f, -12.6f), new Vector2(5.6f, -12.9f)
            };
            for (int i = 0; i < starPositions.Length; i++)
            {
                var sObj = CreateSpriteObj(starsRoot, $"Twinkle_{i}", starFrames[i % 2], starPositions[i], 23);
                var anim = sObj.AddComponent<PixelSpriteAnimator>();
                anim.frames = starFrames;
                anim.framesPerSecond = 1.5f + (i % 3) * 0.35f;
                anim.randomizePhase = true;
            }

            // ===== CARD 1: HANGZHOU =====
            var hzRoot = new GameObject("HangzhouRoom").transform;
            hzRoot.localPosition = new Vector3(0f, DualCityPixelController.HzRoomY, 0f);

            var hzSkyObj = CreateSpriteObj(hzRoot, "HZ_Sky", LoadSpr("Scenes/hz_home_sky.png"), Vector3.zero, DualCityPixelController.HzSkyOrder);
            Transform hzClouds = CreateCloudGroup(hzRoot, "HZ_WindowClouds", fxCloud, DualCityPixelController.HzExteriorAmbientOrder);
            GameObject hzRain = CreateRainGroup(hzRoot, "HZ_Rain", rainSpr, DualCityPixelController.HzRainIndoorOrder);
            var hzRoomObj = CreateSpriteObj(hzRoot, "HZ_Room", LoadSpr("Scenes/hz_home_idle.png"), Vector3.zero, DualCityPixelController.HzRoomOrder);
            var hzBlinkObj = CreateSpriteObj(hzRoot, "HZ_Blink", LoadSprOptional("Blinks/blink_hz_home_idle.png"), Vector3.zero, DualCityPixelController.HzBlinkOrder);
            hzBlinkObj.SetActive(false);
            var hzGlowObj = CreateSpriteObj(hzRoot, "HZ_AmbientGlow", fxGlow, Vector3.zero, DualCityPixelController.HzInteriorFxOrder);
            hzGlowObj.SetActive(false);
            Transform hzSteam = CreateSteamGroup(hzRoot, "HZ_SteamGroup", fxSteam, DualCityPixelController.HzInteriorFxOrder);
            Transform hzMotes = CreateMotesGroup(hzRoot, "HZ_MotesGroup", fxMote, DualCityPixelController.HzInteriorFxOrder);
            Transform hzZzz = CreateZzzGroup(hzRoot, "HZ_ZzzGroup", fxZzz, DualCityPixelController.HzInteriorFxOrder);

            var hzAnchorObj = new GameObject("HZ_CharAnchor");
            hzAnchorObj.transform.SetParent(hzRoot, false);
            var hzCol = hzAnchorObj.AddComponent<BoxCollider2D>();
            hzCol.size = new Vector2(3.8f, 4.8f);

            var hzBubble = CreateSpriteObj(hzRoot, "HZ_HeartBubble", bubbleSpr, Vector3.zero, 28);
            hzBubble.transform.localScale = Vector3.one * 1.15f;
            hzBubble.SetActive(false);

            if (tagHz != null)
                CreateSpriteObj(hzRoot, "HZ_CityTag", tagHz, DualCityPixelController.NormToCardLocal(new Vector2(0.11f, 0.08f)), 24);
            var hzBadgeObj = CreateSpriteObj(hzRoot, "HZ_RoleBadge", badgeMe, DualCityPixelController.NormToCardLocal(new Vector2(0.91f, 0.08f)), 24);

            // ===== CARD 2: SINGAPORE =====
            var sgRoot = new GameObject("SingaporeRoom").transform;
            sgRoot.localPosition = new Vector3(0f, DualCityPixelController.SgRoomY, 0f);

            var sgSkyObj = CreateSpriteObj(sgRoot, "SG_Sky", LoadSpr("Scenes/sg_home_sky.png"), Vector3.zero, DualCityPixelController.SgSkyOrder);
            Transform sgClouds = CreateCloudGroup(sgRoot, "SG_WindowClouds", fxCloud, DualCityPixelController.SgExteriorAmbientOrder);
            GameObject sgRain = CreateRainGroup(sgRoot, "SG_Rain", rainSpr, DualCityPixelController.SgRainIndoorOrder);
            var sgRoomObj = CreateSpriteObj(sgRoot, "SG_Room", LoadSpr("Scenes/sg_home_idle.png"), Vector3.zero, DualCityPixelController.SgRoomOrder);
            var sgBlinkObj = CreateSpriteObj(sgRoot, "SG_Blink", LoadSprOptional("Blinks/blink_sg_home_idle.png"), Vector3.zero, DualCityPixelController.SgBlinkOrder);
            sgBlinkObj.SetActive(false);
            var sgGlowObj = CreateSpriteObj(sgRoot, "SG_AmbientGlow", fxGlow, Vector3.zero, DualCityPixelController.SgInteriorFxOrder);
            sgGlowObj.SetActive(false);
            Transform sgSteam = CreateSteamGroup(sgRoot, "SG_SteamGroup", fxSteam, DualCityPixelController.SgInteriorFxOrder);
            Transform sgMotes = CreateMotesGroup(sgRoot, "SG_MotesGroup", fxMote, DualCityPixelController.SgInteriorFxOrder);
            Transform sgZzz = CreateZzzGroup(sgRoot, "SG_ZzzGroup", fxZzz, DualCityPixelController.SgInteriorFxOrder);

            var sgAnchorObj = new GameObject("SG_CharAnchor");
            sgAnchorObj.transform.SetParent(sgRoot, false);
            var sgCol = sgAnchorObj.AddComponent<BoxCollider2D>();
            sgCol.size = new Vector2(3.6f, 4.4f);

            var sgBubble = CreateSpriteObj(sgRoot, "SG_HeartBubble", bubbleSpr, Vector3.zero, 28);
            sgBubble.transform.localScale = Vector3.one * 1.15f;
            sgBubble.SetActive(false);

            if (tagSg != null)
                CreateSpriteObj(sgRoot, "SG_CityTag", tagSg, DualCityPixelController.NormToCardLocal(new Vector2(0.125f, 0.08f)), 24);
            var sgBadgeObj = CreateSpriteObj(sgRoot, "SG_RoleBadge", badgeTa, DualCityPixelController.NormToCardLocal(new Vector2(0.91f, 0.08f)), 24);

            // ===== WARM ESPRESSO OUTER MATTE FRAME (order 22) =====
            CreateOuterMatteFrame(whiteSq, WarmBgEspresso);

            // ===== CLICKABLE SEAM HEART (Tap = 13:14 Celebration) =====
            var seamHeart = CreateSpriteObj(null, "SeamHeart", heartSpr, new Vector3(0f, -0.15f, 0f), 29);
            seamHeart.transform.localScale = Vector3.one * 0.85f;
            var seamCol = seamHeart.AddComponent<CircleCollider2D>();
            seamCol.radius = 0.85f;

            // ===== FLYING PIXEL PAPER PLANE =====
            var planeObj = CreateSpriteObj(null, "PaperPlane", planeSpr, Vector3.zero, 34);
            planeObj.SetActive(false);

            // ===== MANAGER & ALL 13 SCENE PRESETS =====
            var mgrObj = new GameObject("DualCityManager");
            var weather = mgrObj.AddComponent<DualCityWeatherService>();
            var ctrl = mgrObj.AddComponent<DualCityPixelController>();

            ctrl.hangzhouRoom = hzRoot;
            ctrl.singaporeRoom = sgRoot;
            ctrl.seamHeart = seamHeart.transform;

            ctrl.hzSkyRenderer = hzSkyObj.GetComponent<SpriteRenderer>();
            ctrl.hzRoomRenderer = hzRoomObj.GetComponent<SpriteRenderer>();
            ctrl.hzBlinkRenderer = hzBlinkObj.GetComponent<SpriteRenderer>();
            ctrl.hzGlowRenderer = hzGlowObj.GetComponent<SpriteRenderer>();
            ctrl.hzWindowClouds = hzClouds;
            ctrl.hzSteamGroup = hzSteam;
            ctrl.hzMotesGroup = hzMotes;
            ctrl.hzZzzGroup = hzZzz;

            ctrl.sgSkyRenderer = sgSkyObj.GetComponent<SpriteRenderer>();
            ctrl.sgRoomRenderer = sgRoomObj.GetComponent<SpriteRenderer>();
            ctrl.sgBlinkRenderer = sgBlinkObj.GetComponent<SpriteRenderer>();
            ctrl.sgGlowRenderer = sgGlowObj.GetComponent<SpriteRenderer>();
            ctrl.sgWindowClouds = sgClouds;
            ctrl.sgSteamGroup = sgSteam;
            ctrl.sgMotesGroup = sgMotes;
            ctrl.sgZzzGroup = sgZzz;

            Rect hzWinRect = new Rect(0.31f, 0.20f, 0.38f, 0.31f);
            Rect sgWinRect = new Rect(0.27f, 0.14f, 0.41f, 0.39f);
            Rect fullRect  = new Rect(0.00f, 0.00f, 1.00f, 1.00f);
            Color noGlow    = new Color(1f, 1f, 1f, 0f);
            Color warmLamp  = new Color(1.00f, 0.86f, 0.56f, 0.19f);
            Color screenLit = new Color(0.56f, 0.82f, 1.00f, 0.18f);

            ctrl.hzHomeIdle   = MakePreset("hz_home_idle",   "hz_home",        false, false, 0.680f, 0.615f, 0.680f, 0.165f, hzWinRect,
                new Vector2(0.66667f, 0.33611f), new Vector2(0.76f, 0.46f), 0.72f, screenLit);
            ctrl.hzHomeBed    = MakePreset("hz_home_bed",    "hz_home",        false, false, 0.185f, 0.650f, 0.160f, 0.420f, hzWinRect,
                new Vector2(0.16354f, 0.53056f), new Vector2(0.295f, 0.615f), 0.65f, new Color(0.56f, 0.82f, 1f, 0.14f));
            ctrl.hzHomePc     = MakePreset("hz_home_pc",     "hz_home",        false, false, 0.608f, 0.535f, 0.608f, 0.275f, hzWinRect,
                new Vector2(0.61458f, 0.43056f), new Vector2(0.775f, 0.495f), 0.82f, screenLit);
            ctrl.hzHomeSleep  = MakePreset("hz_home_sleep",  "hz_home_sleep",  false, true,  0.180f, 0.650f, 0.170f, 0.430f, hzWinRect,
                Vector2.zero, Vector2.zero, 0f, noGlow, zzzNorm: new Vector2(0.165f, 0.520f));
            ctrl.hzOfficeWork = MakePreset("hz_office_work", "hz_office_work", false, false, 0.720f, 0.380f, 0.720f, 0.150f, new Rect(0.00f, 0.00f, 1.00f, 0.66f),
                new Vector2(0.70104f, 0.36111f), new Vector2(0.495f, 0.460f), 0.88f, warmLamp,
                hasSteam: true, steamNorm: new Vector2(0.092f, 0.730f));
            ctrl.hzOfficeGym  = MakePreset("hz_office_gym",  "hz_office_gym",  false, false, 0.490f, 0.380f, 0.490f, 0.150f, new Rect(0.62f, 0.10f, 0.38f, 0.48f),
                new Vector2(0.50938f, 0.32222f), new Vector2(0.48f, 0.15f), 0.85f, new Color(1f, 0.94f, 0.80f, 0.14f));
            ctrl.hzOutdoor    = MakePreset("hz_outdoor",     null,             true,  false, 0.640f, 0.360f, 0.640f, 0.130f, fullRect,
                new Vector2(0.62292f, 0.30556f), new Vector2(0.24f, 0.42f), 0.95f, new Color(1f, 0.82f, 0.56f, 0.16f));

            ctrl.sgHomeIdle      = MakePreset("sg_home_idle",      "sg_home",        false, false, 0.350f, 0.563f, 0.350f, 0.178f, sgWinRect,
                new Vector2(0.35833f, 0.32083f), new Vector2(0.795f, 0.475f), 0.90f, warmLamp);
            ctrl.sgHomeBed       = MakePreset("sg_home_bed",       "sg_home",        false, false, 0.867f, 0.548f, 0.872f, 0.341f, sgWinRect,
                new Vector2(0.87813f, 0.50000f), new Vector2(0.810f, 0.555f), 0.65f, warmLamp);
            ctrl.sgHomeSleep     = MakePreset("sg_home_sleep",     "sg_home_sleep",  false, true,  0.865f, 0.585f, 0.865f, 0.380f, sgWinRect,
                Vector2.zero, Vector2.zero, 0f, noGlow, zzzNorm: new Vector2(0.870f, 0.495f));
            ctrl.sgSchoolWork    = MakePreset("sg_school_work",    "sg_school_work", false, false, 0.630f, 0.380f, 0.630f, 0.140f, new Rect(0.00f, 0.00f, 0.62f, 0.62f),
                new Vector2(0.61042f, 0.37361f), new Vector2(0.185f, 0.505f), 0.92f, warmLamp);
            ctrl.sgOutdoorPark   = MakePreset("sg_outdoor_park",   null,             true,  false, 0.500f, 0.440f, 0.500f, 0.190f, fullRect,
                new Vector2(0.51146f, 0.39306f), new Vector2(0.22f, 0.36f), 0.95f, new Color(1.00f, 0.86f, 0.64f, 0.14f));
            ctrl.sgOutdoorStreet = MakePreset("sg_outdoor_street", null,             true,  false, 0.670f, 0.580f, 0.670f, 0.380f, fullRect,
                new Vector2(0.67500f, 0.54583f), new Vector2(0.26f, 0.42f), 0.90f, new Color(1f, 0.84f, 0.56f, 0.16f));

            ctrl.hzCharAnchor = hzAnchorObj.transform;
            ctrl.hzHeartBubble = hzBubble;
            ctrl.sgCharAnchor = sgAnchorObj.transform;
            ctrl.sgHeartBubble = sgBubble;

            ctrl.hzRoleBadge = hzBadgeObj.GetComponent<SpriteRenderer>();
            ctrl.sgRoleBadge = sgBadgeObj.GetComponent<SpriteRenderer>();
            ctrl.badgeMeSprite = badgeMe;
            ctrl.badgeTaSprite = badgeTa;

            ctrl.hzRainGroup = hzRain;
            ctrl.sgRainGroup = sgRain;
            ctrl.weatherService = weather;
            ctrl.paperPlane = planeObj.transform;
            ctrl.heartParticleSprite = heartSpr;
            ctrl.goldHeartParticleSprite = fxGoldHeart;
            ctrl.whooshFxSprite = fxWhoosh;
            ctrl.sparkleFxSprite = fxSparkle;
            ctrl.musicNoteFxSprite = fxMusicNote;

            BuildWarmChineseHud(
                ctrl,
                LoadSpr("ui_pixel_btn.png"),
                LoadSpr("icon_scene.png"),
                planeSpr,
                LoadSprOptional("icon_daily.png") ?? LoadSpr("icon_note.png"),
                portraitHz,
                portraitSg
            );

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static Transform CreateCloudGroup(Transform parent, string name, Sprite cloudSpr, int sortingOrder)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            if (cloudSpr == null) return root;
            for (int i = 0; i < 2; i++)
            {
                var c = CreateSpriteObj(root, $"Cloud_{i}", cloudSpr, new Vector3(i == 0 ? -1.4f : 1.5f, i == 0 ? 0.35f : -0.15f, 0f), sortingOrder);
                c.transform.localScale = Vector3.one * (i == 0 ? 0.52f : 0.42f);
                c.GetComponent<SpriteRenderer>().color = new Color(0.95f, 0.96f, 1f, 0.28f);
            }
            return root;
        }

        private static Transform CreateSteamGroup(Transform parent, string name, Sprite steamSpr, int sortingOrder)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            if (steamSpr != null)
            {
                for (int i = 0; i < 2; i++)
                {
                    var w = CreateSpriteObj(root, $"Wisp_{i}", steamSpr, Vector3.zero, sortingOrder);
                    w.GetComponent<SpriteRenderer>().color = new Color(1f, 0.98f, 0.94f, 0.38f);
                }
            }
            root.gameObject.SetActive(false);
            return root;
        }

        private static Transform CreateZzzGroup(Transform parent, string name, Sprite zzzSpr, int sortingOrder)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            if (zzzSpr != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    var z = CreateSpriteObj(root, $"Zzz_{i}", zzzSpr, Vector3.zero, sortingOrder);
                    z.GetComponent<SpriteRenderer>().color = new Color(1f, 0.95f, 0.80f, 0.85f);
                }
            }
            root.gameObject.SetActive(false);
            return root;
        }

        private static Transform CreateMotesGroup(Transform parent, string name, Sprite moteSpr, int sortingOrder)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            if (moteSpr == null) return root;
            for (int i = 0; i < 5; i++)
            {
                var m = CreateSpriteObj(root, $"Mote_{i}", moteSpr, Vector3.zero, sortingOrder);
                m.transform.localScale = Vector3.one * (0.28f + (i % 3) * 0.08f);
                m.GetComponent<SpriteRenderer>().color = new Color(1f, 0.94f, 0.78f, 0.30f);
            }
            return root;
        }

        private static void CreateOuterMatteFrame(Sprite whiteSq, Color bgCol)
        {
            var root = new GameObject("OuterMatteFrame").transform;
            float halfW = DualCityPixelController.CardWorldW * 0.5f;
            float topEdge = DualCityPixelController.HzRoomY + DualCityPixelController.CardWorldH * 0.5f;
            float botEdge = DualCityPixelController.SgRoomY - DualCityPixelController.CardWorldH * 0.5f;
            float midY = (topEdge + botEdge) * 0.5f;
            float totalH = topEdge - botEdge;

            void Strip(string name, Vector3 pos, Vector3 scale)
            {
                var obj = CreateSpriteObj(root, name, whiteSq, pos, 22);
                obj.transform.localScale = scale;
                obj.GetComponent<SpriteRenderer>().color = bgCol;
            }

            Strip("Matte_Top",   new Vector3(0f, topEdge + 4.0f, 0f),  new Vector3(24f, 8.0f, 1f));
            Strip("Matte_Bot",   new Vector3(0f, botEdge - 4.0f, 0f),  new Vector3(24f, 8.0f, 1f));
            Strip("Matte_Left",  new Vector3(-halfW - 3.0f, midY, 0f), new Vector3(6.0f, totalH + 16f, 1f));
            Strip("Matte_Right", new Vector3(halfW + 3.0f, midY, 0f),  new Vector3(6.0f, totalH + 16f, 1f));
        }

        private static GameObject CreateSpriteObj(
            Transform parent,
            string name,
            Sprite sprite,
            Vector3 localPos,
            int sortingOrder,
            SpriteMaskInteraction maskInteraction = SpriteMaskInteraction.None)
        {
            var obj = new GameObject(name);
            if (parent != null) obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            var sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            sr.maskInteraction = maskInteraction;
            return obj;
        }

        private static GameObject CreateRainGroup(Transform parent, string name, Sprite rainSpr, int sortingOrder)
        {
            var group = new GameObject(name);
            group.transform.SetParent(parent, false);
            for (int i = 0; i < 22; i++)
            {
                Vector3 pos = new Vector3(-2.6f + i * 0.25f, ((i * 43) % 50 - 25) * 0.12f, 0f);
                var drop = CreateSpriteObj(group.transform, $"Drop_{i}", rainSpr, pos, sortingOrder, SpriteMaskInteraction.None);
                drop.transform.localScale = Vector3.one * 0.78f;
                drop.GetComponent<SpriteRenderer>().color = new Color(0.84f, 0.93f, 1f, 0.78f);
            }
            group.SetActive(false);
            return group;
        }

        private static void BuildWarmChineseHud(
            DualCityPixelController ctrl,
            Sprite cardBg,
            Sprite icoScene,
            Sprite icoPlane,
            Sprite icoDaily,
            Sprite hzPortrait,
            Sprite sgPortrait)
        {
            var evObj = new GameObject("EventSystem");
            evObj.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            evObj.AddComponent<InputSystemUIInputModule>();
#else
            evObj.AddComponent<StandaloneInputModule>();
#endif

            var canvasObj = new GameObject("HUDCanvas");
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1170f, 2532f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            var safeObj = new GameObject("SafeAreaRoot", typeof(RectTransform));
            safeObj.transform.SetParent(canvasObj.transform, false);
            StretchFull(safeObj.GetComponent<RectTransform>());
            ctrl.safeAreaFitter = safeObj.AddComponent<SafeAreaFitter>();

            Font uiFont = AssetDatabase.LoadAssetAtPath<Font>(ChineseFontPath);
            if (uiFont == null)
            {
                Debug.LogWarning($"[BotHome2.0] Chinese font not found at {ChineseFontPath}, falling back to LegacyRuntime.ttf");
                uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            // ===== WARM MILK-TEA TOP BANNER =====
            var topBar = new GameObject("TopBanner", typeof(RectTransform), typeof(Image));
            topBar.transform.SetParent(safeObj.transform, false);
            var topImg = topBar.GetComponent<Image>();
            topImg.sprite = cardBg;
            topImg.type = Image.Type.Sliced;
            topImg.color = WarmCardCream;
            var topRect = topBar.GetComponent<RectTransform>();
            topRect.anchorMin = new Vector2(0.035f, 1f);
            topRect.anchorMax = new Vector2(0.965f, 1f);
            topRect.pivot = new Vector2(0.5f, 1f);
            topRect.anchoredPosition = new Vector2(0f, -14f);
            topRect.sizeDelta = new Vector2(0f, 134f);

            ctrl.topStatusText = CreateText(topBar.transform, "StatusText", "杭州 家·待机 · 新加坡 家·待机", uiFont, 27, WarmInkCocoa);
            var stRect = ctrl.topStatusText.GetComponent<RectTransform>();
            stRect.anchorMin = new Vector2(0.035f, 0.48f);
            stRect.anchorMax = new Vector2(0.75f, 0.94f);
            stRect.offsetMin = Vector2.zero;
            stRect.offsetMax = Vector2.zero;
            ctrl.topStatusText.alignment = TextAnchor.MiddleLeft;

            ctrl.toastHintText = CreateText(topBar.transform, "HintText", "今日 纸飞机 0次 · 戳一戳 0次", uiFont, 24, WarmSubText);
            var htRect = ctrl.toastHintText.GetComponent<RectTransform>();
            htRect.anchorMin = new Vector2(0.035f, 0.08f);
            htRect.anchorMax = new Vector2(0.75f, 0.48f);
            htRect.offsetMin = Vector2.zero;
            htRect.offsetMax = Vector2.zero;
            ctrl.toastHintText.alignment = TextAnchor.MiddleLeft;

            var roleBtnObj = new GameObject("BtnRoleSwitch", typeof(RectTransform), typeof(Image), typeof(Button));
            roleBtnObj.transform.SetParent(topBar.transform, false);
            var roleBtnImg = roleBtnObj.GetComponent<Image>();
            roleBtnImg.sprite = cardBg;
            roleBtnImg.type = Image.Type.Sliced;
            roleBtnImg.color = WarmCoralHz;
            var roleBtn = roleBtnObj.GetComponent<Button>();
            roleBtn.targetGraphic = roleBtnImg;
            var rbRect = roleBtnObj.GetComponent<RectTransform>();
            rbRect.anchorMin = new Vector2(0.76f, 0.16f);
            rbRect.anchorMax = new Vector2(0.965f, 0.84f);
            rbRect.offsetMin = Vector2.zero;
            rbRect.offsetMax = Vector2.zero;
            ctrl.roleSwitchLabel = CreateText(roleBtnObj.transform, "Label", "我:杭州", uiFont, 26, Color.white);
            StretchFull(ctrl.roleSwitchLabel.GetComponent<RectTransform>());
            UnityEventTools.AddVoidPersistentListener(roleBtn.onClick, ctrl.ToggleDeviceRole);

            // ===== CLEAN 3-BUTTON WARM COZY DOCK (场景 / 给新加坡 / 互动 — Light & Alarm removed!) =====
            var dock = new GameObject("PixelDock", typeof(RectTransform));
            dock.transform.SetParent(safeObj.transform, false);
            var dockRect = dock.GetComponent<RectTransform>();
            dockRect.anchorMin = new Vector2(0.05f, 0f);
            dockRect.anchorMax = new Vector2(0.95f, 0f);
            dockRect.pivot = new Vector2(0.5f, 0f);
            dockRect.anchoredPosition = new Vector2(0f, 22f);
            dockRect.sizeDelta = new Vector2(0f, 158f);

            var layout = dock.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 24f;
            layout.padding = new RectOffset(8, 8, 6, 6);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            Button bScene = CreateWarmIconButton(dock.transform, "BtnScene", cardBg, icoScene, "场景", uiFont, out _);
            UnityEventTools.AddVoidPersistentListener(bScene.onClick, ctrl.ToggleScenePanel);

            Button bPlane = CreateWarmIconButton(dock.transform, "BtnPlane", cardBg, icoPlane, "给新加坡", uiFont, out Text planeLbl);
            ctrl.planeButtonLabel = planeLbl;
            UnityEventTools.AddVoidPersistentListener(bPlane.onClick, ctrl.LaunchPaperPlane);

            Button bDaily = CreateWarmIconButton(dock.transform, "BtnDaily", cardBg, icoDaily, "互动", uiFont, out _);
            UnityEventTools.AddVoidPersistentListener(bDaily.onClick, ctrl.OpenDailyHub);

            // ===== WARM CHINESE SCENE & STATE SWITCHER PANEL (supports 4 states: 待机/躺床/电脑/睡眠!) =====
            var panel = new GameObject("SceneStatePanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(safeObj.transform, false);
            var pImg = panel.GetComponent<Image>();
            pImg.sprite = cardBg;
            pImg.type = Image.Type.Sliced;
            pImg.color = new Color(1.00f, 0.97f, 0.93f, 0.98f);
            var pRect = panel.GetComponent<RectTransform>();
            pRect.anchorMin = new Vector2(0.04f, 0f);
            pRect.anchorMax = new Vector2(0.96f, 0f);
            pRect.pivot = new Vector2(0.5f, 0f);
            pRect.anchoredPosition = new Vector2(0f, 198f);
            pRect.sizeDelta = new Vector2(0f, 415f);

            ctrl.scenePanelTitle = CreateText(panel.transform, "PanelTitle", "杭州 · 场景与状态", uiFont, 34, WarmInkCocoa);
            var ptRect = ctrl.scenePanelTitle.GetComponent<RectTransform>();
            ptRect.anchorMin = new Vector2(0.05f, 0.77f);
            ptRect.anchorMax = new Vector2(0.75f, 0.95f);
            ptRect.offsetMin = Vector2.zero;
            ptRect.offsetMax = Vector2.zero;
            ctrl.scenePanelTitle.alignment = TextAnchor.MiddleLeft;

            var closeBtn = CreateWarmPillButton(panel.transform, "BtnCloseScene", cardBg, "完成", WarmCaramelBtn, Color.white, uiFont, out _);
            var cbRect = closeBtn.GetComponent<RectTransform>();
            cbRect.anchorMin = new Vector2(0.77f, 0.78f);
            cbRect.anchorMax = new Vector2(0.95f, 0.94f);
            cbRect.offsetMin = Vector2.zero;
            cbRect.offsetMax = Vector2.zero;
            UnityEventTools.AddVoidPersistentListener(closeBtn.onClick, ctrl.CloseScenePanel);

            var row1 = new GameObject("SceneRow", typeof(RectTransform));
            row1.transform.SetParent(panel.transform, false);
            var r1Rect = row1.GetComponent<RectTransform>();
            r1Rect.anchorMin = new Vector2(0.05f, 0.44f);
            r1Rect.anchorMax = new Vector2(0.95f, 0.72f);
            r1Rect.offsetMin = Vector2.zero;
            r1Rect.offsetMax = Vector2.zero;
            var r1Layout = row1.AddComponent<HorizontalLayoutGroup>();
            r1Layout.spacing = 18f;
            r1Layout.childControlWidth = true;
            r1Layout.childControlHeight = true;
            r1Layout.childForceExpandWidth = true;
            r1Layout.childForceExpandHeight = true;

            ctrl.sceneChoiceButtons = new Button[3];
            ctrl.sceneChoiceLabels = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var b = CreateWarmPillButton(row1.transform, $"SceneBtn_{i}", cardBg, "场景", Color.white, WarmInkCocoa, uiFont, out Text lbl);
                ctrl.sceneChoiceButtons[i] = b;
                ctrl.sceneChoiceLabels[i] = lbl;
                UnityEventTools.AddIntPersistentListener(b.onClick, ctrl.OnClickSceneChoice, idx);
            }

            var row2 = new GameObject("StateRow", typeof(RectTransform));
            row2.transform.SetParent(panel.transform, false);
            var r2Rect = row2.GetComponent<RectTransform>();
            r2Rect.anchorMin = new Vector2(0.05f, 0.14f);
            r2Rect.anchorMax = new Vector2(0.95f, 0.39f);
            r2Rect.offsetMin = Vector2.zero;
            r2Rect.offsetMax = Vector2.zero;
            var r2Layout = row2.AddComponent<HorizontalLayoutGroup>();
            r2Layout.spacing = 14f;
            r2Layout.childControlWidth = true;
            r2Layout.childControlHeight = true;
            r2Layout.childForceExpandWidth = true;
            r2Layout.childForceExpandHeight = true;

            ctrl.stateChoiceButtons = new Button[4];
            ctrl.stateChoiceLabels = new Text[4];
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var b = CreateWarmPillButton(row2.transform, $"StateBtn_{i}", cardBg, "状态", Color.white, WarmInkCocoa, uiFont, out Text lbl);
                ctrl.stateChoiceButtons[i] = b;
                ctrl.stateChoiceLabels[i] = lbl;
                UnityEventTools.AddIntPersistentListener(b.onClick, ctrl.OnClickStateChoice, idx);
            }

            ctrl.stateHintText = CreateText(panel.transform, "StateHint", "", uiFont, 24, WarmSubText);
            var shRect = ctrl.stateHintText.GetComponent<RectTransform>();
            shRect.anchorMin = new Vector2(0.05f, 0.02f);
            shRect.anchorMax = new Vector2(0.95f, 0.14f);
            shRect.offsetMin = Vector2.zero;
            shRect.offsetMax = Vector2.zero;

            panel.SetActive(false);
            ctrl.scenePanel = panel;

            // ===== WARM CHINESE FIRST-LAUNCH ROLE PICKER =====
            var pickerOverlay = new GameObject("RolePickerOverlay", typeof(RectTransform), typeof(Image));
            pickerOverlay.transform.SetParent(safeObj.transform, false);
            StretchFull(pickerOverlay.GetComponent<RectTransform>());
            pickerOverlay.GetComponent<Image>().color = new Color(0.14f, 0.10f, 0.08f, 0.84f);

            var card = new GameObject("PickerCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(pickerOverlay.transform, false);
            var cardImg = card.GetComponent<Image>();
            cardImg.sprite = cardBg;
            cardImg.type = Image.Type.Sliced;
            cardImg.color = new Color(1.00f, 0.97f, 0.93f, 0.99f);
            var cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.08f, 0.28f);
            cardRect.anchorMax = new Vector2(0.92f, 0.72f);
            cardRect.offsetMin = Vector2.zero;
            cardRect.offsetMax = Vector2.zero;

            var title = CreateText(card.transform, "Title", "谁拿着这台手机？", uiFont, 44, WarmInkCocoa);
            var tRect = title.GetComponent<RectTransform>();
            tRect.anchorMin = new Vector2(0.05f, 0.80f);
            tRect.anchorMax = new Vector2(0.95f, 0.95f);
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;

            var sub = CreateText(card.transform, "Subtitle", "场景、状态与纸飞机方向都会跟随你的身份", uiFont, 25, WarmSubText);
            var sRect = sub.GetComponent<RectTransform>();
            sRect.anchorMin = new Vector2(0.05f, 0.70f);
            sRect.anchorMax = new Vector2(0.95f, 0.80f);
            sRect.offsetMin = Vector2.zero;
            sRect.offsetMax = Vector2.zero;

            Button pickHz = CreateRoleChoiceButton(card.transform, "PickHZ", cardBg, hzPortrait, "杭州", WarmCoralHz, uiFont);
            var hzR = pickHz.GetComponent<RectTransform>();
            hzR.anchorMin = new Vector2(0.07f, 0.10f);
            hzR.anchorMax = new Vector2(0.47f, 0.65f);
            hzR.offsetMin = Vector2.zero;
            hzR.offsetMax = Vector2.zero;
            UnityEventTools.AddVoidPersistentListener(pickHz.onClick, ctrl.SelectRoleHangzhou);

            Button pickSg = CreateRoleChoiceButton(card.transform, "PickSG", cardBg, sgPortrait, "新加坡", WarmSageSg, uiFont);
            var sgR = pickSg.GetComponent<RectTransform>();
            sgR.anchorMin = new Vector2(0.53f, 0.10f);
            sgR.anchorMax = new Vector2(0.93f, 0.65f);
            sgR.offsetMin = Vector2.zero;
            sgR.offsetMax = Vector2.zero;
            UnityEventTools.AddVoidPersistentListener(pickSg.onClick, ctrl.SelectRoleSingapore);

            ctrl.rolePickerPanel = pickerOverlay;
        }

        private static void StretchFull(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
        }

        private static Text CreateText(Transform parent, string name, string content, Font font, int size, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            var t = obj.GetComponent<Text>();
            t.text = content;
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            return t;
        }

        private static Button CreateWarmPillButton(Transform parent, string name, Sprite bgSpr, string caption, Color tint, Color textCol, Font font, out Text labelText)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            var img = obj.GetComponent<Image>();
            img.sprite = bgSpr;
            img.type = Image.Type.Sliced;
            img.color = tint;
            var btn = obj.GetComponent<Button>();
            btn.targetGraphic = img;

            labelText = CreateText(obj.transform, "Label", caption, font, 30, textCol);
            StretchFull(labelText.GetComponent<RectTransform>());
            return btn;
        }

        private static Button CreateWarmIconButton(Transform parent, string name, Sprite bgSpr, Sprite iconSpr, string caption, Font font, out Text labelText)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            var bg = obj.GetComponent<Image>();
            bg.sprite = bgSpr;
            bg.type = Image.Type.Sliced;
            bg.color = WarmCardCream;
            var btn = obj.GetComponent<Button>();
            btn.targetGraphic = bg;

            var iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconObj.transform.SetParent(obj.transform, false);
            var iconImg = iconObj.GetComponent<Image>();
            iconImg.sprite = iconSpr;
            iconImg.preserveAspect = true;
            var ir = iconObj.GetComponent<RectTransform>();
            ir.anchorMin = new Vector2(0.24f, 0.36f);
            ir.anchorMax = new Vector2(0.76f, 0.88f);
            ir.offsetMin = Vector2.zero;
            ir.offsetMax = Vector2.zero;

            labelText = CreateText(obj.transform, "Caption", caption, font, 27, WarmInkCocoa);
            var lr = labelText.GetComponent<RectTransform>();
            lr.anchorMin = new Vector2(0.04f, 0.06f);
            lr.anchorMax = new Vector2(0.96f, 0.36f);
            lr.offsetMin = Vector2.zero;
            lr.offsetMax = Vector2.zero;
            return btn;
        }

        private static Button CreateRoleChoiceButton(Transform parent, string name, Sprite bgSpr, Sprite portraitSpr, string caption, Color tint, Font font)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            var bg = obj.GetComponent<Image>();
            bg.sprite = bgSpr;
            bg.type = Image.Type.Sliced;
            bg.color = tint;
            var btn = obj.GetComponent<Button>();
            btn.targetGraphic = bg;

            var pObj = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
            pObj.transform.SetParent(obj.transform, false);
            var pImg = pObj.GetComponent<Image>();
            pImg.sprite = portraitSpr;
            pImg.preserveAspect = true;
            var pr = pObj.GetComponent<RectTransform>();
            pr.anchorMin = new Vector2(0.14f, 0.28f);
            pr.anchorMax = new Vector2(0.86f, 0.90f);
            pr.offsetMin = Vector2.zero;
            pr.offsetMax = Vector2.zero;

            var lbl = CreateText(obj.transform, "Label", caption, font, 34, Color.white);
            var lr = lbl.GetComponent<RectTransform>();
            lr.anchorMin = new Vector2(0.05f, 0.04f);
            lr.anchorMax = new Vector2(0.95f, 0.26f);
            lr.offsetMin = Vector2.zero;
            lr.offsetMax = Vector2.zero;
            return btn;
        }
    }
}
