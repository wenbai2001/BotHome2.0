using System;
using System.IO;
using DualCity;
using UnityEditor;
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
        private const float PPU = 16f;
        private const float RoomHalfW = 110f; // 220x166 high-detail room
        private const float RoomHalfH = 83f;

        [MenuItem("DualCity/1. Rebuild 2D Pixel Shell Scene & Settings")]
        public static void RebuildAll()
        {
            ConfigureProjectSettings();
            ConfigurePixelArtImporters();
            BuildPixelShellScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[DualCity] High-detail 2D Pixel-Art scene (240x520) & per-device identity rebuilt.");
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
            if (!File.Exists(ScenePath)) BuildPixelShellScene();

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

        // Dedicated entry point for GitHub Actions (game-ci/unity-builder)
        public static void BuildWebGLForCI()
        {
            try
            {
                ConfigureProjectSettings();
                ConfigurePixelArtImporters();
                if (!File.Exists(ScenePath)) BuildPixelShellScene();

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

                Debug.Log($"[DualCity CI] Starting high-detail 2D Pixel WebGL build -> {outputDir}");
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
            BuildPixelShellScene();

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
            PlayerSettings.bundleVersion = "0.3.0";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

            PlayerSettings.WebGL.template = "PROJECT:iPhonePWA";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;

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

                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; changed = true; }
                if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; changed = true; }
                if (Mathf.Abs(importer.spritePixelsPerUnit - PPU) > 0.01f) { importer.spritePixelsPerUnit = PPU; changed = true; }
                if (importer.filterMode != FilterMode.Point) { importer.filterMode = FilterMode.Point; changed = true; }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
                if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
                if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; changed = true; }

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

        private static Vector3 RoomPxToLocal(float pxX, float pxY, float spriteW, float spriteH)
        {
            float lx = (pxX + spriteW * 0.5f - RoomHalfW) / PPU;
            float ly = (RoomHalfH - (pxY + spriteH * 0.5f)) / PPU;
            return new Vector3(lx, ly, 0f);
        }

        private static void BuildPixelShellScene()
        {
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Scenes"));
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Orthographic 2D Pixel Camera for 240x520 grid
            var camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            var cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 16.25f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.110f, 0.088f, 0.204f);
            cam.nearClipPlane = -10f;
            cam.farClipPlane = 20f;
            camObj.transform.position = new Vector3(0f, 0f, -10f);
            camObj.AddComponent<AudioListener>();

            // Sprites
            Sprite whiteSq = LoadSpr("pixel_white.png");
            Sprite glowSpr = LoadSpr("pixel_glow.png");
            Sprite cloudSpr = LoadSpr("pixel_cloud.png");
            Sprite planeSpr = LoadSpr("pixel_plane.png");
            Sprite heartSpr = LoadSpr("pixel_heart.png");
            Sprite bubbleSpr = LoadSpr("pixel_heart_bubble.png");
            Sprite rainSpr = LoadSpr("pixel_rain.png");
            Sprite capsuleSpr = LoadSpr("pixel_capsule.png");
            Sprite badgeMe = LoadSpr("badge_me.png");
            Sprite badgeTa = LoadSpr("badge_ta.png");
            Sprite tagHz = LoadSpr("tag_hz.png");
            Sprite tagSg = LoadSpr("tag_sg.png");

            Sprite[] starFrames = LoadFrames("star", 2);
            Sprite[] catFrames = LoadFrames("cat", 4);
            Sprite[] steamFrames = LoadFrames("steam", 4);
            Sprite[] fairyFrames = LoadFrames("fairy", 2);
            Sprite[] hzLampFrames = LoadFrames("hz_lamp", 2);
            Sprite[] sgLampFrames = LoadFrames("sg_lamp", 2);
            Sprite[] hzCharFrames = LoadFrames("char_hz", 6);
            Sprite[] sgCharFrames = LoadFrames("char_sg", 6);

            // ===== TWINKLING TWILIGHT STARS =====
            var starsRoot = new GameObject("TwilightStars").transform;
            Vector2[] starPositions =
            {
                new Vector2(-6.1f, 14.3f), new Vector2(-3.5f, 15.0f), new Vector2(3.7f, 14.6f),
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

            // ===== TOP CARD: HANGZHOU PIXEL ROOM (220x166) =====
            var hzRoot = new GameObject("HangzhouRoom").transform;
            hzRoot.localPosition = new Vector3(0f, 6.1875f, 0f);

            var hzSkyObj = CreateSpriteObj(hzRoot, "HZ_WindowSky", whiteSq, RoomPxToLocal(68, 15, 98, 62), -10);
            hzSkyObj.transform.localScale = new Vector3(98f / PPU, 62f / PPU, 1f);
            var hzSkySr = hzSkyObj.GetComponent<SpriteRenderer>();
            hzSkySr.color = new Color(0.84f, 0.56f, 0.58f);

            CreateSpriteObj(hzRoot, "HZ_Skyline", LoadSpr("hz_skyline.png"), RoomPxToLocal(68, 15, 98, 62), -5);
            GameObject hzRain = CreateRainGroup(hzRoot, "HZ_Rain", rainSpr, RoomPxToLocal(68, 15, 98, 62));

            CreateSpriteObj(hzRoot, "HZ_RoomArt", LoadSpr("hz_room.png"), Vector3.zero, 0);

            // City Nameplate + Ownership Badge (ME / TA)
            if (tagHz != null)
                CreateSpriteObj(hzRoot, "HZ_CityTag", tagHz, RoomPxToLocal(6, 6, tagHz.rect.width, tagHz.rect.height), 24);
            var hzBadgeObj = CreateSpriteObj(hzRoot, "HZ_RoleBadge", badgeMe, RoomPxToLocal(192, 6, 22, 11), 24);

            // Steaming Tea Animation
            var steamObj = CreateSpriteObj(hzRoot, "HZ_TeaSteam", steamFrames[0], RoomPxToLocal(180, 63, 14, 18), 5);
            var steamAnim = steamObj.AddComponent<PixelSpriteAnimator>();
            steamAnim.frames = steamFrames;
            steamAnim.framesPerSecond = 4.5f;

            // Interactive Desk Lamp + Warm Glow
            var hzLampObj = CreateSpriteObj(hzRoot, "HZ_Lamp", hzLampFrames[0], RoomPxToLocal(188, 64, 22, 28), 6);
            AddBoxCollider2D(hzLampObj, new Vector2(1.7f, 2.0f));
            var hzGlowObj = CreateSpriteObj(hzRoot, "HZ_LampGlow", glowSpr, RoomPxToLocal(170, 50, 58, 58), 22);

            // Interactive Mini Fridge Hitbox
            var hzFridgeHit = new GameObject("HZ_Fridge");
            hzFridgeHit.transform.SetParent(hzRoot, false);
            hzFridgeHit.transform.localPosition = RoomPxToLocal(10, 108, 34, 50);
            AddBoxCollider2D(hzFridgeHit, new Vector2(2.3f, 3.2f));

            // Animated Cozy Tabby Cat
            var catObj = CreateSpriteObj(hzRoot, "HZ_Cat", catFrames[0], RoomPxToLocal(114, 122, 32, 22), 9);
            var catAnim = catObj.AddComponent<PixelSpriteAnimator>();
            catAnim.frames = catFrames;
            catAnim.framesPerSecond = 3.0f;
            AddBoxCollider2D(catObj, new Vector2(2.2f, 1.6f));

            // Hangzhou Chibi Pixel Character (36x48)
            var hzCharObj = CreateSpriteObj(hzRoot, "HZ_Avatar", hzCharFrames[0], RoomPxToLocal(76, 92, 36, 48), 12);
            AddBoxCollider2D(hzCharObj, new Vector2(2.2f, 3.0f));
            var hzBubble = CreateSpriteObj(hzCharObj.transform, "HeartBubble", bubbleSpr, new Vector3(0f, 1.95f, 0f), 30);
            hzBubble.SetActive(false);
            var hzCharAnim = hzCharObj.AddComponent<PixelCharacterAnimator>();
            hzCharAnim.frames = hzCharFrames;
            hzCharAnim.heartBubble = hzBubble;

            // Cozy Night Dim Overlay
            var hzNightObj = CreateSpriteObj(hzRoot, "HZ_NightDim", whiteSq, Vector3.zero, 18);
            hzNightObj.transform.localScale = new Vector3(214f / PPU, 160f / PPU, 1f);
            var hzNightSr = hzNightObj.GetComponent<SpriteRenderer>();
            hzNightSr.color = new Color(0.08f, 0.06f, 0.20f, 0f);

            // ===== BOTTOM CARD: SINGAPORE PIXEL ROOM (220x166) =====
            var sgRoot = new GameObject("SingaporeRoom").transform;
            sgRoot.localPosition = new Vector3(0f, -6.9375f, 0f);

            var sgSkyObj = CreateSpriteObj(sgRoot, "SG_WindowSky", whiteSq, RoomPxToLocal(53, 17, 114, 64), -10);
            sgSkyObj.transform.localScale = new Vector3(114f / PPU, 64f / PPU, 1f);
            var sgSkySr = sgSkyObj.GetComponent<SpriteRenderer>();
            sgSkySr.color = new Color(0.42f, 0.78f, 0.86f);

            CreateSpriteObj(sgRoot, "SG_Skyline", LoadSpr("sg_skyline.png"), RoomPxToLocal(53, 17, 114, 64), -5);
            GameObject sgRain = CreateRainGroup(sgRoot, "SG_Rain", rainSpr, RoomPxToLocal(53, 17, 114, 64));

            CreateSpriteObj(sgRoot, "SG_RoomArt", LoadSpr("sg_room.png"), Vector3.zero, 0);

            if (tagSg != null)
                CreateSpriteObj(sgRoot, "SG_CityTag", tagSg, RoomPxToLocal(6, 6, tagSg.rect.width, tagSg.rect.height), 24);
            var sgBadgeObj = CreateSpriteObj(sgRoot, "SG_RoleBadge", badgeTa, RoomPxToLocal(192, 6, 22, 11), 24);

            // Twinkling Fairy String Lights
            var fairyObj = CreateSpriteObj(sgRoot, "SG_FairyLights", fairyFrames[0], RoomPxToLocal(8, 5, 204, 18), 5);
            var fairyAnim = fairyObj.AddComponent<PixelSpriteAnimator>();
            fairyAnim.frames = fairyFrames;
            fairyAnim.framesPerSecond = 2.0f;

            // Interactive Floor Lamp + Warm Glow
            var sgLampObj = CreateSpriteObj(sgRoot, "SG_Lamp", sgLampFrames[0], RoomPxToLocal(56, 80, 20, 44), 6);
            AddBoxCollider2D(sgLampObj, new Vector2(1.6f, 2.9f));
            var sgGlowObj = CreateSpriteObj(sgRoot, "SG_LampGlow", glowSpr, RoomPxToLocal(38, 64, 58, 58), 22);

            // Interactive Gacha Machine Hitbox
            var sgGachaObj = new GameObject("SG_Gacha");
            sgGachaObj.transform.SetParent(sgRoot, false);
            sgGachaObj.transform.localPosition = RoomPxToLocal(14, 64, 28, 62);
            AddBoxCollider2D(sgGachaObj, new Vector2(2.0f, 3.9f));

            // Singapore Chibi Pixel Character (36x48)
            var sgCharObj = CreateSpriteObj(sgRoot, "SG_Avatar", sgCharFrames[0], RoomPxToLocal(92, 92, 36, 48), 12);
            AddBoxCollider2D(sgCharObj, new Vector2(2.2f, 3.0f));
            var sgBubble = CreateSpriteObj(sgCharObj.transform, "HeartBubble", bubbleSpr, new Vector3(0f, 1.95f, 0f), 30);
            sgBubble.SetActive(false);
            var sgCharAnim = sgCharObj.AddComponent<PixelCharacterAnimator>();
            sgCharAnim.frames = sgCharFrames;
            sgCharAnim.heartBubble = sgBubble;

            // Cozy Night Dim Overlay
            var sgNightObj = CreateSpriteObj(sgRoot, "SG_NightDim", whiteSq, Vector3.zero, 18);
            sgNightObj.transform.localScale = new Vector3(214f / PPU, 160f / PPU, 1f);
            var sgNightSr = sgNightObj.GetComponent<SpriteRenderer>();
            sgNightSr.color = new Color(0.08f, 0.06f, 0.20f, 0f);

            // ===== MIDDLE PIXEL CLOUD & HEART DIVIDER =====
            var dividerRoot = new GameObject("CloudDivider").transform;
            dividerRoot.localPosition = new Vector3(0f, -0.375f, 0f);

            var cloud1 = CreateSpriteObj(dividerRoot, "Cloud_L", cloudSpr, new Vector3(-4.4f, 0.12f, 0f), 26);
            var cloud2 = CreateSpriteObj(dividerRoot, "Cloud_R", cloudSpr, new Vector3(4.2f, -0.08f, 0f), 26);
            var midHeart = CreateSpriteObj(dividerRoot, "MidHeart", heartSpr, new Vector3(0f, 0.02f, 0f), 28);
            var midHeartBob = midHeart.AddComponent<PixelSpriteAnimator>();
            midHeartBob.bobAmplitude = 0.12f;
            midHeartBob.bobSpeed = 3.2f;

            // ===== FLYING PIXEL PAPER PLANE =====
            var planeObj = CreateSpriteObj(null, "PaperPlane", planeSpr, Vector3.zero, 34);
            planeObj.SetActive(false);

            // ===== MANAGER & WEATHER =====
            var mgrObj = new GameObject("DualCityManager");
            var weather = mgrObj.AddComponent<DualCityWeatherService>();
            var ctrl = mgrObj.AddComponent<DualCityPixelController>();
            ctrl.hangzhouRoom = hzRoot;
            ctrl.singaporeRoom = sgRoot;
            ctrl.cloudDividerRoot = dividerRoot;
            ctrl.driftingClouds = new[] { cloud1.transform, cloud2.transform };
            ctrl.hzRoleBadge = hzBadgeObj.GetComponent<SpriteRenderer>();
            ctrl.sgRoleBadge = sgBadgeObj.GetComponent<SpriteRenderer>();
            ctrl.badgeMeSprite = badgeMe;
            ctrl.badgeTaSprite = badgeTa;
            ctrl.hzAvatar = hzCharAnim;
            ctrl.sgAvatar = sgCharAnim;
            ctrl.hzCatTransform = catObj.transform;
            ctrl.sgGachaTransform = sgGachaObj.transform;
            ctrl.hzLampRenderer = hzLampObj.GetComponent<SpriteRenderer>();
            ctrl.sgLampRenderer = sgLampObj.GetComponent<SpriteRenderer>();
            ctrl.hzLampOnSprite = hzLampFrames[0];
            ctrl.hzLampOffSprite = hzLampFrames[1];
            ctrl.sgLampOnSprite = sgLampFrames[0];
            ctrl.sgLampOffSprite = sgLampFrames[1];
            ctrl.hzLampGlow = hzGlowObj.GetComponent<SpriteRenderer>();
            ctrl.sgLampGlow = sgGlowObj.GetComponent<SpriteRenderer>();
            ctrl.hzNightOverlay = hzNightSr;
            ctrl.sgNightOverlay = sgNightSr;
            ctrl.hzWindowSky = hzSkySr;
            ctrl.sgWindowSky = sgSkySr;
            ctrl.hzRainGroup = hzRain;
            ctrl.sgRainGroup = sgRain;
            ctrl.weatherService = weather;
            ctrl.paperPlane = planeObj.transform;
            ctrl.heartParticleSprite = heartSpr;
            ctrl.capsuleParticleSprite = capsuleSpr;

            // ===== PIXEL-STYLED SAFE-AREA HUD + ROLE PICKER =====
            BuildPixelHud(
                ctrl,
                LoadSpr("ui_pixel_btn.png"),
                heartSpr,
                planeSpr,
                LoadSpr("icon_lamp.png"),
                LoadSpr("icon_note.png"),
                hzCharFrames[0],
                sgCharFrames[0]
            );

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static GameObject CreateSpriteObj(Transform parent, string name, Sprite sprite, Vector3 localPos, int sortingOrder)
        {
            var obj = new GameObject(name);
            if (parent != null) obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            var sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            return obj;
        }

        private static void AddBoxCollider2D(GameObject obj, Vector2 size)
        {
            var col = obj.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        private static GameObject CreateRainGroup(Transform parent, string name, Sprite rainSpr, Vector3 center)
        {
            var group = new GameObject(name);
            group.transform.SetParent(parent, false);
            group.transform.localPosition = center;
            for (int i = 0; i < 10; i++)
            {
                Vector3 pos = new Vector3(-2.4f + i * 0.55f, ((i * 37) % 24 - 12) * 0.12f, 0f);
                CreateSpriteObj(group.transform, $"Drop_{i}", rainSpr, pos, -7);
            }
            group.SetActive(false);
            return group;
        }

        private static void BuildPixelHud(
            DualCityPixelController ctrl,
            Sprite btnBg,
            Sprite icoHeart,
            Sprite icoPlane,
            Sprite icoLamp,
            Sprite icoNote,
            Sprite hzAvatarSpr,
            Sprite sgAvatarSpr)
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
            var safeRect = safeObj.GetComponent<RectTransform>();
            safeRect.anchorMin = Vector2.zero;
            safeRect.anchorMax = Vector2.one;
            safeRect.offsetMin = Vector2.zero;
            safeRect.offsetMax = Vector2.zero;
            safeObj.AddComponent<SafeAreaFitter>();

            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // ===== TOP BAR (Status + Quick ME:HZ / ME:SG Switcher) =====
            var topBar = new GameObject("TopBanner", typeof(RectTransform), typeof(Image));
            topBar.transform.SetParent(safeObj.transform, false);
            var topImg = topBar.GetComponent<Image>();
            topImg.sprite = btnBg;
            topImg.color = new Color(1f, 1f, 1f, 0.94f);
            var topRect = topBar.GetComponent<RectTransform>();
            topRect.anchorMin = new Vector2(0.04f, 1f);
            topRect.anchorMax = new Vector2(0.96f, 1f);
            topRect.pivot = new Vector2(0.5f, 1f);
            topRect.anchoredPosition = new Vector2(0f, -18f);
            topRect.sizeDelta = new Vector2(0f, 146f);

            ctrl.topStatusText = CreateText(topBar.transform, "StatusText", "HZ --  ·  SG --", uiFont, 34, new Color(1f, 0.95f, 0.88f));
            var stRect = ctrl.topStatusText.GetComponent<RectTransform>();
            stRect.anchorMin = new Vector2(0.03f, 0.46f);
            stRect.anchorMax = new Vector2(0.74f, 0.96f);
            stRect.offsetMin = Vector2.zero;
            stRect.offsetMax = Vector2.zero;
            ctrl.topStatusText.alignment = TextAnchor.MiddleLeft;

            ctrl.toastHintText = CreateText(topBar.transform, "HintText", "Tap rooms or send plane!", uiFont, 26, new Color(1f, 0.78f, 0.84f));
            var htRect = ctrl.toastHintText.GetComponent<RectTransform>();
            htRect.anchorMin = new Vector2(0.03f, 0.06f);
            htRect.anchorMax = new Vector2(0.74f, 0.48f);
            htRect.offsetMin = Vector2.zero;
            htRect.offsetMax = Vector2.zero;
            ctrl.toastHintText.alignment = TextAnchor.MiddleLeft;

            // Role Switch Pill Button (top-right inside banner)
            var roleBtnObj = new GameObject("BtnRoleSwitch", typeof(RectTransform), typeof(Image), typeof(Button));
            roleBtnObj.transform.SetParent(topBar.transform, false);
            var roleBtnImg = roleBtnObj.GetComponent<Image>();
            roleBtnImg.sprite = btnBg;
            roleBtnImg.color = new Color(0.96f, 0.56f, 0.62f, 1f);
            var roleBtn = roleBtnObj.GetComponent<Button>();
            roleBtn.targetGraphic = roleBtnImg;
            var rbRect = roleBtnObj.GetComponent<RectTransform>();
            rbRect.anchorMin = new Vector2(0.76f, 0.16f);
            rbRect.anchorMax = new Vector2(0.97f, 0.84f);
            rbRect.offsetMin = Vector2.zero;
            rbRect.offsetMax = Vector2.zero;
            ctrl.roleSwitchLabel = CreateText(roleBtnObj.transform, "Label", "ME:HZ", uiFont, 30, Color.white);
            ctrl.roleSwitchLabel.fontStyle = FontStyle.Bold;
            StretchFull(ctrl.roleSwitchLabel.GetComponent<RectTransform>());
            UnityEventTools.AddVoidPersistentListener(roleBtn.onClick, ctrl.ToggleDeviceRole);

            // ===== BOTTOM 4-ICON PIXEL DOCK =====
            var dock = new GameObject("PixelDock", typeof(RectTransform));
            dock.transform.SetParent(safeObj.transform, false);
            var dockRect = dock.GetComponent<RectTransform>();
            dockRect.anchorMin = new Vector2(0.04f, 0f);
            dockRect.anchorMax = new Vector2(0.96f, 0f);
            dockRect.pivot = new Vector2(0.5f, 0f);
            dockRect.anchoredPosition = new Vector2(0f, 22f);
            dockRect.sizeDelta = new Vector2(0f, 170f);

            var layout = dock.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 20f;
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            Button bMerge = CreatePixelIconButton(dock.transform, "BtnMerge", btnBg, icoHeart, "Merge", uiFont, out _);
            UnityEventTools.AddVoidPersistentListener(bMerge.onClick, ctrl.ToggleMergeRooms);

            Button bPlane = CreatePixelIconButton(dock.transform, "BtnPlane", btnBg, icoPlane, "To SG", uiFont, out Text planeLbl);
            ctrl.planeButtonLabel = planeLbl;
            UnityEventTools.AddVoidPersistentListener(bPlane.onClick, ctrl.LaunchPaperPlane);

            Button bLamp = CreatePixelIconButton(dock.transform, "BtnLamp", btnBg, icoLamp, "HZ Lamp", uiFont, out Text lampLbl);
            ctrl.lampButtonLabel = lampLbl;
            UnityEventTools.AddVoidPersistentListener(bLamp.onClick, ctrl.ToggleMyLamp);

            Button bNote = CreatePixelIconButton(dock.transform, "BtnNote", btnBg, icoNote, "Note", uiFont, out _);
            UnityEventTools.AddVoidPersistentListener(bNote.onClick, ctrl.OpenNoteInput);

            // ===== FIRST-LAUNCH COZY DEVICE IDENTITY PICKER MODAL =====
            var pickerOverlay = new GameObject("RolePickerOverlay", typeof(RectTransform), typeof(Image));
            pickerOverlay.transform.SetParent(safeObj.transform, false);
            StretchFull(pickerOverlay.GetComponent<RectTransform>());
            pickerOverlay.GetComponent<Image>().color = new Color(0.08f, 0.06f, 0.15f, 0.84f);

            var card = new GameObject("PickerCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(pickerOverlay.transform, false);
            var cardImg = card.GetComponent<Image>();
            cardImg.sprite = btnBg;
            cardImg.color = new Color(1f, 1f, 1f, 0.98f);
            var cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.08f, 0.30f);
            cardRect.anchorMax = new Vector2(0.92f, 0.70f);
            cardRect.offsetMin = Vector2.zero;
            cardRect.offsetMax = Vector2.zero;

            var title = CreateText(card.transform, "Title", "Who holds this phone?", uiFont, 46, new Color(1f, 0.92f, 0.80f));
            title.fontStyle = FontStyle.Bold;
            var tRect = title.GetComponent<RectTransform>();
            tRect.anchorMin = new Vector2(0.05f, 0.78f);
            tRect.anchorMax = new Vector2(0.95f, 0.94f);
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;

            var sub = CreateText(card.transform, "Subtitle", "Plane & Lamp actions follow your side!", uiFont, 28, new Color(0.84f, 0.84f, 0.94f));
            var sRect = sub.GetComponent<RectTransform>();
            sRect.anchorMin = new Vector2(0.05f, 0.67f);
            sRect.anchorMax = new Vector2(0.95f, 0.78f);
            sRect.offsetMin = Vector2.zero;
            sRect.offsetMax = Vector2.zero;

            // Left choice: Hangzhou
            Button pickHz = CreateRoleChoiceButton(card.transform, "PickHZ", btnBg, hzAvatarSpr, "Hangzhou", new Color(0.95f, 0.56f, 0.56f), uiFont);
            var hzR = pickHz.GetComponent<RectTransform>();
            hzR.anchorMin = new Vector2(0.07f, 0.12f);
            hzR.anchorMax = new Vector2(0.47f, 0.62f);
            hzR.offsetMin = Vector2.zero;
            hzR.offsetMax = Vector2.zero;
            UnityEventTools.AddVoidPersistentListener(pickHz.onClick, ctrl.SelectRoleHangzhou);

            // Right choice: Singapore
            Button pickSg = CreateRoleChoiceButton(card.transform, "PickSG", btnBg, sgAvatarSpr, "Singapore", new Color(0.42f, 0.76f, 0.86f), uiFont);
            var sgR = pickSg.GetComponent<RectTransform>();
            sgR.anchorMin = new Vector2(0.53f, 0.12f);
            sgR.anchorMax = new Vector2(0.93f, 0.62f);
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

            labelText = CreateText(obj.transform, "Label", caption, font, 25, new Color(1f, 0.95f, 0.90f));
            labelText.fontStyle = FontStyle.Bold;
            var lr = labelText.GetComponent<RectTransform>();
            lr.anchorMin = new Vector2(0f, 0.04f);
            lr.anchorMax = new Vector2(1f, 0.36f);
            lr.offsetMin = Vector2.zero;
            lr.offsetMax = Vector2.zero;

            return btn;
        }

        private static Button CreateRoleChoiceButton(Transform parent, string name, Sprite bgSpr, Sprite avatarSpr, string title, Color tint, Font font)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            var img = obj.GetComponent<Image>();
            img.sprite = bgSpr;
            img.color = tint;
            var btn = obj.GetComponent<Button>();
            btn.targetGraphic = img;

            var avObj = new GameObject("Avatar", typeof(RectTransform), typeof(Image));
            avObj.transform.SetParent(obj.transform, false);
            var avImg = avObj.GetComponent<Image>();
            avImg.sprite = avatarSpr;
            avImg.preserveAspect = true;
            var ar = avObj.GetComponent<RectTransform>();
            ar.anchorMin = new Vector2(0.15f, 0.32f);
            ar.anchorMax = new Vector2(0.85f, 0.90f);
            ar.offsetMin = Vector2.zero;
            ar.offsetMax = Vector2.zero;

            var lbl = CreateText(obj.transform, "Label", title, font, 34, Color.white);
            lbl.fontStyle = FontStyle.Bold;
            var lr = lbl.GetComponent<RectTransform>();
            lr.anchorMin = new Vector2(0.05f, 0.06f);
            lr.anchorMax = new Vector2(0.95f, 0.32f);
            lr.offsetMin = Vector2.zero;
            lr.offsetMax = Vector2.zero;

            return btn;
        }
    }
}
