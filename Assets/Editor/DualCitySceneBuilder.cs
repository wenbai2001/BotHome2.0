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
        private const string MaterialsDir = "Assets/Materials";

        [MenuItem("DualCity/1. Rebuild Shell Scene & Settings")]
        public static void RebuildAll()
        {
            ConfigureProjectSettings();
            BuildShellScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[DualCity] Shell scene and iPhone PWA settings rebuilt successfully.");
        }

        [MenuItem("DualCity/2. Build iPhone WebGL")]
        public static void BuildWebGL()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                Debug.LogError(
                    "[DualCity] Web Build Support (WebGL) module is not installed for Unity 6000.3.5f2. " +
                    "Please install the 'Web Build Support' module in Unity Hub or via UnitySetup-WebGL-Support-for-Editor-6000.3.5f2.exe first."
                );
                return;
            }

            ConfigureProjectSettings();
            if (!File.Exists(ScenePath))
            {
                BuildShellScene();
            }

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

            string headersSrc = Path.Combine(Application.dataPath, "WebGLTemplates", "iPhonePWA", "_headers");
            string headersDst = Path.Combine(outputDir, "_headers");
            if (File.Exists(headersSrc))
            {
                File.Copy(headersSrc, headersDst, true);
            }

            Debug.Log($"[DualCity] WebGL iPhone PWA build succeeded -> {outputDir}");
        }

        // Dedicated entry point for GitHub Actions (game-ci/unity-builder)
        public static void BuildWebGLForCI()
        {
            try
            {
                ConfigureProjectSettings();
                if (!File.Exists(ScenePath))
                {
                    BuildShellScene();
                }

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

                Debug.Log($"[DualCity CI] Starting WebGL build -> {outputDir}");
                var report = BuildPipeline.BuildPlayer(options);
                if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                {
                    Debug.LogError($"[DualCity CI] WebGL build failed: {report.summary.result}");
                    EditorApplication.Exit(1);
                    return;
                }

                string headersSrc = Path.Combine(Application.dataPath, "WebGLTemplates", "iPhonePWA", "_headers");
                string headersDst = Path.Combine(outputDir, "_headers");
                if (File.Exists(headersSrc))
                {
                    File.Copy(headersSrc, headersDst, true);
                }

                Debug.Log($"[DualCity CI] WebGL build succeeded ({report.summary.totalSize} bytes) -> {outputDir}");
                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }

        private static string GetCommandLineArg(string argName)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], argName, StringComparison.OrdinalIgnoreCase))
                {
                    return args[i + 1];
                }
            }
            return null;
        }

        [MenuItem("DualCity/3. Build Windows Quick Preview")]
        public static void BuildWindowsPreview()
        {
            ConfigureProjectSettings();
            if (!File.Exists(ScenePath))
            {
                BuildShellScene();
            }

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

        private static void ConfigureProjectSettings()
        {
            PlayerSettings.companyName = "DualCity";
            PlayerSettings.productName = "DualCityHome";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

            // iPhone Safari WebGL PWA optimized defaults
            PlayerSettings.WebGL.template = "PROJECT:iPhonePWA";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;

            // Assign lightweight Mobile URP asset if present
            var mobileRp = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            if (mobileRp != null)
            {
                QualitySettings.renderPipeline = mobileRp;
                GraphicsSettings.defaultRenderPipeline = mobileRp;
            }
        }

        private static void BuildShellScene()
        {
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Scenes"));
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Materials"));

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Materials
            Material matHzFloor = CreateMat("HZ_Floor", new Color(0.84f, 0.67f, 0.49f));
            Material matHzWall = CreateMat("HZ_Wall", new Color(0.96f, 0.90f, 0.81f));
            Material matHzBed = CreateMat("HZ_BedBlanket", new Color(0.93f, 0.56f, 0.52f));
            Material matHzWood = CreateMat("HZ_Wood", new Color(0.62f, 0.43f, 0.28f));
            Material matHzLamp = CreateMat("HZ_LampBulb", new Color(1.0f, 0.85f, 0.55f), new Color(1.2f, 0.95f, 0.55f));
            Material matHzWindow = CreateMat("HZ_WindowSky", new Color(1.0f, 0.78f, 0.52f), new Color(0.75f, 0.55f, 0.35f));
            Material matHzAvatar = CreateMat("HZ_Avatar", new Color(0.96f, 0.54f, 0.60f));
            Material matFridge = CreateMat("FridgeBody", new Color(0.93f, 0.95f, 0.96f));
            Material matNoteYellow = CreateMat("NoteYellow", new Color(1.0f, 0.92f, 0.45f));
            Material matNotePink = CreateMat("NotePink", new Color(1.0f, 0.68f, 0.78f));

            Material matSgFloor = CreateMat("SG_Floor", new Color(0.80f, 0.87f, 0.78f));
            Material matSgWall = CreateMat("SG_Wall", new Color(0.88f, 0.96f, 0.94f));
            Material matSgSofa = CreateMat("SG_Sofa", new Color(0.45f, 0.75f, 0.72f));
            Material matSgLeaf = CreateMat("SG_Leaf", new Color(0.28f, 0.72f, 0.46f));
            Material matSgPot = CreateMat("SG_Pot", new Color(0.82f, 0.50f, 0.36f));
            Material matSgLamp = CreateMat("SG_LampBulb", new Color(0.82f, 1.0f, 0.90f), new Color(0.70f, 1.1f, 0.92f));
            Material matSgWindow = CreateMat("SG_WindowSky", new Color(0.42f, 0.88f, 0.86f), new Color(0.30f, 0.68f, 0.70f));
            Material matSgAvatar = CreateMat("SG_Avatar", new Color(0.44f, 0.72f, 0.97f));
            Material matSkin = CreateMat("AvatarSkin", new Color(1.0f, 0.88f, 0.78f));
            Material matWhite = CreateMat("SoftWhite", new Color(0.97f, 0.97f, 0.99f));
            Material matCloud = CreateMat("CloudPuff", new Color(0.95f, 0.94f, 1.0f), new Color(0.18f, 0.16f, 0.25f));
            Material matPlane = CreateMat("PaperPlane", new Color(1.0f, 0.97f, 0.92f), new Color(0.65f, 0.45f, 0.55f));
            Material matGacha = CreateMat("GachaRed", new Color(0.95f, 0.42f, 0.46f));

            // Ambient lighting
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.58f, 0.75f);
            RenderSettings.ambientEquatorColor = new Color(0.45f, 0.42f, 0.52f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.22f, 0.30f);

            // Camera
            var camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            var cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.118f, 0.106f, 0.180f);
            cam.fieldOfView = 35f;
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 60f;
            camObj.transform.position = new Vector3(0f, 0.15f, -14.8f);
            camObj.transform.LookAt(Vector3.zero);
            camObj.AddComponent<AudioListener>();

            // Directional Light (soft stylized key light)
            var dirLightObj = new GameObject("Key Light");
            var dirLight = dirLightObj.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.intensity = 1.05f;
            dirLight.color = new Color(1.0f, 0.95f, 0.90f);
            dirLight.shadows = LightShadows.None; // Keep shadows off for 60fps iPhone WebGL
            dirLightObj.transform.rotation = Quaternion.Euler(42f, -32f, 0f);

            // Stage Root
            var stageRoot = new GameObject("DualCityStage").transform;
            stageRoot.rotation = Quaternion.Euler(18f, -26f, 0f);

            // ===== TOP DIORAMA: HANGZHOU ROOM =====
            var hzRoom = new GameObject("HangzhouRoom").transform;
            hzRoom.SetParent(stageRoot, false);
            hzRoom.localPosition = new Vector3(0f, 1.85f, 0f);

            AddBox(hzRoom, "Floor", new Vector3(0f, -0.09f, 0f), new Vector3(1.8f, 0.18f, 1.8f), matHzFloor);
            AddBox(hzRoom, "BackWall", new Vector3(0f, 0.62f, 0.85f), new Vector3(1.8f, 1.24f, 0.1f), matHzWall);
            AddBox(hzRoom, "LeftWall", new Vector3(-0.85f, 0.62f, 0f), new Vector3(0.1f, 1.24f, 1.8f), matHzWall);

            // Window
            AddBox(hzRoom, "WindowFrame", new Vector3(0.12f, 0.74f, 0.79f), new Vector3(0.76f, 0.56f, 0.05f), matHzWood);
            Renderer hzWinGlow = AddBox(hzRoom, "WindowGlow", new Vector3(0.12f, 0.74f, 0.775f), new Vector3(0.64f, 0.44f, 0.04f), matHzWindow);

            // Cozy Bed
            AddBox(hzRoom, "BedBase", new Vector3(-0.42f, 0.12f, 0.30f), new Vector3(0.68f, 0.24f, 0.92f), matHzWood);
            AddBox(hzRoom, "Blanket", new Vector3(-0.42f, 0.24f, 0.18f), new Vector3(0.64f, 0.12f, 0.66f), matHzBed);
            AddBox(hzRoom, "Pillow", new Vector3(-0.42f, 0.27f, 0.60f), new Vector3(0.46f, 0.10f, 0.22f), matWhite);

            // Desk & Interactive Warm Lamp
            AddBox(hzRoom, "Desk", new Vector3(0.45f, 0.20f, 0.52f), new Vector3(0.66f, 0.40f, 0.42f), matHzWood);
            AddCylinder(hzRoom, "HZ_LampStand", new Vector3(0.62f, 0.48f, 0.56f), new Vector3(0.06f, 0.10f, 0.06f), matHzWood);
            Renderer hzLampBulb = AddSphere(hzRoom, "HZ_LampBulb", new Vector3(0.62f, 0.62f, 0.56f), Vector3.one * 0.22f, matHzLamp, true);
            Light hzLampLight = AddPointLight(hzRoom, "HZ_LampLight", new Vector3(0.55f, 0.76f, 0.45f), new Color(1.0f, 0.80f, 0.52f), 3.2f, 3.6f);

            // Mini Fridge with Sticky Notes (tap to open note!)
            AddBox(hzRoom, "HZ_Fridge", new Vector3(-0.62f, 0.36f, -0.52f), new Vector3(0.36f, 0.72f, 0.36f), matFridge, true);
            AddBox(hzRoom, "Note1", new Vector3(-0.43f, 0.50f, -0.46f), new Vector3(0.02f, 0.12f, 0.12f), matNoteYellow);
            AddBox(hzRoom, "Note2", new Vector3(-0.43f, 0.34f, -0.56f), new Vector3(0.02f, 0.11f, 0.11f), matNotePink);

            // Hangzhou Avatar
            Transform hzAvatar = CreateCuteAvatar(hzRoom, "HZ_Avatar", new Vector3(0.18f, 0f, -0.22f), matHzAvatar, matSkin);

            // ===== BOTTOM DIORAMA: SINGAPORE ROOM =====
            var sgRoom = new GameObject("SingaporeRoom").transform;
            sgRoom.SetParent(stageRoot, false);
            sgRoom.localPosition = new Vector3(0f, -1.85f, 0f);

            AddBox(sgRoom, "Floor", new Vector3(0f, -0.09f, 0f), new Vector3(1.8f, 0.18f, 1.8f), matSgFloor);
            AddBox(sgRoom, "BackWall", new Vector3(0f, 0.62f, 0.85f), new Vector3(1.8f, 1.24f, 0.1f), matSgWall);
            AddBox(sgRoom, "RightWall", new Vector3(0.85f, 0.62f, 0f), new Vector3(0.1f, 1.24f, 1.8f), matSgWall);

            // Tropical Window
            AddBox(sgRoom, "WindowFrame", new Vector3(-0.12f, 0.74f, 0.79f), new Vector3(0.82f, 0.58f, 0.05f), matWhite);
            Renderer sgWinGlow = AddBox(sgRoom, "WindowGlow", new Vector3(-0.12f, 0.74f, 0.775f), new Vector3(0.70f, 0.46f, 0.04f), matSgWindow);

            // Cozy Sofa
            AddBox(sgRoom, "SofaSeat", new Vector3(0.28f, 0.16f, 0.44f), new Vector3(0.82f, 0.24f, 0.46f), matSgSofa);
            AddBox(sgRoom, "SofaBack", new Vector3(0.28f, 0.36f, 0.62f), new Vector3(0.82f, 0.34f, 0.14f), matSgSofa);
            AddBox(sgRoom, "Cushion", new Vector3(0.46f, 0.32f, 0.46f), new Vector3(0.20f, 0.18f, 0.12f), matNotePink);

            // Potted Tropical Plant
            AddCylinder(sgRoom, "PlantPot", new Vector3(0.58f, 0.14f, -0.48f), new Vector3(0.24f, 0.14f, 0.24f), matSgPot);
            AddSphere(sgRoom, "PlantLeaf1", new Vector3(0.58f, 0.38f, -0.48f), new Vector3(0.32f, 0.24f, 0.32f), matSgLeaf);
            AddSphere(sgRoom, "PlantLeaf2", new Vector3(0.48f, 0.46f, -0.42f), new Vector3(0.24f, 0.18f, 0.24f), matSgLeaf);

            // Mini Gacha Machine
            AddBox(sgRoom, "GachaBase", new Vector3(-0.56f, 0.18f, 0.50f), new Vector3(0.32f, 0.36f, 0.32f), matGacha);
            AddSphere(sgRoom, "GachaGlobe", new Vector3(-0.56f, 0.48f, 0.50f), Vector3.one * 0.28f, matWhite);

            // Interactive Floor Lamp
            AddCylinder(sgRoom, "SG_LampPole", new Vector3(-0.62f, 0.36f, -0.45f), new Vector3(0.05f, 0.36f, 0.05f), matWhite);
            Renderer sgLampBulb = AddSphere(sgRoom, "SG_LampBulb", new Vector3(-0.62f, 0.72f, -0.45f), Vector3.one * 0.22f, matSgLamp, true);
            Light sgLampLight = AddPointLight(sgRoom, "SG_LampLight", new Vector3(-0.52f, 0.80f, -0.35f), new Color(0.75f, 1.0f, 0.90f), 3.0f, 3.6f);

            // Singapore Avatar
            Transform sgAvatar = CreateCuteAvatar(sgRoom, "SG_Avatar", new Vector3(-0.14f, 0f, -0.18f), matSgAvatar, matSkin);

            // ===== FLOATING CLOUDS DIVIDER =====
            var cloudGroup = new GameObject("CloudsDivider").transform;
            cloudGroup.SetParent(stageRoot, false);
            cloudGroup.localPosition = new Vector3(0f, 0.05f, -0.25f);
            AddSphere(cloudGroup, "Cloud1", new Vector3(-0.65f, 0.04f, 0f), new Vector3(0.55f, 0.28f, 0.34f), matCloud);
            AddSphere(cloudGroup, "Cloud2", new Vector3(-0.32f, 0.10f, 0.05f), new Vector3(0.45f, 0.26f, 0.30f), matCloud);
            AddSphere(cloudGroup, "Cloud3", new Vector3(0.50f, -0.05f, -0.04f), new Vector3(0.52f, 0.26f, 0.32f), matCloud);
            AddSphere(cloudGroup, "Cloud4", new Vector3(0.80f, 0.01f, 0.02f), new Vector3(0.36f, 0.22f, 0.26f), matCloud);

            // ===== PAPER PLANE =====
            var paperPlane = new GameObject("PaperPlane").transform;
            var leftWing = AddBox(paperPlane, "LeftWing", new Vector3(-0.08f, 0f, 0f), new Vector3(0.20f, 0.025f, 0.42f), matPlane);
            leftWing.transform.localRotation = Quaternion.Euler(0f, 14f, 14f);
            var rightWing = AddBox(paperPlane, "RightWing", new Vector3(0.08f, 0f, 0f), new Vector3(0.20f, 0.025f, 0.42f), matPlane);
            rightWing.transform.localRotation = Quaternion.Euler(0f, -14f, -14f);
            paperPlane.gameObject.SetActive(false);

            // ===== MANAGER & WEATHER =====
            var managerObj = new GameObject("DualCityManager");
            var weather = managerObj.AddComponent<DualCityWeatherService>();
            var controller = managerObj.AddComponent<DualCityController>();
            controller.stageRoot = stageRoot;
            controller.hangzhouRoom = hzRoom;
            controller.singaporeRoom = sgRoom;
            controller.cloudGroup = cloudGroup;
            controller.hangzhouAvatar = hzAvatar;
            controller.singaporeAvatar = sgAvatar;
            controller.hangzhouLampLight = hzLampLight;
            controller.singaporeLampLight = sgLampLight;
            controller.hangzhouLampBulb = hzLampBulb;
            controller.singaporeLampBulb = sgLampBulb;
            controller.hangzhouWindowGlow = hzWinGlow;
            controller.singaporeWindowGlow = sgWinGlow;
            controller.paperPlane = paperPlane;
            controller.weatherService = weather;

            // ===== SAFE-AREA UGUI HUD =====
            BuildHud(controller);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static void BuildHud(DualCityController controller)
        {
            var eventSystemObj = new GameObject("EventSystem");
            eventSystemObj.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            eventSystemObj.AddComponent<InputSystemUIInputModule>();
#else
            eventSystemObj.AddComponent<StandaloneInputModule>();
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

            // Safe area container
            var safeObj = new GameObject("SafeAreaRoot", typeof(RectTransform));
            safeObj.transform.SetParent(canvasObj.transform, false);
            var safeRect = safeObj.GetComponent<RectTransform>();
            safeRect.anchorMin = Vector2.zero;
            safeRect.anchorMax = Vector2.one;
            safeRect.offsetMin = Vector2.zero;
            safeRect.offsetMax = Vector2.zero;
            safeObj.AddComponent<SafeAreaFitter>();

            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Top Pill
            var topBar = CreatePanel(safeObj.transform, "TopPill", new Color(0.12f, 0.11f, 0.20f, 0.72f));
            var topRect = topBar.GetComponent<RectTransform>();
            topRect.anchorMin = new Vector2(0.06f, 1f);
            topRect.anchorMax = new Vector2(0.94f, 1f);
            topRect.pivot = new Vector2(0.5f, 1f);
            topRect.anchoredPosition = new Vector2(0f, -24f);
            topRect.sizeDelta = new Vector2(0f, 132f);

            controller.topStatusText = CreateText(topBar.transform, "StatusText", "HZ --  ·  3,520 km  ·  SG --", uiFont, 36, new Color(1f, 0.95f, 0.90f));
            var statusRect = controller.topStatusText.GetComponent<RectTransform>();
            statusRect.anchorMin = new Vector2(0f, 0.42f);
            statusRect.anchorMax = new Vector2(1f, 1f);
            statusRect.offsetMin = new Vector2(20f, 0f);
            statusRect.offsetMax = new Vector2(-20f, -8f);

            controller.fpsText = CreateText(topBar.transform, "FpsText", "FPS 60", uiFont, 26, new Color(0.76f, 0.80f, 0.92f, 0.85f));
            var fpsRect = controller.fpsText.GetComponent<RectTransform>();
            fpsRect.anchorMin = new Vector2(0f, 0f);
            fpsRect.anchorMax = new Vector2(1f, 0.45f);
            fpsRect.offsetMin = new Vector2(20f, 8f);
            fpsRect.offsetMax = new Vector2(-20f, 0f);

            // Bottom Dock (4 cozy buttons)
            var dock = CreatePanel(safeObj.transform, "BottomDock", new Color(0.12f, 0.11f, 0.20f, 0.78f));
            var dockRect = dock.GetComponent<RectTransform>();
            dockRect.anchorMin = new Vector2(0.05f, 0f);
            dockRect.anchorMax = new Vector2(0.95f, 0f);
            dockRect.pivot = new Vector2(0.5f, 0f);
            dockRect.anchoredPosition = new Vector2(0f, 34f);
            dockRect.sizeDelta = new Vector2(0f, 152f);

            var layout = dock.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(22, 22, 22, 22);
            layout.spacing = 18f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            Button mergeBtn = CreateButton(dock.transform, "BtnMerge", "Merge", uiFont, new Color(0.95f, 0.48f, 0.58f), out Text mergeLabel);
            controller.mergeButtonLabel = mergeLabel;
            UnityEventTools.AddVoidPersistentListener(mergeBtn.onClick, controller.ToggleMergeRooms);

            Button planeBtn = CreateButton(dock.transform, "BtnPlane", "Plane", uiFont, new Color(0.42f, 0.72f, 0.94f), out _);
            UnityEventTools.AddVoidPersistentListener(planeBtn.onClick, controller.LaunchPaperPlane);

            Button lampBtn = CreateButton(dock.transform, "BtnLamp", "Lamp", uiFont, new Color(0.94f, 0.72f, 0.36f), out _);
            UnityEventTools.AddVoidPersistentListener(lampBtn.onClick, controller.ToggleBothLamps);

            Button noteBtn = CreateButton(dock.transform, "BtnNote", "Note", uiFont, new Color(0.38f, 0.78f, 0.65f), out _);
            UnityEventTools.AddVoidPersistentListener(noteBtn.onClick, controller.OpenNoteInput);
        }

        private static Transform CreateCuteAvatar(Transform parent, string name, Vector3 localPos, Material outfitMat, Material skinMat)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.localPosition = localPos;

            var col = root.gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.36f, 0f);
            col.radius = 0.24f;
            col.height = 0.76f;

            AddCapsule(root, "Body", new Vector3(0f, 0.26f, 0f), new Vector3(0.28f, 0.22f, 0.28f), outfitMat);
            AddSphere(root, "Head", new Vector3(0f, 0.56f, 0f), Vector3.one * 0.28f, skinMat);
            return root;
        }

        private static GameObject CreatePanel(Transform parent, string name, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            obj.GetComponent<Image>().color = color;
            return obj;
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

        private static Button CreateButton(Transform parent, string name, string label, Font font, Color bgColor, out Text labelText)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            var img = obj.GetComponent<Image>();
            img.color = bgColor;
            var btn = obj.GetComponent<Button>();
            btn.targetGraphic = img;

            labelText = CreateText(obj.transform, "Label", label, font, 34, Color.white);
            labelText.fontStyle = FontStyle.Bold;
            var r = labelText.GetComponent<RectTransform>();
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
            return btn;
        }

        private static Material CreateMat(string name, Color baseColor, Color? emission = null)
        {
            string path = $"{MaterialsDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            else mat.color = baseColor;

            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.25f);

            if (emission.HasValue && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Renderer AddBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, bool keepCollider = false)
        {
            return AddPrimitive(PrimitiveType.Cube, parent, name, pos, scale, mat, keepCollider);
        }

        private static Renderer AddSphere(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, bool keepCollider = false)
        {
            return AddPrimitive(PrimitiveType.Sphere, parent, name, pos, scale, mat, keepCollider);
        }

        private static Renderer AddCylinder(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, bool keepCollider = false)
        {
            return AddPrimitive(PrimitiveType.Cylinder, parent, name, pos, scale, mat, keepCollider);
        }

        private static Renderer AddCapsule(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, bool keepCollider = false)
        {
            return AddPrimitive(PrimitiveType.Capsule, parent, name, pos, scale, mat, keepCollider);
        }

        private static Renderer AddPrimitive(PrimitiveType type, Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, bool keepCollider)
        {
            var obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = pos;
            obj.transform.localScale = scale;
            var r = obj.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (!keepCollider)
            {
                var col = obj.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.DestroyImmediate(col);
            }
            return r;
        }

        private static Light AddPointLight(Transform parent, string name, Vector3 pos, Color color, float intensity, float range)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = pos;
            var l = obj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            return l;
        }
    }
}
