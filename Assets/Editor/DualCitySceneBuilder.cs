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
        private const string ScenePath = "Assets/Scenes/DualCityHome.unity";
        private const string PixelDir = "Assets/PixelArt";
        private const string ScenesArtDir = "Assets/PixelArt/Scenes";
        private const float UiPPU = 16f;
        private const float ScenePPU = 26f; // 360x270 -> 13.846 x 10.385 world units

        [MenuItem("DualCity/1. Rebuild 2D Pixel Shell Scene & Settings")]
        public static void RebuildAll()
        {
            ConfigureProjectSettings();
            ConfigurePixelArtImporters();
            BuildLoFiPixelScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[DualCity] High-craft Lo-Fi 2.5D Pixel-Art scene rebuilt (v0.8.0).");
        }

        [MenuItem("DualCity/2. Build iPhone WebGL")]
        public static void BuildWebGL()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                Debug.LogError("[DualCity] Web Build Support (WebGL) module is not installed locally. Use GitHub Actions workflow instead!");
                return;
            }

            ConfigureProjectSettings();
            ConfigurePixelArtImporters();
            if (!File.Exists(ScenePath)) BuildLoFiPixelScene();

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
                Debug.LogError($"[DualCity] WebGL build failed: {report.summary.result}");
                return;
            }

            CopyCloudflareHeaders(outputDir);
            Debug.Log($"[DualCity] WebGL iPhone PWA build succeeded -> {outputDir}");
        }

        public static void BuildWebGLForCI()
        {
            try
            {
                ConfigureProjectSettings();
                ConfigurePixelArtImporters();
                if (!File.Exists(ScenePath)) BuildLoFiPixelScene();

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

                Debug.Log($"[DualCity CI] Starting v0.8.0 Lo-Fi Pixel WebGL build -> {outputDir}");
                var report = BuildPipeline.BuildPlayer(options);
                if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                {
                    Debug.LogError($"[DualCity CI] WebGL build failed: {report.summary.result}");
                    EditorApplication.Exit(1);
                    return;
                }

                CopyCloudflareHeaders(outputDir);
                Debug.Log($"[DualCity CI] WebGL build succeeded ({report.summary.totalSize} bytes) -> {outputDir}");
                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }

        [MenuItem("DualCity/3. Build Windows Quick Preview")]
        public static void BuildWindowsPreview()
        {
            ConfigureProjectSettings();
            ConfigurePixelArtImporters();
            BuildLoFiPixelScene();

            string outputDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Build", "WindowsPreview"));
            Directory.CreateDirectory(outputDir);
            string exePath = Path.Combine(outputDir, "DualCityHome.exe");

            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 430;
            PlayerSettings.defaultScreenHeight = 932;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[DualCity] Windows Preview build result: {report.summary.result} -> {exePath}");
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
            PlayerSettings.companyName = "DualCity";
            PlayerSettings.productName = "DualCityHome";
            PlayerSettings.bundleVersion = "0.8.0";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

            PlayerSettings.WebGL.template = "PROJECT:iPhonePWA";
            PlayerSettings.WebGL.nameFilesAsHashes = true;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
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

                bool isSceneArt = relPath.StartsWith(ScenesArtDir + "/") && !relPath.Contains("portrait_");
                float targetPpu = isSceneArt ? ScenePPU : UiPPU;

                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; changed = true; }
                if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; changed = true; }
                if (Mathf.Abs(importer.spritePixelsPerUnit - targetPpu) > 0.01f) { importer.spritePixelsPerUnit = targetPpu; changed = true; }
                if (importer.filterMode != FilterMode.Point) { importer.filterMode = FilterMode.Point; changed = true; }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
                if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
                if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; changed = true; }

                if (isSceneArt)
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
            if (s == null) Debug.LogWarning($"[DualCity] Sprite not found: {full}");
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
            float cu, float cv,
            float bu, float bv,
            float gu, float gv,
            Color glowCol,
            float glowScale,
            Rect windowRect,
            bool keepPhoneGlow = false,
            float pu = 0.5f, float pv = 0.5f)
        {
            return new SceneIllustrationPreset
            {
                artSprite = LoadSpr($"Scenes/{file}.png"),
                darkSprite = LoadSpr($"Scenes/{file}_dark.png"),
                throwSprite = LoadSprOptional($"Scenes/{file}_throw.png"),
                throwDarkSprite = LoadSprOptional($"Scenes/{file}_throw_dark.png"),
                happySprite = LoadSprOptional($"Scenes/{file}_happy.png"),
                happyDarkSprite = LoadSprOptional($"Scenes/{file}_happy_dark.png"),
                windowMaskSprite = LoadSpr($"Scenes/{file}_winmask.png"),
                charNormPos = new Vector2(cu, cv),
                bubbleNormPos = new Vector2(bu, bv),
                glowNormPos = new Vector2(gu, gv),
                glowColor = glowCol,
                glowScale = glowScale,
                keepPhoneGlowWhenDark = keepPhoneGlow,
                phoneGlowNormPos = new Vector2(pu, pv),
                windowNormRect = windowRect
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
            cam.orthographicSize = 15.10f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.094f, 0.075f, 0.176f);
            cam.nearClipPlane = -10f;
            cam.farClipPlane = 20f;
            camObj.transform.position = new Vector3(0f, 0f, -10f);
            camObj.AddComponent<AudioListener>();

            // Shared UI & FX Sprites
            Sprite whiteSq = LoadSpr("pixel_white.png");
            Sprite glowSpr = LoadSpr("pixel_glow.png");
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

            Sprite portraitHz = LoadSpr("Scenes/portrait_hz.png");
            Sprite portraitSg = LoadSpr("Scenes/portrait_sg.png");

            // ===== TWINKLING TWILIGHT BACKGROUND STARS =====
            var starsRoot = new GameObject("TwilightStars").transform;
            Vector2[] starPositions =
            {
                new Vector2(-6.2f, 14.3f), new Vector2(-3.5f, 15.0f), new Vector2(3.7f, 14.6f),
                new Vector2(6.0f, 13.5f), new Vector2(-6.4f, -0.2f), new Vector2(6.3f, -0.7f),
                new Vector2(-5.9f, -13.4f), new Vector2(5.6f, -13.8f), new Vector2(0.55f, -0.1f)
            };
            for (int i = 0; i < starPositions.Length; i++)
            {
                var sObj = CreateSpriteObj(starsRoot, $"Star_{i}", starFrames[i % 2], starPositions[i], -20);
                var anim = sObj.AddComponent<PixelSpriteAnimator>();
                anim.frames = starFrames;
                anim.framesPerSecond = 1.6f + (i % 3) * 0.4f;
                anim.randomizePhase = true;
            }

            // ===== CARD 1: HANGZHOU LO-FI PIXEL SCENE (PERMANENTLY SEAMLESSLY JOINED TOP) =====
            var hzRoot = new GameObject("HangzhouRoom").transform;
            hzRoot.localPosition = new Vector3(0f, DualCityPixelController.HzRoomY, 0f);
            AddCardMask(hzRoot, whiteSq);

            var hzArtCurObj = CreateSpriteObj(hzRoot, "HZ_ArtCurrent", LoadSpr("Scenes/hz_home_idle.png"), Vector3.zero, 0);
            var hzArtFadeObj = CreateSpriteObj(hzRoot, "HZ_ArtFadeFrom", null, Vector3.zero, 2);
            var hzFadeSr = hzArtFadeObj.GetComponent<SpriteRenderer>();
            hzFadeSr.color = new Color(1f, 1f, 1f, 0f);

            // Dedicated Window-Only Weather Mask (orders 4..8 -> strictly clips WindowWeatherTint(6) & Rain(7) to window panes!)
            SpriteMask hzWinMask = AddWindowWeatherMask(hzRoot, "HZ_WindowWeatherMask", LoadSpr("Scenes/hz_home_idle_winmask.png"));
            var hzWinTintObj = CreateSpriteObj(hzRoot, "HZ_WindowWeatherTint", whiteSq, Vector3.zero, 6, SpriteMaskInteraction.VisibleInsideMask);
            var hzWinTintSr = hzWinTintObj.GetComponent<SpriteRenderer>();
            hzWinTintSr.color = new Color(0f, 0f, 0f, 0f);
            GameObject hzRain = CreateRainGroup(hzRoot, "HZ_Rain", rainSpr);

            var hzNightObj = CreateSpriteObj(hzRoot, "HZ_NightDim", whiteSq, Vector3.zero, 14, SpriteMaskInteraction.VisibleInsideMask);
            hzNightObj.transform.localScale = new Vector3(DualCityPixelController.CardWorldW, DualCityPixelController.CardWorldH, 1f);
            var hzNightSr = hzNightObj.GetComponent<SpriteRenderer>();
            hzNightSr.color = new Color(0.04f, 0.04f, 0.14f, 0f);

            var hzGlowObj = CreateSpriteObj(hzRoot, "HZ_AmbientGlow", glowSpr, Vector3.zero, 16, SpriteMaskInteraction.VisibleInsideMask);
            CreateAmbientMotes(hzRoot, "HZ_Motes", starFrames[0], new Color(1f, 0.88f, 0.65f, 0.45f));

            // Interactive character hitbox & bouncing pixel heart bubble
            var hzAnchorObj = new GameObject("HZ_CharAnchor");
            hzAnchorObj.transform.SetParent(hzRoot, false);
            var hzCol = hzAnchorObj.AddComponent<BoxCollider2D>();
            hzCol.size = new Vector2(3.8f, 4.8f);

            var hzBubble = CreateSpriteObj(hzRoot, "HZ_HeartBubble", bubbleSpr, Vector3.zero, 28);
            hzBubble.transform.localScale = Vector3.one * 1.15f;
            hzBubble.SetActive(false);

            if (tagHz != null)
                CreateSpriteObj(hzRoot, "HZ_CityTag", tagHz, DualCityPixelController.NormToCardLocal(new Vector2(0.14f, 0.07f)), 24);
            var hzBadgeObj = CreateSpriteObj(hzRoot, "HZ_RoleBadge", badgeMe, DualCityPixelController.NormToCardLocal(new Vector2(0.90f, 0.07f)), 24);

            // ===== CARD 2: SINGAPORE LO-FI PIXEL SCENE (PERMANENTLY SEAMLESSLY JOINED BOTTOM) =====
            var sgRoot = new GameObject("SingaporeRoom").transform;
            sgRoot.localPosition = new Vector3(0f, DualCityPixelController.SgRoomY, 0f);
            AddCardMask(sgRoot, whiteSq);

            var sgArtCurObj = CreateSpriteObj(sgRoot, "SG_ArtCurrent", LoadSpr("Scenes/sg_home_idle.png"), Vector3.zero, 0);
            var sgArtFadeObj = CreateSpriteObj(sgRoot, "SG_ArtFadeFrom", null, Vector3.zero, 2);
            var sgFadeSr = sgArtFadeObj.GetComponent<SpriteRenderer>();
            sgFadeSr.color = new Color(1f, 1f, 1f, 0f);

            // Dedicated Window-Only Weather Mask (orders 4..8 -> strictly clips WindowWeatherTint(6) & Rain(7) to window panes!)
            SpriteMask sgWinMask = AddWindowWeatherMask(sgRoot, "SG_WindowWeatherMask", LoadSpr("Scenes/sg_home_idle_winmask.png"));
            var sgWinTintObj = CreateSpriteObj(sgRoot, "SG_WindowWeatherTint", whiteSq, Vector3.zero, 6, SpriteMaskInteraction.VisibleInsideMask);
            var sgWinTintSr = sgWinTintObj.GetComponent<SpriteRenderer>();
            sgWinTintSr.color = new Color(0f, 0f, 0f, 0f);
            GameObject sgRain = CreateRainGroup(sgRoot, "SG_Rain", rainSpr);

            var sgNightObj = CreateSpriteObj(sgRoot, "SG_NightDim", whiteSq, Vector3.zero, 14, SpriteMaskInteraction.VisibleInsideMask);
            sgNightObj.transform.localScale = new Vector3(DualCityPixelController.CardWorldW, DualCityPixelController.CardWorldH, 1f);
            var sgNightSr = sgNightObj.GetComponent<SpriteRenderer>();
            sgNightSr.color = new Color(0.04f, 0.04f, 0.14f, 0f);

            var sgGlowObj = CreateSpriteObj(sgRoot, "SG_AmbientGlow", glowSpr, Vector3.zero, 16, SpriteMaskInteraction.VisibleInsideMask);
            CreateAmbientMotes(sgRoot, "SG_Motes", starFrames[0], new Color(0.82f, 0.96f, 1f, 0.45f));

            var sgAnchorObj = new GameObject("SG_CharAnchor");
            sgAnchorObj.transform.SetParent(sgRoot, false);
            var sgCol = sgAnchorObj.AddComponent<BoxCollider2D>();
            sgCol.size = new Vector2(3.6f, 4.4f);

            var sgBubble = CreateSpriteObj(sgRoot, "SG_HeartBubble", bubbleSpr, Vector3.zero, 28);
            sgBubble.transform.localScale = Vector3.one * 1.15f;
            sgBubble.SetActive(false);

            if (tagSg != null)
                CreateSpriteObj(sgRoot, "SG_CityTag", tagSg, DualCityPixelController.NormToCardLocal(new Vector2(0.15f, 0.07f)), 24);
            var sgBadgeObj = CreateSpriteObj(sgRoot, "SG_RoleBadge", badgeTa, DualCityPixelController.NormToCardLocal(new Vector2(0.90f, 0.07f)), 24);

            // ===== DELICATE BEATING HEART RIGHT ON THE JOINED CENTER SEAM =====
            var seamHeart = CreateSpriteObj(null, "SeamHeart", heartSpr, new Vector3(0f, -0.15f, 0f), 28);
            seamHeart.transform.localScale = Vector3.one * 0.85f;

            // ===== FLYING PIXEL PAPER PLANE =====
            var planeObj = CreateSpriteObj(null, "PaperPlane", planeSpr, Vector3.zero, 34);
            planeObj.SetActive(false);

            // ===== MANAGER & EXACT PER-SCENE ANCHORS =====
            var mgrObj = new GameObject("DualCityManager");
            var weather = mgrObj.AddComponent<DualCityWeatherService>();
            var ctrl = mgrObj.AddComponent<DualCityPixelController>();

            ctrl.hangzhouRoom = hzRoot;
            ctrl.singaporeRoom = sgRoot;
            ctrl.seamHeart = seamHeart.transform;

            ctrl.hzArtCurrent = hzArtCurObj.GetComponent<SpriteRenderer>();
            ctrl.hzArtFadeFrom = hzFadeSr;
            ctrl.sgArtCurrent = sgArtCurObj.GetComponent<SpriteRenderer>();
            ctrl.sgArtFadeFrom = sgFadeSr;

            // Exact visual anchor, 2-pane window glass bounding box, and dark-mode phone glow coordinates!
            Color warmLamp = new Color(1.0f, 0.82f, 0.45f, 0.55f);
            Color duskGlow = new Color(1.0f, 0.78f, 0.52f, 0.45f);
            Rect hzWinRect = new Rect(0.31f, 0.20f, 0.38f, 0.31f);
            Rect sgWinRect = new Rect(0.27f, 0.14f, 0.41f, 0.39f);
            Rect fullRect  = new Rect(0.00f, 0.00f, 1.00f, 1.00f);

            ctrl.hzHomeIdle   = MakePreset("hz_home_idle",   0.680f, 0.615f, 0.680f, 0.165f, 0.717f, 0.448f, warmLamp, 1.55f, hzWinRect);
            ctrl.hzHomeBed    = MakePreset("hz_home_bed",    0.185f, 0.650f, 0.160f, 0.420f, 0.717f, 0.448f, warmLamp, 1.55f, hzWinRect, keepPhoneGlow: true, pu: 0.294f, pv: 0.615f);
            ctrl.hzHomePc     = MakePreset("hz_home_pc",     0.608f, 0.535f, 0.608f, 0.275f, 0.717f, 0.448f, warmLamp, 1.55f, hzWinRect);
            ctrl.hzOfficeWork = MakePreset("hz_office_work", 0.720f, 0.380f, 0.720f, 0.150f, 0.490f, 0.440f, warmLamp, 1.75f, new Rect(0.00f, 0.00f, 1.00f, 0.66f));
            ctrl.hzOfficeGym  = MakePreset("hz_office_gym",  0.490f, 0.380f, 0.490f, 0.150f, 0.500f, 0.140f, warmLamp, 1.70f, new Rect(0.62f, 0.10f, 0.38f, 0.48f));
            ctrl.hzOutdoor    = MakePreset("hz_outdoor",     0.640f, 0.360f, 0.640f, 0.130f, 0.440f, 0.650f, duskGlow, 1.50f, fullRect);

            ctrl.sgHomeIdle      = MakePreset("sg_home_idle",      0.350f, 0.563f, 0.350f, 0.178f, 0.790f, 0.480f, warmLamp, 1.65f, sgWinRect);
            ctrl.sgHomeBed       = MakePreset("sg_home_bed",       0.867f, 0.548f, 0.872f, 0.341f, 0.790f, 0.480f, warmLamp, 1.65f, sgWinRect, keepPhoneGlow: true, pu: 0.815f, pv: 0.560f);
            ctrl.sgSchoolWork    = MakePreset("sg_school_work",    0.630f, 0.380f, 0.630f, 0.140f, 0.180f, 0.500f, warmLamp, 1.70f, new Rect(0.00f, 0.00f, 0.62f, 0.62f));
            ctrl.sgOutdoorPark   = MakePreset("sg_outdoor_park",   0.500f, 0.440f, 0.500f, 0.190f, 0.640f, 0.240f, duskGlow, 1.95f, fullRect);
            ctrl.sgOutdoorStreet = MakePreset("sg_outdoor_street", 0.670f, 0.580f, 0.670f, 0.380f, 0.890f, 0.410f, duskGlow, 1.65f, fullRect);

            ctrl.hzCharAnchor = hzAnchorObj.transform;
            ctrl.hzHeartBubble = hzBubble;
            ctrl.sgCharAnchor = sgAnchorObj.transform;
            ctrl.sgHeartBubble = sgBubble;

            ctrl.hzRoleBadge = hzBadgeObj.GetComponent<SpriteRenderer>();
            ctrl.sgRoleBadge = sgBadgeObj.GetComponent<SpriteRenderer>();
            ctrl.badgeMeSprite = badgeMe;
            ctrl.badgeTaSprite = badgeTa;

            ctrl.hzAmbientGlow = hzGlowObj.GetComponent<SpriteRenderer>();
            ctrl.sgAmbientGlow = sgGlowObj.GetComponent<SpriteRenderer>();
            ctrl.hzNightOverlay = hzNightSr;
            ctrl.sgNightOverlay = sgNightSr;
            ctrl.hzWindowWeatherMask = hzWinMask;
            ctrl.sgWindowWeatherMask = sgWinMask;
            ctrl.cardFullMaskSprite = whiteSq;
            ctrl.hzWindowWeatherTint = hzWinTintSr;
            ctrl.sgWindowWeatherTint = sgWinTintSr;
            ctrl.hzRainGroup = hzRain;
            ctrl.sgRainGroup = sgRain;
            ctrl.weatherService = weather;
            ctrl.paperPlane = planeObj.transform;
            ctrl.heartParticleSprite = heartSpr;
            ctrl.whooshFxSprite = fxWhoosh;
            ctrl.sparkleFxSprite = fxSparkle;
            ctrl.musicNoteFxSprite = fxMusicNote;

            BuildPixelHud(
                ctrl,
                LoadSpr("ui_pixel_btn.png"),
                LoadSpr("icon_scene.png"),
                planeSpr,
                LoadSpr("icon_lamp.png"),
                LoadSpr("icon_note.png"),
                portraitHz,
                portraitSg
            );

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static void AddCardMask(Transform cardRoot, Sprite whiteSq)
        {
            var maskObj = new GameObject("CardMask");
            maskObj.transform.SetParent(cardRoot, false);
            maskObj.transform.localScale = new Vector3(DualCityPixelController.CardWorldW - 0.12f, DualCityPixelController.CardWorldH - 0.12f, 1f);
            var mask = maskObj.AddComponent<SpriteMask>();
            mask.sprite = whiteSq;
            mask.isCustomRangeActive = true;
            mask.backSortingOrder = 10;
            mask.frontSortingOrder = 20;
        }

        private static SpriteMask AddWindowWeatherMask(Transform cardRoot, string name, Sprite initialMaskSprite)
        {
            var maskObj = new GameObject(name);
            maskObj.transform.SetParent(cardRoot, false);
            maskObj.transform.localPosition = Vector3.zero;
            maskObj.transform.localScale = Vector3.one;
            var mask = maskObj.AddComponent<SpriteMask>();
            mask.sprite = initialMaskSprite;
            mask.alphaCutoff = 0.5f;
            mask.isCustomRangeActive = true;
            mask.backSortingOrder = 4;
            mask.frontSortingOrder = 8;
            return mask;
        }

        private static void CreateAmbientMotes(Transform parent, string name, Sprite moteSpr, Color tint)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            Vector2[] offsets =
            {
                new Vector2(-4.5f, 2.2f), new Vector2(-1.4f, -1.8f), new Vector2(1.8f, 2.5f),
                new Vector2(4.2f, -1.5f), new Vector2(0.2f, 0.6f)
            };
            for (int i = 0; i < offsets.Length; i++)
            {
                var m = CreateSpriteObj(root.transform, $"Mote_{i}", moteSpr, offsets[i], 18, SpriteMaskInteraction.VisibleInsideMask);
                m.transform.localScale = Vector3.one * (0.45f + (i % 2) * 0.2f);
                var sr = m.GetComponent<SpriteRenderer>();
                sr.color = tint;
                var anim = m.AddComponent<AmbientMoteAnimator>();
                anim.driftSpeed = 0.22f + i * 0.05f;
                anim.twinkleSpeed = 1.6f + i * 0.35f;
                anim.baseAlpha = 0.50f;
            }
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

        private static GameObject CreateRainGroup(Transform parent, string name, Sprite rainSpr)
        {
            var group = new GameObject(name);
            group.transform.SetParent(parent, false);
            for (int i = 0; i < 24; i++)
            {
                Vector3 pos = new Vector3(-3.0f + i * 0.26f, ((i * 43) % 50 - 25) * 0.14f, 0f);
                var drop = CreateSpriteObj(group.transform, $"Drop_{i}", rainSpr, pos, 7, SpriteMaskInteraction.VisibleInsideMask);
                drop.transform.localScale = Vector3.one * 0.82f;
                drop.GetComponent<SpriteRenderer>().color = new Color(0.84f, 0.93f, 1f, 0.78f);
            }
            group.SetActive(false);
            return group;
        }

        private static void BuildPixelHud(
            DualCityPixelController ctrl,
            Sprite btnBg,
            Sprite icoScene,
            Sprite icoPlane,
            Sprite icoLamp,
            Sprite icoNote,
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
            safeObj.AddComponent<SafeAreaFitter>();

            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // ===== TOP BAR =====
            var topBar = new GameObject("TopBanner", typeof(RectTransform), typeof(Image));
            topBar.transform.SetParent(safeObj.transform, false);
            var topImg = topBar.GetComponent<Image>();
            topImg.sprite = btnBg;
            topImg.color = new Color(1f, 1f, 1f, 0.94f);
            var topRect = topBar.GetComponent<RectTransform>();
            topRect.anchorMin = new Vector2(0.03f, 1f);
            topRect.anchorMax = new Vector2(0.97f, 1f);
            topRect.pivot = new Vector2(0.5f, 1f);
            topRect.anchoredPosition = new Vector2(0f, -16f);
            topRect.sizeDelta = new Vector2(0f, 146f);

            ctrl.topStatusText = CreateText(topBar.transform, "StatusText", "HZ Home · SG Home", uiFont, 29, new Color(1f, 0.95f, 0.88f));
            var stRect = ctrl.topStatusText.GetComponent<RectTransform>();
            stRect.anchorMin = new Vector2(0.03f, 0.48f);
            stRect.anchorMax = new Vector2(0.76f, 0.95f);
            stRect.offsetMin = Vector2.zero;
            stRect.offsetMax = Vector2.zero;
            ctrl.topStatusText.alignment = TextAnchor.MiddleLeft;

            ctrl.toastHintText = CreateText(topBar.transform, "HintText", "Tap Scene to switch place & pose!", uiFont, 25, new Color(1f, 0.78f, 0.84f));
            var htRect = ctrl.toastHintText.GetComponent<RectTransform>();
            htRect.anchorMin = new Vector2(0.03f, 0.06f);
            htRect.anchorMax = new Vector2(0.76f, 0.48f);
            htRect.offsetMin = Vector2.zero;
            htRect.offsetMax = Vector2.zero;
            ctrl.toastHintText.alignment = TextAnchor.MiddleLeft;

            var roleBtnObj = new GameObject("BtnRoleSwitch", typeof(RectTransform), typeof(Image), typeof(Button));
            roleBtnObj.transform.SetParent(topBar.transform, false);
            var roleBtnImg = roleBtnObj.GetComponent<Image>();
            roleBtnImg.sprite = btnBg;
            roleBtnImg.color = new Color(0.96f, 0.56f, 0.62f, 1f);
            var roleBtn = roleBtnObj.GetComponent<Button>();
            roleBtn.targetGraphic = roleBtnImg;
            var rbRect = roleBtnObj.GetComponent<RectTransform>();
            rbRect.anchorMin = new Vector2(0.77f, 0.16f);
            rbRect.anchorMax = new Vector2(0.97f, 0.84f);
            rbRect.offsetMin = Vector2.zero;
            rbRect.offsetMax = Vector2.zero;
            ctrl.roleSwitchLabel = CreateText(roleBtnObj.transform, "Label", "ME:HZ", uiFont, 28, Color.white);
            ctrl.roleSwitchLabel.fontStyle = FontStyle.Bold;
            StretchFull(ctrl.roleSwitchLabel.GetComponent<RectTransform>());
            UnityEventTools.AddVoidPersistentListener(roleBtn.onClick, ctrl.ToggleDeviceRole);

            // ===== BOTTOM 4-ICON PIXEL DOCK (Merge removed -> permanently seamless dual-panel!) =====
            var dock = new GameObject("PixelDock", typeof(RectTransform));
            dock.transform.SetParent(safeObj.transform, false);
            var dockRect = dock.GetComponent<RectTransform>();
            dockRect.anchorMin = new Vector2(0.04f, 0f);
            dockRect.anchorMax = new Vector2(0.96f, 0f);
            dockRect.pivot = new Vector2(0.5f, 0f);
            dockRect.anchoredPosition = new Vector2(0f, 20f);
            dockRect.sizeDelta = new Vector2(0f, 166f);

            var layout = dock.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 22f;
            layout.padding = new RectOffset(8, 8, 6, 6);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            Button bScene = CreatePixelIconButton(dock.transform, "BtnScene", btnBg, icoScene, "Scene", uiFont, out _);
            UnityEventTools.AddVoidPersistentListener(bScene.onClick, ctrl.ToggleScenePanel);

            Button bPlane = CreatePixelIconButton(dock.transform, "BtnPlane", btnBg, icoPlane, "To SG", uiFont, out Text planeLbl);
            ctrl.planeButtonLabel = planeLbl;
            UnityEventTools.AddVoidPersistentListener(bPlane.onClick, ctrl.LaunchPaperPlane);

            Button bLamp = CreatePixelIconButton(dock.transform, "BtnLamp", btnBg, icoLamp, "Light:ON", uiFont, out Text lampLbl);
            ctrl.lampButtonLabel = lampLbl;
            UnityEventTools.AddVoidPersistentListener(bLamp.onClick, ctrl.ToggleMyLamp);

            Button bNote = CreatePixelIconButton(dock.transform, "BtnNote", btnBg, icoNote, "Note", uiFont, out _);
            UnityEventTools.AddVoidPersistentListener(bNote.onClick, ctrl.OpenNoteInput);

            // ===== COMPACT SCENE & STATE SWITCHER PANEL =====
            var panel = new GameObject("SceneStatePanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(safeObj.transform, false);
            var pImg = panel.GetComponent<Image>();
            pImg.sprite = btnBg;
            pImg.color = new Color(1f, 1f, 1f, 0.97f);
            var pRect = panel.GetComponent<RectTransform>();
            pRect.anchorMin = new Vector2(0.04f, 0f);
            pRect.anchorMax = new Vector2(0.96f, 0f);
            pRect.pivot = new Vector2(0.5f, 0f);
            pRect.anchoredPosition = new Vector2(0f, 198f);
            pRect.sizeDelta = new Vector2(0f, 410f);

            ctrl.scenePanelTitle = CreateText(panel.transform, "PanelTitle", "Hangzhou · Scene & State", uiFont, 34, new Color(1f, 0.93f, 0.80f));
            ctrl.scenePanelTitle.fontStyle = FontStyle.Bold;
            var ptRect = ctrl.scenePanelTitle.GetComponent<RectTransform>();
            ptRect.anchorMin = new Vector2(0.05f, 0.78f);
            ptRect.anchorMax = new Vector2(0.76f, 0.95f);
            ptRect.offsetMin = Vector2.zero;
            ptRect.offsetMax = Vector2.zero;
            ctrl.scenePanelTitle.alignment = TextAnchor.MiddleLeft;

            var closeBtn = CreatePillButton(panel.transform, "BtnCloseScene", btnBg, "Done", new Color(0.45f, 0.42f, 0.62f), uiFont, out _);
            var cbRect = closeBtn.GetComponent<RectTransform>();
            cbRect.anchorMin = new Vector2(0.78f, 0.78f);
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
                var b = CreatePillButton(row1.transform, $"SceneBtn_{i}", btnBg, "Scene", Color.white, uiFont, out Text lbl);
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
            r2Layout.spacing = 18f;
            r2Layout.childControlWidth = true;
            r2Layout.childControlHeight = true;
            r2Layout.childForceExpandWidth = true;
            r2Layout.childForceExpandHeight = true;

            ctrl.stateChoiceButtons = new Button[3];
            ctrl.stateChoiceLabels = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var b = CreatePillButton(row2.transform, $"StateBtn_{i}", btnBg, "State", Color.white, uiFont, out Text lbl);
                ctrl.stateChoiceButtons[i] = b;
                ctrl.stateChoiceLabels[i] = lbl;
                UnityEventTools.AddIntPersistentListener(b.onClick, ctrl.OnClickStateChoice, idx);
            }

            ctrl.stateHintText = CreateText(panel.transform, "StateHint", "", uiFont, 24, new Color(0.86f, 0.86f, 0.96f));
            var shRect = ctrl.stateHintText.GetComponent<RectTransform>();
            shRect.anchorMin = new Vector2(0.05f, 0.02f);
            shRect.anchorMax = new Vector2(0.95f, 0.14f);
            shRect.offsetMin = Vector2.zero;
            shRect.offsetMax = Vector2.zero;

            panel.SetActive(false);
            ctrl.scenePanel = panel;

            // ===== FIRST-LAUNCH DEVICE IDENTITY PICKER WITH PIXEL PORTRAITS =====
            var pickerOverlay = new GameObject("RolePickerOverlay", typeof(RectTransform), typeof(Image));
            pickerOverlay.transform.SetParent(safeObj.transform, false);
            StretchFull(pickerOverlay.GetComponent<RectTransform>());
            pickerOverlay.GetComponent<Image>().color = new Color(0.08f, 0.06f, 0.15f, 0.86f);

            var card = new GameObject("PickerCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(pickerOverlay.transform, false);
            var cardImg = card.GetComponent<Image>();
            cardImg.sprite = btnBg;
            cardImg.color = new Color(1f, 1f, 1f, 0.98f);
            var cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.08f, 0.28f);
            cardRect.anchorMax = new Vector2(0.92f, 0.72f);
            cardRect.offsetMin = Vector2.zero;
            cardRect.offsetMax = Vector2.zero;

            var title = CreateText(card.transform, "Title", "Who holds this phone?", uiFont, 46, new Color(1f, 0.92f, 0.80f));
            title.fontStyle = FontStyle.Bold;
            var tRect = title.GetComponent<RectTransform>();
            tRect.anchorMin = new Vector2(0.05f, 0.80f);
            tRect.anchorMax = new Vector2(0.95f, 0.95f);
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;

            var sub = CreateText(card.transform, "Subtitle", "Scenes, states & plane follow your side!", uiFont, 27, new Color(0.84f, 0.84f, 0.94f));
            var sRect = sub.GetComponent<RectTransform>();
            sRect.anchorMin = new Vector2(0.05f, 0.70f);
            sRect.anchorMax = new Vector2(0.95f, 0.80f);
            sRect.offsetMin = Vector2.zero;
            sRect.offsetMax = Vector2.zero;

            Button pickHz = CreateRoleChoiceButton(card.transform, "PickHZ", btnBg, hzPortrait, "Hangzhou", new Color(0.92f, 0.54f, 0.56f), uiFont);
            var hzR = pickHz.GetComponent<RectTransform>();
            hzR.anchorMin = new Vector2(0.07f, 0.10f);
            hzR.anchorMax = new Vector2(0.47f, 0.65f);
            hzR.offsetMin = Vector2.zero;
            hzR.offsetMax = Vector2.zero;
            UnityEventTools.AddVoidPersistentListener(pickHz.onClick, ctrl.SelectRoleHangzhou);

            Button pickSg = CreateRoleChoiceButton(card.transform, "PickSG", btnBg, sgPortrait, "Singapore", new Color(0.40f, 0.74f, 0.84f), uiFont);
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

        private static Button CreatePillButton(Transform parent, string name, Sprite bgSpr, string caption, Color tint, Font font, out Text labelText)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            var img = obj.GetComponent<Image>();
            img.sprite = bgSpr;
            img.color = tint;
            var btn = obj.GetComponent<Button>();
            btn.targetGraphic = img;

            labelText = CreateText(obj.transform, "Label", caption, font, 32, Color.white);
            labelText.fontStyle = FontStyle.Bold;
            StretchFull(labelText.GetComponent<RectTransform>());
            return btn;
        }

        private static Button CreatePixelIconButton(Transform parent, string name, Sprite bgSpr, Sprite iconSpr, string caption, Font font, out Text labelText)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            var img = obj.GetComponent<Image>();
            img.sprite = bgSpr;
            img.color = Color.white;

            var btn = obj.GetComponent<Button>();
            btn.targetGraphic = img;

            var iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconObj.transform.SetParent(obj.transform, false);
            var iconImg = iconObj.GetComponent<Image>();
            iconImg.sprite = iconSpr;
            iconImg.preserveAspect = true;
            var ir = iconObj.GetComponent<RectTransform>();
            ir.anchorMin = new Vector2(0.20f, 0.38f);
            ir.anchorMax = new Vector2(0.80f, 0.88f);
            ir.offsetMin = Vector2.zero;
            ir.offsetMax = Vector2.zero;

            labelText = CreateText(obj.transform, "Label", caption, font, 23, new Color(1f, 0.95f, 0.90f));
            labelText.fontStyle = FontStyle.Bold;
            var lr = labelText.GetComponent<RectTransform>();
            lr.anchorMin = new Vector2(0f, 0.04f);
            lr.anchorMax = new Vector2(1f, 0.36f);
            lr.offsetMin = Vector2.zero;
            lr.offsetMax = Vector2.zero;

            return btn;
        }

        private static Button CreateRoleChoiceButton(Transform parent, string name, Sprite bgSpr, Sprite portraitSpr, string title, Color tint, Font font)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            var img = obj.GetComponent<Image>();
            img.sprite = bgSpr;
            img.color = tint;
            var btn = obj.GetComponent<Button>();
            btn.targetGraphic = img;

            var avObj = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
            avObj.transform.SetParent(obj.transform, false);
            var avImg = avObj.GetComponent<Image>();
            avImg.sprite = portraitSpr;
            avImg.preserveAspect = true;
            var ar = avObj.GetComponent<RectTransform>();
            ar.anchorMin = new Vector2(0.12f, 0.30f);
            ar.anchorMax = new Vector2(0.88f, 0.90f);
            ar.offsetMin = Vector2.zero;
            ar.offsetMax = Vector2.zero;

            var lbl = CreateText(obj.transform, "Label", title, font, 34, Color.white);
            lbl.fontStyle = FontStyle.Bold;
            var lr = lbl.GetComponent<RectTransform>();
            lr.anchorMin = new Vector2(0.05f, 0.05f);
            lr.anchorMax = new Vector2(0.95f, 0.28f);
            lr.offsetMin = Vector2.zero;
            lr.offsetMax = Vector2.zero;

            return btn;
        }
    }
}
