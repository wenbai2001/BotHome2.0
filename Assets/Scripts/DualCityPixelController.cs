using System;
using System.Globalization;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DualCity
{
    public enum CityRole { Hangzhou = 0, Singapore = 1 }

    public enum HzScene { Home = 0, Office = 1, Outdoor = 2 }
    public enum HzState { Idle = 0, Bed = 1, PC = 2, Work = 3, Gym = 4, Sleep = 5 }

    public enum SgScene { Home = 0, School = 1, Outdoor = 2 }
    public enum SgState { Idle = 0, Bed = 1, Work = 2, Park = 3, Street = 4, Sleep = 5 }

    public enum CharPoseFrame { Base = 0, Throw = 1, Happy = 2 }

    [Serializable]
    public struct SceneIllustrationPreset
    {
        public bool isOutdoor;
        public bool isSleep;
        public Sprite skySprite;
        public Sprite artSprite;
        public Sprite throwSprite;
        public Sprite happySprite;
        public Sprite blinkSprite;
        public Vector2 blinkNormPos;
        public Vector2 charNormPos;
        public Vector2 bubbleNormPos;
        public Rect windowNormRect;
        public Vector2 glowNormPos;
        public float glowScale;
        public Color glowColor;
        public bool hasSteam;
        public Vector2 steamNormPos;
        public Vector2 zzzNormPos;
    }

    [Serializable]
    internal class RemoteSyncPayload
    {
        public string partnerRole;
        public int partnerScene = -1;
        public int partnerState = -1;
        public string triggerPlaneFrom;
        public string triggerPokeFrom;
        public string noteText;
        public int planeCount = -1;
        public int pokeCount = -1;
    }

    public class DualCityPixelController : MonoBehaviour
    {
        private const string PrefKeyRole = "DualCity_DeviceRole";
        private const string PrefKeyHzScene = "DualCity_HzScene";
        private const string PrefKeyHzState = "DualCity_HzState";
        private const string PrefKeySgScene = "DualCity_SgScene";
        private const string PrefKeySgState = "DualCity_SgState";
        private const string PrefKeyLast1314Date = "DualCity_Last1314Date";
        private const string PrefKeyStatsDate = "BotHome_StatsDate";
        private const string PrefKeyStatsPlanes = "BotHome_StatsPlanes";
        private const string PrefKeyStatsPokes = "BotHome_StatsPokes";

        public const float CardWorldW = 360f / 26f;
        public const float CardWorldH = 270f / 26f;

        // Seamlessly joined dual-city framing
        public const float HzRoomY = 5.0423f;
        public const float SgRoomY = -5.3423f;

        // Non-overlapping physical depth sorting orders (ZERO SpriteMask!)
        public const int HzSkyOrder = 0;
        public const int HzExteriorAmbientOrder = 1;
        public const int HzRainIndoorOrder = 2;
        public const int HzRoomOrder = 10;
        public const int HzBlinkOrder = 11;
        public const int HzInteriorFxOrder = 12;
        public const int HzRainOutdoorOrder = 13;

        public const int SgSkyOrder = 14;
        public const int SgExteriorAmbientOrder = 15;
        public const int SgRainIndoorOrder = 16;
        public const int SgRoomOrder = 18;
        public const int SgBlinkOrder = 19;
        public const int SgInteriorFxOrder = 20;
        public const int SgRainOutdoorOrder = 21;

        [Header("Card Containers & Safe Area")]
        public Transform hangzhouRoom;
        public Transform singaporeRoom;
        public Transform seamHeart;
        public SafeAreaFitter safeAreaFitter;

        [Header("Hangzhou True Multi-Layer Renderers & Presets")]
        public SpriteRenderer hzSkyRenderer;
        public SpriteRenderer hzRoomRenderer;
        public SpriteRenderer hzBlinkRenderer;
        public SpriteRenderer hzGlowRenderer;
        public Transform hzWindowClouds;
        public Transform hzSteamGroup;
        public Transform hzMotesGroup;
        public Transform hzZzzGroup;
        public SceneIllustrationPreset hzHomeIdle;
        public SceneIllustrationPreset hzHomeBed;
        public SceneIllustrationPreset hzHomePc;
        public SceneIllustrationPreset hzHomeSleep;
        public SceneIllustrationPreset hzOfficeWork;
        public SceneIllustrationPreset hzOfficeGym;
        public SceneIllustrationPreset hzOutdoor;

        [Header("Singapore True Multi-Layer Renderers & Presets")]
        public SpriteRenderer sgSkyRenderer;
        public SpriteRenderer sgRoomRenderer;
        public SpriteRenderer sgBlinkRenderer;
        public SpriteRenderer sgGlowRenderer;
        public Transform sgWindowClouds;
        public Transform sgSteamGroup;
        public Transform sgMotesGroup;
        public Transform sgZzzGroup;
        public SceneIllustrationPreset sgHomeIdle;
        public SceneIllustrationPreset sgHomeBed;
        public SceneIllustrationPreset sgHomeSleep;
        public SceneIllustrationPreset sgSchoolWork;
        public SceneIllustrationPreset sgOutdoorPark;
        public SceneIllustrationPreset sgOutdoorStreet;

        [Header("Interactive Character Anchors & Bubbles")]
        public Transform hzCharAnchor;
        public GameObject hzHeartBubble;
        public Transform sgCharAnchor;
        public GameObject sgHeartBubble;

        [Header("Room Ownership Badges")]
        public SpriteRenderer hzRoleBadge;
        public SpriteRenderer sgRoleBadge;
        public Sprite badgeMeSprite;
        public Sprite badgeTaSprite;

        [Header("True Depth-Occluded Weather")]
        public GameObject hzRainGroup;
        public GameObject sgRainGroup;
        public DualCityWeatherService weatherService;
        [Tooltip("Tick in Inspector during Play Mode to preview window-behind-wall rain")]
        public bool forceRainPreview;

        [Header("Effects & Flying Plane")]
        public Transform paperPlane;
        public Sprite heartParticleSprite;
        public Sprite goldHeartParticleSprite;
        public Sprite whooshFxSprite;
        public Sprite sparkleFxSprite;
        public Sprite musicNoteFxSprite;

        [Header("HUD & Panels")]
        public Text topStatusText;
        public Text toastHintText;
        public Text roleSwitchLabel;
        public Text planeButtonLabel;
        public GameObject rolePickerPanel;

        [Header("Scene & State Switcher Panel")]
        public GameObject scenePanel;
        public Text scenePanelTitle;
        public Button[] sceneChoiceButtons = new Button[3];
        public Text[] sceneChoiceLabels = new Text[3];
        public Button[] stateChoiceButtons = new Button[4];
        public Text[] stateChoiceLabels = new Text[4];
        public Text stateHintText;

        private Camera _cam;
        private CityRole _myRole = CityRole.Hangzhou;
        private HzScene _hzScene = HzScene.Home;
        private HzState _hzState = HzState.Idle;
        private SgScene _sgScene = SgScene.Home;
        private SgState _sgState = SgState.Idle;

        private SceneIllustrationPreset _activeHzPreset;
        private SceneIllustrationPreset _activeSgPreset;

        // Safe-area ratios reported from iPhone PWA CSS env(safe-area-inset-top/bottom)
        private float _webTopInsetRatio;
        private float _webBottomInsetRatio;

        // Daily UTC+8 interaction counters (synced with Cloudflare KV!)
        private string _statsDate = "";
        private int _dailyPlaneCount;
        private int _dailyPokeCount;

        // Action Timelines
        private CharPoseFrame _hzPoseFrame = CharPoseFrame.Base;
        private float _hzPoseTimer;
        private CharPoseFrame _hzNextPoseFrame = CharPoseFrame.Base;
        private float _hzNextPoseDur;

        private CharPoseFrame _sgPoseFrame = CharPoseFrame.Base;
        private float _sgPoseTimer;
        private CharPoseFrame _sgNextPoseFrame = CharPoseFrame.Base;
        private float _sgNextPoseDur;

        // Organic Eye Blinks (disabled automatically during Sleep!)
        private float _hzBlinkWait = 2.6f;
        private float _hzBlinkOpenTimer;
        private bool _hzDoubleBlinkPending;
        private float _sgBlinkWait = 3.9f;
        private float _sgBlinkOpenTimer;
        private bool _sgDoubleBlinkPending;

        private float _hzBubbleTimer;
        private float _sgBubbleTimer;
        private Vector3 _hzBubbleBasePos;
        private Vector3 _sgBubbleBasePos;

        // 3-Stage Paper Plane Choreography
        private bool _planeWindup;
        private float _planeWindupTimer;
        private bool _planeFlying;
        private float _planeT;
        private float _planeTrailTimer;
        private int _planeTrailStep;
        private bool _planeHzToSg = true;
        private bool _planeSeamBoosted;

        // Seam Heart flare & 13:14 Golden Heartbeat Celebration
        private float _seamBoostTimer;
        private float _celebration1314Timer;
        private float _celebrationSpawnAcc;
        private float _clockCheckTimer;

        private bool _pokeHeartFlying;
        private float _pokeT;
        private bool _pokeHzToSg = true;
        private GameObject _pokeHeartObj;

        private float _toastTimer;
        private string _latestNote = "想你啦!";
        private CityWeather _hzWeather;
        private CityWeather _sgWeather;

        // Warm Cozy Cream / Coral / Sage button tint palette
        private static readonly Color ColBtnActiveHz = new Color(0.90f, 0.49f, 0.40f, 1f);
        private static readonly Color ColBtnActiveSg = new Color(0.37f, 0.66f, 0.58f, 1f);
        private static readonly Color ColBtnIdle = new Color(0.89f, 0.82f, 0.74f, 1f);
        private static readonly Color ColTextOnActive = new Color(1.00f, 0.98f, 0.95f, 1f);
        private static readonly Color ColTextOnIdle = new Color(0.32f, 0.22f, 0.17f, 1f);

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void DualCity_OpenNoteInput(string gameObjectName, string methodName, string initialText, string titleText);

        [DllImport("__Internal")]
        private static extern void DualCity_ShowToast(string text);

        [DllImport("__Internal")]
        private static extern int DualCity_GetUrlRoleCode();

        [DllImport("__Internal")]
        private static extern void DualCity_OpenFeatureModal(string modalName, int roleCode);

        [DllImport("__Internal")]
        private static extern void DualCity_PublishSyncEvent(string jsonPayload);

        [DllImport("__Internal")]
        private static extern void DualCity_TriggerWeb1314Banner(string subtitle);
#endif

        private void Start()
        {
#if !UNITY_WEBGL
            Application.targetFrameRate = 60;
#endif
            _cam = Camera.main;

            if (hangzhouRoom != null) hangzhouRoom.localPosition = new Vector3(0f, HzRoomY, 0f);
            if (singaporeRoom != null) singaporeRoom.localPosition = new Vector3(0f, SgRoomY, 0f);

            if (paperPlane != null) paperPlane.gameObject.SetActive(false);
            if (hzRainGroup != null) hzRainGroup.SetActive(false);
            if (sgRainGroup != null) sgRainGroup.SetActive(false);
            if (hzHeartBubble != null) hzHeartBubble.SetActive(false);
            if (sgHeartBubble != null) sgHeartBubble.SetActive(false);
            if (hzBlinkRenderer != null) hzBlinkRenderer.gameObject.SetActive(false);
            if (sgBlinkRenderer != null) sgBlinkRenderer.gameObject.SetActive(false);
            if (hzZzzGroup != null) hzZzzGroup.gameObject.SetActive(false);
            if (sgZzzGroup != null) sgZzzGroup.gameObject.SetActive(false);
            if (scenePanel != null) scenePanel.SetActive(false);

            LoadDailyStats();
            LoadSavedScenesAndStates();
            InitializeDeviceRole();
            ApplyHangzhouVisuals();
            ApplySingaporeVisuals();
            UpdateStatusBar();
            RefreshDefaultHintText();
            PublishSyncEvent(includeMyState: true);

            if (weatherService != null)
            {
                weatherService.OnWeatherUpdated += HandleWeatherUpdated;
            }
        }

        private void OnDestroy()
        {
            if (weatherService != null)
            {
                weatherService.OnWeatherUpdated -= HandleWeatherUpdated;
            }
        }

        public static Vector3 NormToCardLocal(Vector2 norm)
        {
            return new Vector3((norm.x - 0.5f) * CardWorldW, (0.5f - norm.y) * CardWorldH, 0f);
        }

        private static string GetUtc8TodayStr()
        {
            return DateTime.UtcNow.AddHours(8).ToString("yyyy-MM-dd");
        }

        private void LoadDailyStats()
        {
            string today = GetUtc8TodayStr();
            string savedDate = PlayerPrefs.GetString(PrefKeyStatsDate, "");
            if (savedDate == today)
            {
                _statsDate = today;
                _dailyPlaneCount = PlayerPrefs.GetInt(PrefKeyStatsPlanes, 0);
                _dailyPokeCount = PlayerPrefs.GetInt(PrefKeyStatsPokes, 0);
            }
            else
            {
                _statsDate = today;
                _dailyPlaneCount = 0;
                _dailyPokeCount = 0;
                SaveDailyStats();
            }
        }

        private void EnsureDailyStatsToday()
        {
            string today = GetUtc8TodayStr();
            if (_statsDate != today)
            {
                _statsDate = today;
                _dailyPlaneCount = 0;
                _dailyPokeCount = 0;
                SaveDailyStats();
            }
        }

        private void SaveDailyStats()
        {
            PlayerPrefs.SetString(PrefKeyStatsDate, _statsDate);
            PlayerPrefs.SetInt(PrefKeyStatsPlanes, _dailyPlaneCount);
            PlayerPrefs.SetInt(PrefKeyStatsPokes, _dailyPokeCount);
            PlayerPrefs.Save();
        }

        private void IncrementDailyPlane()
        {
            EnsureDailyStatsToday();
            _dailyPlaneCount++;
            SaveDailyStats();
        }

        private void IncrementDailyPoke()
        {
            EnsureDailyStatsToday();
            _dailyPokeCount++;
            SaveDailyStats();
        }

        private void RefreshDefaultHintText()
        {
            if (toastHintText == null) return;
            EnsureDailyStatsToday();
            toastHintText.text = $"今日 纸飞机 {_dailyPlaneCount}次 · 戳一戳 {_dailyPokeCount}次";
        }

        // Called from iPhone PWA index.html with real CSS env(safe-area-inset-top/bottom) ratios!
        public void ApplyWebSafeAreaInsets(string csv)
        {
            if (string.IsNullOrWhiteSpace(csv)) return;
            string[] parts = csv.Split(',');
            if (parts.Length >= 2 &&
                float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float topR) &&
                float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float botR))
            {
                _webTopInsetRatio = Mathf.Clamp(topR, 0f, 0.14f);
                _webBottomInsetRatio = Mathf.Clamp(botR, 0f, 0.10f);
                if (safeAreaFitter != null)
                {
                    safeAreaFitter.SetWebSafeAreaRatios(_webTopInsetRatio, _webBottomInsetRatio);
                }
            }
        }

        private void LoadSavedScenesAndStates()
        {
            _hzScene = (HzScene)Mathf.Clamp(PlayerPrefs.GetInt(PrefKeyHzScene, 0), 0, 2);
            _hzState = (HzState)Mathf.Clamp(PlayerPrefs.GetInt(PrefKeyHzState, 0), 0, 5);
            _sgScene = (SgScene)Mathf.Clamp(PlayerPrefs.GetInt(PrefKeySgScene, 0), 0, 2);
            _sgState = (SgState)Mathf.Clamp(PlayerPrefs.GetInt(PrefKeySgState, 0), 0, 5);
            SanitizeStates();
        }

        private void SaveScenesAndStates()
        {
            PlayerPrefs.SetInt(PrefKeyHzScene, (int)_hzScene);
            PlayerPrefs.SetInt(PrefKeyHzState, (int)_hzState);
            PlayerPrefs.SetInt(PrefKeySgScene, (int)_sgScene);
            PlayerPrefs.SetInt(PrefKeySgState, (int)_sgState);
            PlayerPrefs.Save();
        }

        private void SanitizeStates()
        {
            if (_hzScene == HzScene.Home && _hzState != HzState.Idle && _hzState != HzState.Bed && _hzState != HzState.PC && _hzState != HzState.Sleep)
                _hzState = HzState.Idle;
            if (_hzScene == HzScene.Office && _hzState != HzState.Work && _hzState != HzState.Gym)
                _hzState = HzState.Work;

            if (_sgScene == SgScene.Home && _sgState != SgState.Idle && _sgState != SgState.Bed && _sgState != SgState.Sleep)
                _sgState = SgState.Idle;
            if (_sgScene == SgScene.School)
                _sgState = SgState.Work;
            if (_sgScene == SgScene.Outdoor && _sgState != SgState.Park && _sgState != SgState.Street)
                _sgState = SgState.Park;
        }

        private void InitializeDeviceRole()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                int urlRoleCode = DualCity_GetUrlRoleCode();
                if (urlRoleCode == 1)
                {
                    ApplyRole(CityRole.Hangzhou, savePref: true, showGreeting: true);
                    if (rolePickerPanel != null) rolePickerPanel.SetActive(false);
                    return;
                }
                if (urlRoleCode == 2)
                {
                    ApplyRole(CityRole.Singapore, savePref: true, showGreeting: true);
                    if (rolePickerPanel != null) rolePickerPanel.SetActive(false);
                    return;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[BotHome] URL role read skipped: " + ex.Message);
            }
#endif
            if (PlayerPrefs.HasKey(PrefKeyRole))
            {
                CityRole saved = (CityRole)Mathf.Clamp(PlayerPrefs.GetInt(PrefKeyRole, 0), 0, 1);
                ApplyRole(saved, savePref: false, showGreeting: false);
                if (rolePickerPanel != null) rolePickerPanel.SetActive(false);
            }
            else
            {
                ApplyRole(CityRole.Hangzhou, savePref: false, showGreeting: false);
                if (rolePickerPanel != null) rolePickerPanel.SetActive(true);
            }
        }

        private SceneIllustrationPreset ResolveHzPreset()
        {
            if (_hzScene == HzScene.Home)
            {
                if (_hzState == HzState.Sleep) return hzHomeSleep;
                if (_hzState == HzState.Bed) return hzHomeBed;
                if (_hzState == HzState.PC) return hzHomePc;
                return hzHomeIdle;
            }
            if (_hzScene == HzScene.Office)
                return _hzState == HzState.Gym ? hzOfficeGym : hzOfficeWork;
            return hzOutdoor;
        }

        private SceneIllustrationPreset ResolveSgPreset()
        {
            if (_sgScene == SgScene.Home)
            {
                if (_sgState == SgState.Sleep) return sgHomeSleep;
                if (_sgState == SgState.Bed) return sgHomeBed;
                return sgHomeIdle;
            }
            if (_sgScene == SgScene.School)
                return sgSchoolWork;
            return _sgState == SgState.Street ? sgOutdoorStreet : sgOutdoorPark;
        }

        private static Sprite ResolveRoomSprite(SceneIllustrationPreset preset, CharPoseFrame frame)
        {
            if (!preset.isSleep)
            {
                if (frame == CharPoseFrame.Throw && preset.throwSprite != null) return preset.throwSprite;
                if (frame == CharPoseFrame.Happy && preset.happySprite != null) return preset.happySprite;
            }
            return preset.artSprite;
        }

        private void ApplyHangzhouVisuals()
        {
            SanitizeStates();
            var next = ResolveHzPreset();
            _activeHzPreset = next;

            if (hzSkyRenderer != null)
            {
                Sprite sky = next.isOutdoor ? null : next.skySprite;
                hzSkyRenderer.sprite = sky;
                hzSkyRenderer.gameObject.SetActive(sky != null);
            }

            if (hzRoomRenderer != null)
            {
                hzRoomRenderer.sprite = ResolveRoomSprite(next, _hzPoseFrame);
                hzRoomRenderer.color = Color.white;
            }

            if (hzBlinkRenderer != null)
            {
                hzBlinkRenderer.sprite = next.isSleep ? null : next.blinkSprite;
                hzBlinkRenderer.transform.localPosition = NormToCardLocal(next.blinkNormPos);
                hzBlinkRenderer.gameObject.SetActive(false);
            }

            ConfigureAmbientFxForCard(hzGlowRenderer, hzWindowClouds, hzSteamGroup, hzMotesGroup, hzZzzGroup, next);

            if (hzCharAnchor != null) hzCharAnchor.localPosition = NormToCardLocal(next.charNormPos);
            if (hzHeartBubble != null)
            {
                _hzBubbleBasePos = NormToCardLocal(next.bubbleNormPos);
                hzHeartBubble.transform.localPosition = _hzBubbleBasePos;
            }

            ConfigureDepthOccludedRain(hzRainGroup, next, next.isOutdoor ? HzRainOutdoorOrder : HzRainIndoorOrder);
            ApplyWeatherToSkyAndRain(hzSkyRenderer, hzRoomRenderer, hzRainGroup, next, _hzWeather);
            UpdateStatusBar();
        }

        private void ApplySingaporeVisuals()
        {
            SanitizeStates();
            var next = ResolveSgPreset();
            _activeSgPreset = next;

            if (sgSkyRenderer != null)
            {
                Sprite sky = next.isOutdoor ? null : next.skySprite;
                sgSkyRenderer.sprite = sky;
                sgSkyRenderer.gameObject.SetActive(sky != null);
            }

            if (sgRoomRenderer != null)
            {
                sgRoomRenderer.sprite = ResolveRoomSprite(next, _sgPoseFrame);
                sgRoomRenderer.color = Color.white;
            }

            if (sgBlinkRenderer != null)
            {
                sgBlinkRenderer.sprite = next.isSleep ? null : next.blinkSprite;
                sgBlinkRenderer.transform.localPosition = NormToCardLocal(next.blinkNormPos);
                sgBlinkRenderer.gameObject.SetActive(false);
            }

            ConfigureAmbientFxForCard(sgGlowRenderer, sgWindowClouds, sgSteamGroup, sgMotesGroup, sgZzzGroup, next);

            if (sgCharAnchor != null) sgCharAnchor.localPosition = NormToCardLocal(next.charNormPos);
            if (sgHeartBubble != null)
            {
                _sgBubbleBasePos = NormToCardLocal(next.bubbleNormPos);
                sgHeartBubble.transform.localPosition = _sgBubbleBasePos;
            }

            ConfigureDepthOccludedRain(sgRainGroup, next, next.isOutdoor ? SgRainOutdoorOrder : SgRainIndoorOrder);
            ApplyWeatherToSkyAndRain(sgSkyRenderer, sgRoomRenderer, sgRainGroup, next, _sgWeather);
            UpdateStatusBar();
        }

        private static void ConfigureAmbientFxForCard(
            SpriteRenderer glowSr,
            Transform cloudsRoot,
            Transform steamRoot,
            Transform motesRoot,
            Transform zzzRoot,
            SceneIllustrationPreset preset)
        {
            if (glowSr != null)
            {
                bool active = !preset.isSleep && preset.glowColor.a > 0.01f && preset.glowScale > 0.01f;
                glowSr.gameObject.SetActive(active);
                if (active)
                {
                    glowSr.transform.localPosition = NormToCardLocal(preset.glowNormPos);
                    glowSr.transform.localScale = Vector3.one * preset.glowScale;
                    glowSr.color = preset.glowColor;
                }
            }

            if (cloudsRoot != null)
            {
                bool showClouds = !preset.isOutdoor && preset.windowNormRect.width > 0.15f;
                cloudsRoot.gameObject.SetActive(showClouds);
                if (showClouds)
                {
                    Rect nr = preset.windowNormRect;
                    Vector2 cNorm = new Vector2(nr.x + nr.width * 0.5f, nr.y + nr.height * 0.30f);
                    cloudsRoot.localPosition = NormToCardLocal(cNorm);
                }
            }

            if (steamRoot != null)
            {
                steamRoot.gameObject.SetActive(preset.hasSteam && !preset.isSleep);
                if (preset.hasSteam) steamRoot.localPosition = NormToCardLocal(preset.steamNormPos);
            }

            if (motesRoot != null)
            {
                motesRoot.gameObject.SetActive(!preset.isSleep || preset.isOutdoor);
            }

            if (zzzRoot != null)
            {
                zzzRoot.gameObject.SetActive(preset.isSleep);
                if (preset.isSleep) zzzRoot.localPosition = NormToCardLocal(preset.zzzNormPos);
            }
        }

        private void SetHzActionSequence(CharPoseFrame firstFrame, float firstDur, CharPoseFrame secondFrame = CharPoseFrame.Base, float secondDur = 0f)
        {
            if (_activeHzPreset.isSleep) return; // Don't abruptly snap a sleeping character awake!
            _hzPoseFrame = firstFrame;
            _hzPoseTimer = firstDur;
            _hzNextPoseFrame = secondFrame;
            _hzNextPoseDur = secondDur;
            if (hzBlinkRenderer != null) hzBlinkRenderer.gameObject.SetActive(false);
            if (hzRoomRenderer != null)
                hzRoomRenderer.sprite = ResolveRoomSprite(_activeHzPreset, _hzPoseFrame);
        }

        private void SetSgActionSequence(CharPoseFrame firstFrame, float firstDur, CharPoseFrame secondFrame = CharPoseFrame.Base, float secondDur = 0f)
        {
            if (_activeSgPreset.isSleep) return;
            _sgPoseFrame = firstFrame;
            _sgPoseTimer = firstDur;
            _sgNextPoseFrame = secondFrame;
            _sgNextPoseDur = secondDur;
            if (sgBlinkRenderer != null) sgBlinkRenderer.gameObject.SetActive(false);
            if (sgRoomRenderer != null)
                sgRoomRenderer.sprite = ResolveRoomSprite(_activeSgPreset, _sgPoseFrame);
        }

        private void UpdateActionTimelines()
        {
            if (_hzPoseFrame != CharPoseFrame.Base)
            {
                _hzPoseTimer -= Time.deltaTime;
                if (_hzPoseTimer <= 0f)
                {
                    if (_hzNextPoseFrame != CharPoseFrame.Base && _hzNextPoseDur > 0f)
                    {
                        _hzPoseFrame = _hzNextPoseFrame;
                        _hzPoseTimer = _hzNextPoseDur;
                        _hzNextPoseFrame = CharPoseFrame.Base;
                        _hzNextPoseDur = 0f;
                    }
                    else _hzPoseFrame = CharPoseFrame.Base;

                    if (hzRoomRenderer != null)
                        hzRoomRenderer.sprite = ResolveRoomSprite(_activeHzPreset, _hzPoseFrame);
                }
            }

            if (_sgPoseFrame != CharPoseFrame.Base)
            {
                _sgPoseTimer -= Time.deltaTime;
                if (_sgPoseTimer <= 0f)
                {
                    if (_sgNextPoseFrame != CharPoseFrame.Base && _sgNextPoseDur > 0f)
                    {
                        _sgPoseFrame = _sgNextPoseFrame;
                        _sgPoseTimer = _sgNextPoseDur;
                        _sgNextPoseFrame = CharPoseFrame.Base;
                        _sgNextPoseDur = 0f;
                    }
                    else _sgPoseFrame = CharPoseFrame.Base;

                    if (sgRoomRenderer != null)
                        sgRoomRenderer.sprite = ResolveRoomSprite(_activeSgPreset, _sgPoseFrame);
                }
            }
        }

        private void UpdateNaturalEyeBlinks()
        {
            if (!_activeHzPreset.isSleep)
                StepCharacterBlink(hzBlinkRenderer, _hzPoseFrame, ref _hzBlinkWait, ref _hzBlinkOpenTimer, ref _hzDoubleBlinkPending);
            if (!_activeSgPreset.isSleep)
                StepCharacterBlink(sgBlinkRenderer, _sgPoseFrame, ref _sgBlinkWait, ref _sgBlinkOpenTimer, ref _sgDoubleBlinkPending);
        }

        private static void StepCharacterBlink(
            SpriteRenderer blinkSr,
            CharPoseFrame pose,
            ref float waitTimer,
            ref float closedTimer,
            ref bool doublePending)
        {
            if (blinkSr == null || blinkSr.sprite == null) return;
            if (pose != CharPoseFrame.Base)
            {
                if (blinkSr.gameObject.activeSelf) blinkSr.gameObject.SetActive(false);
                closedTimer = 0f;
                return;
            }

            if (closedTimer > 0f)
            {
                closedTimer -= Time.deltaTime;
                if (closedTimer <= 0f)
                {
                    blinkSr.gameObject.SetActive(false);
                    if (doublePending)
                    {
                        doublePending = false;
                        waitTimer = UnityEngine.Random.Range(0.14f, 0.22f);
                    }
                    else waitTimer = UnityEngine.Random.Range(2.8f, 5.6f);
                }
                return;
            }

            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
            {
                blinkSr.gameObject.SetActive(true);
                closedTimer = UnityEngine.Random.Range(0.11f, 0.15f);
                if (!doublePending && UnityEngine.Random.value < 0.22f) doublePending = true;
            }
        }

        private void AnimateLivingRoomMicroFx()
        {
            float t = Time.time;
            PulseAmbientGlow(hzGlowRenderer, _activeHzPreset, t, 0f);
            PulseAmbientGlow(sgGlowRenderer, _activeSgPreset, t, 1.7f);
            AnimateWindowClouds(hzWindowClouds, _activeHzPreset, t, 0.18f);
            AnimateWindowClouds(sgWindowClouds, _activeSgPreset, t, 0.15f);
            AnimateSteamGroup(hzSteamGroup, t);
            AnimateSteamGroup(sgSteamGroup, t + 0.9f);
            AnimateMotesGroup(hzMotesGroup, _activeHzPreset.isOutdoor, t, 0f);
            AnimateMotesGroup(sgMotesGroup, _activeSgPreset.isOutdoor, t, 2.3f);
            AnimateSleepZzz(hzZzzGroup, t, 0f);
            AnimateSleepZzz(sgZzzGroup, t, 1.4f);
        }

        private static void PulseAmbientGlow(SpriteRenderer sr, SceneIllustrationPreset preset, float t, float phase)
        {
            if (sr == null || !sr.gameObject.activeSelf) return;
            Color baseCol = preset.glowColor;
            float wave = 0.80f + 0.20f * Mathf.Sin(t * 2.1f + phase) + 0.06f * Mathf.Sin(t * 5.7f + phase);
            sr.color = new Color(baseCol.r, baseCol.g, baseCol.b, Mathf.Clamp01(baseCol.a * wave));
            float sWave = 1f + 0.045f * Mathf.Sin(t * 1.8f + phase);
            sr.transform.localScale = Vector3.one * (preset.glowScale * sWave);
        }

        private static void AnimateWindowClouds(Transform cloudsRoot, SceneIllustrationPreset preset, float t, float speed)
        {
            if (cloudsRoot == null || !cloudsRoot.gameObject.activeSelf) return;
            float halfW = Mathf.Max(0.2f, preset.windowNormRect.width) * CardWorldW * 0.5f + 1.1f;
            for (int i = 0; i < cloudsRoot.childCount; i++)
            {
                Transform cl = cloudsRoot.GetChild(i);
                Vector3 p = cl.localPosition;
                p.x += (speed * (0.75f + i * 0.25f)) * Time.deltaTime;
                if (p.x > halfW) p.x = -halfW;
                cl.localPosition = p;
                var sr = cl.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    float alpha = preset.isSleep ? 0.14f : 0.30f;
                    sr.color = new Color(0.95f, 0.96f, 1f, alpha);
                }
            }
        }

        private static void AnimateSteamGroup(Transform steamRoot, float t)
        {
            if (steamRoot == null || !steamRoot.gameObject.activeSelf) return;
            for (int i = 0; i < steamRoot.childCount; i++)
            {
                Transform wisp = steamRoot.GetChild(i);
                float cyc = Mathf.Repeat(t * 0.38f + i * 0.5f, 1f);
                float sx = Mathf.Sin((t * 1.9f) + i * 2.1f) * 0.09f;
                wisp.localPosition = new Vector3(sx, cyc * 0.85f, 0f);
                wisp.localScale = Vector3.one * Mathf.Lerp(0.45f, 0.92f, cyc);
                var sr = wisp.GetComponent<SpriteRenderer>();
                if (sr != null) sr.color = new Color(1f, 0.98f, 0.94f, Mathf.Sin(cyc * Mathf.PI) * 0.48f);
            }
        }

        private static void AnimateSleepZzz(Transform zzzRoot, float t, float phase)
        {
            if (zzzRoot == null || !zzzRoot.gameObject.activeSelf) return;
            for (int i = 0; i < zzzRoot.childCount; i++)
            {
                Transform z = zzzRoot.GetChild(i);
                float cyc = Mathf.Repeat(t * 0.26f + i * 0.333f + phase, 1f);
                float driftX = cyc * 0.55f + Mathf.Sin(cyc * Mathf.PI * 2f) * 0.12f;
                float driftY = cyc * 1.45f;
                z.localPosition = new Vector3(driftX, driftY, 0f);
                z.localScale = Vector3.one * Mathf.Lerp(0.32f, 0.68f, cyc);
                z.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(cyc * Mathf.PI * 2f) * 10f);
                var sr = z.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    float fade = Mathf.Sin(cyc * Mathf.PI);
                    sr.color = new Color(1f, 0.95f, 0.80f, fade * 0.88f);
                }
            }
        }

        private static void AnimateMotesGroup(Transform motesRoot, bool isOutdoor, float t, float phase)
        {
            if (motesRoot == null || !motesRoot.gameObject.activeSelf) return;
            for (int i = 0; i < motesRoot.childCount; i++)
            {
                Transform m = motesRoot.GetChild(i);
                float seed = i * 1.73f + phase;
                float bx = ((i * 2.7f) % 9.6f) - 4.8f;
                float by = ((i * 1.9f) % 6.2f) - 3.1f;
                m.localPosition = new Vector3(
                    bx + Mathf.Sin(t * (0.45f + i * 0.07f) + seed) * 0.55f,
                    by + Mathf.Cos(t * (0.38f + i * 0.05f) + seed) * 0.42f,
                    0f
                );
                var sr = m.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    float twinkle = 0.25f + 0.75f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * (1.8f + i * 0.3f) + seed), 2f);
                    sr.color = isOutdoor
                        ? new Color(1f, 0.93f, 0.62f, twinkle * 0.78f)
                        : new Color(1f, 0.94f, 0.76f, twinkle * 0.32f);
                }
            }
        }

        private static void ConfigureDepthOccludedRain(GameObject rainGroup, SceneIllustrationPreset preset, int sortingOrder)
        {
            if (rainGroup == null) return;
            Rect normRect = preset.windowNormRect;
            if (normRect.width <= 0.01f || normRect.height <= 0.01f) normRect = new Rect(0f, 0f, 1f, 1f);

            Vector2 centerNorm = new Vector2(normRect.x + normRect.width * 0.5f, normRect.y + normRect.height * 0.5f);
            rainGroup.transform.localPosition = NormToCardLocal(centerNorm);
            float halfW = normRect.width * CardWorldW * 0.5f;
            float halfH = normRect.height * CardWorldH * 0.5f;
            int count = rainGroup.transform.childCount;
            for (int i = 0; i < count; i++)
            {
                Transform drop = rainGroup.transform.GetChild(i);
                var sr = drop.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.sortingOrder = sortingOrder;
                    sr.maskInteraction = SpriteMaskInteraction.None;
                }
                float rx = count > 1 ? Mathf.Lerp(-halfW, halfW, (float)i / (count - 1)) : 0f;
                float ry = (((i * 37) % 100) / 100f * 2f - 1f) * halfH;
                drop.localPosition = new Vector3(rx, ry, 0f);
            }
        }

        private void ApplyWeatherToSkyAndRain(SpriteRenderer skySr, SpriteRenderer roomSr, GameObject rainGroup, SceneIllustrationPreset preset, CityWeather w)
        {
            bool isRaining = forceRainPreview || (w.valid && w.IsRaining);
            if (rainGroup != null) rainGroup.SetActive(isRaining);

            if (!preset.isOutdoor && skySr != null)
            {
                if (preset.isSleep)
                    skySr.color = isRaining ? new Color(0.84f, 0.88f, 0.98f, 1f) : Color.white;
                else if (isRaining)
                    skySr.color = (!w.valid || w.isDay) ? new Color(0.76f, 0.84f, 0.96f, 1f) : new Color(0.66f, 0.74f, 0.92f, 1f);
                else if (!w.valid)
                    skySr.color = Color.white;
                else if (!w.isDay)
                    skySr.color = new Color(0.78f, 0.82f, 0.94f, 1f);
                else if (w.IsCloudy)
                    skySr.color = new Color(0.88f, 0.91f, 0.97f, 1f);
                else
                    skySr.color = new Color(1.00f, 0.98f, 0.93f, 1f);
            }

            if (roomSr != null) roomSr.color = Color.white;
        }

        // ===== SCENE & STATE SWITCHER PANEL (100% Chinese!) =====
        public void ToggleScenePanel()
        {
            if (scenePanel == null) return;
            bool next = !scenePanel.activeSelf;
            scenePanel.SetActive(next);
            if (next) RefreshScenePanelUI();
        }

        public void CloseScenePanel()
        {
            if (scenePanel != null) scenePanel.SetActive(false);
        }

        public void OnClickSceneChoice(int index)
        {
            if (_myRole == CityRole.Hangzhou)
            {
                _hzScene = (HzScene)Mathf.Clamp(index, 0, 2);
                _hzPoseFrame = CharPoseFrame.Base;
                SanitizeStates();
                SaveScenesAndStates();
                ApplyHangzhouVisuals();
                ShowToast($"杭州已切换：{GetHzLabelCn()}");
            }
            else
            {
                _sgScene = (SgScene)Mathf.Clamp(index, 0, 2);
                _sgPoseFrame = CharPoseFrame.Base;
                SanitizeStates();
                SaveScenesAndStates();
                ApplySingaporeVisuals();
                ShowToast($"新加坡已切换：{GetSgLabelCn()}");
            }
            PublishSyncEvent(includeMyState: true);
            RefreshScenePanelUI();
        }

        public void OnClickStateChoice(int index)
        {
            if (_myRole == CityRole.Hangzhou)
            {
                if (_hzScene == HzScene.Home)
                    _hzState = index == 0 ? HzState.Idle : (index == 1 ? HzState.Bed : (index == 2 ? HzState.PC : HzState.Sleep));
                else if (_hzScene == HzScene.Office)
                    _hzState = index == 0 ? HzState.Work : HzState.Gym;

                _hzPoseFrame = CharPoseFrame.Base;
                SaveScenesAndStates();
                ApplyHangzhouVisuals();
                if (_hzState != HzState.Sleep) TriggerHzBubble(0.95f);
                ShowToast(_hzState == HzState.Sleep ? "杭州已入睡，晚安好梦~" : $"杭州状态：{GetHzLabelCn()}");
            }
            else
            {
                if (_sgScene == SgScene.Home)
                    _sgState = index == 0 ? SgState.Idle : (index == 1 ? SgState.Bed : SgState.Sleep);
                else if (_sgScene == SgScene.School)
                    _sgState = SgState.Work;
                else if (_sgScene == SgScene.Outdoor)
                    _sgState = index == 0 ? SgState.Park : SgState.Street;

                _sgPoseFrame = CharPoseFrame.Base;
                SaveScenesAndStates();
                ApplySingaporeVisuals();
                if (_sgState != SgState.Sleep) TriggerSgBubble(0.95f);
                ShowToast(_sgState == SgState.Sleep ? "新加坡已入睡，晚安好梦~" : $"新加坡状态：{GetSgLabelCn()}");
            }
            PublishSyncEvent(includeMyState: true);
            RefreshScenePanelUI();
        }

        private void RefreshScenePanelUI()
        {
            if (scenePanel == null || !scenePanel.activeSelf) return;

            bool isHz = _myRole == CityRole.Hangzhou;
            Color activeCol = isHz ? ColBtnActiveHz : ColBtnActiveSg;

            if (scenePanelTitle != null)
                scenePanelTitle.text = isHz ? "杭州 · 场景与状态" : "新加坡 · 场景与状态";

            string[] scNames = isHz ? new[] { "家", "公司", "户外" } : new[] { "家", "学校", "户外" };
            int activeScene = isHz ? (int)_hzScene : (int)_sgScene;
            for (int i = 0; i < 3; i++)
            {
                bool active = i == activeScene;
                if (sceneChoiceButtons[i] != null)
                {
                    sceneChoiceButtons[i].gameObject.SetActive(true);
                    sceneChoiceButtons[i].image.color = active ? activeCol : ColBtnIdle;
                }
                if (sceneChoiceLabels[i] != null)
                {
                    sceneChoiceLabels[i].text = scNames[i];
                    sceneChoiceLabels[i].color = active ? ColTextOnActive : ColTextOnIdle;
                }
            }

            string[] stNames;
            int activeState;
            string hint = "";

            if (isHz)
            {
                if (_hzScene == HzScene.Home)
                {
                    stNames = new[] { "待机", "躺床", "电脑", "睡眠" };
                    activeState = _hzState == HzState.Idle ? 0 : (_hzState == HzState.Bed ? 1 : (_hzState == HzState.PC ? 2 : 3));
                }
                else if (_hzScene == HzScene.Office)
                {
                    stNames = new[] { "工作", "健身" };
                    activeState = _hzState == HzState.Work ? 0 : 1;
                }
                else
                {
                    stNames = new string[0];
                    activeState = -1;
                    hint = "西湖边晚风漫步";
                }
            }
            else
            {
                if (_sgScene == SgScene.Home)
                {
                    stNames = new[] { "待机", "躺床", "睡眠" };
                    activeState = _sgState == SgState.Idle ? 0 : (_sgState == SgState.Bed ? 1 : 2);
                }
                else if (_sgScene == SgScene.School)
                {
                    stNames = new[] { "学习" };
                    activeState = 0;
                    hint = "新加坡校园图书馆";
                }
                else
                {
                    stNames = new[] { "公园", "街道" };
                    activeState = _sgState == SgState.Park ? 0 : 1;
                    hint = "滨海湾花园 / 南洋街道";
                }
            }

            for (int i = 0; i < stateChoiceButtons.Length; i++)
            {
                bool show = i < stNames.Length;
                bool active = show && i == activeState;
                if (stateChoiceButtons[i] != null)
                {
                    stateChoiceButtons[i].gameObject.SetActive(show);
                    if (show) stateChoiceButtons[i].image.color = active ? activeCol : ColBtnIdle;
                }
                if (show && stateChoiceLabels[i] != null)
                {
                    stateChoiceLabels[i].text = stNames[i];
                    stateChoiceLabels[i].color = active ? ColTextOnActive : ColTextOnIdle;
                }
            }

            if (stateHintText != null)
            {
                stateHintText.gameObject.SetActive(!string.IsNullOrEmpty(hint));
                stateHintText.text = hint;
            }
        }

        private string GetHzShortCn() => _hzScene switch
        {
            HzScene.Home => _hzState == HzState.Sleep ? "家·睡眠" : (_hzState == HzState.Bed ? "家·躺床" : (_hzState == HzState.PC ? "家·电脑" : "家·待机")),
            HzScene.Office => _hzState == HzState.Gym ? "公司·健身" : "公司·工作",
            _ => "西湖漫步"
        };

        private string GetHzLabelCn() => _hzScene switch
        {
            HzScene.Home => _hzState == HzState.Sleep ? "家·熟睡中" : (_hzState == HzState.Bed ? "家·躺床刷手机" : (_hzState == HzState.PC ? "家·看电脑" : "家·待机")),
            HzScene.Office => _hzState == HzState.Gym ? "公司·健身举铁" : "公司·工作",
            _ => "户外·西湖漫步"
        };

        private string GetSgShortCn() => _sgScene switch
        {
            SgScene.Home => _sgState == SgState.Sleep ? "家·睡眠" : (_sgState == SgState.Bed ? "家·躺床" : "家·待机"),
            SgScene.School => "学校·学习",
            _ => _sgState == SgState.Street ? "南洋街道" : "滨海湾公园"
        };

        private string GetSgLabelCn() => _sgScene switch
        {
            SgScene.Home => _sgState == SgState.Sleep ? "家·熟睡中" : (_sgState == SgState.Bed ? "家·躺床刷手机" : "家·待机"),
            SgScene.School => "学校·图书馆学习",
            _ => _sgState == SgState.Street ? "户外·南洋街道" : "户外·滨海湾花园"
        };

        // ===== DEVICE ROLE =====
        public void SelectRoleHangzhou()
        {
            if (rolePickerPanel != null) rolePickerPanel.SetActive(false);
            ApplyRole(CityRole.Hangzhou, savePref: true, showGreeting: true);
            SetHzActionSequence(CharPoseFrame.Happy, 1.15f);
            TriggerHzBubble(1.2f);
            PublishSyncEvent(includeMyState: true);
        }

        public void SelectRoleSingapore()
        {
            if (rolePickerPanel != null) rolePickerPanel.SetActive(false);
            ApplyRole(CityRole.Singapore, savePref: true, showGreeting: true);
            SetSgActionSequence(CharPoseFrame.Happy, 1.15f);
            TriggerSgBubble(1.2f);
            PublishSyncEvent(includeMyState: true);
        }

        public void ToggleDeviceRole()
        {
            CityRole next = _myRole == CityRole.Hangzhou ? CityRole.Singapore : CityRole.Hangzhou;
            ApplyRole(next, savePref: true, showGreeting: true);
            if (next == CityRole.Hangzhou)
            {
                SetHzActionSequence(CharPoseFrame.Happy, 0.95f);
                TriggerHzBubble(0.95f);
            }
            else
            {
                SetSgActionSequence(CharPoseFrame.Happy, 0.95f);
                TriggerSgBubble(0.95f);
            }
            PublishSyncEvent(includeMyState: true);
            RefreshScenePanelUI();
        }

        private void ApplyRole(CityRole role, bool savePref, bool showGreeting)
        {
            _myRole = role;
            if (savePref)
            {
                PlayerPrefs.SetInt(PrefKeyRole, (int)role);
                PlayerPrefs.Save();
            }

            bool isHz = _myRole == CityRole.Hangzhou;
            if (hzRoleBadge != null) hzRoleBadge.sprite = isHz ? badgeMeSprite : badgeTaSprite;
            if (sgRoleBadge != null) sgRoleBadge.sprite = isHz ? badgeTaSprite : badgeMeSprite;
            if (roleSwitchLabel != null) roleSwitchLabel.text = isHz ? "我:杭州" : "我:新加坡";
            if (planeButtonLabel != null) planeButtonLabel.text = isHz ? "给新加坡" : "给杭州";

            if (showGreeting)
            {
                ShowToast(isHz ? $"当前身份：杭州（{GetHzLabelCn()}）" : $"当前身份：新加坡（{GetSgLabelCn()}）");
            }
        }

        private void HandleWeatherUpdated(CityWeather hz, CityWeather sg)
        {
            _hzWeather = hz;
            _sgWeather = sg;
            ApplyWeatherToSkyAndRain(hzSkyRenderer, hzRoomRenderer, hzRainGroup, _activeHzPreset, hz);
            ApplyWeatherToSkyAndRain(sgSkyRenderer, sgRoomRenderer, sgRainGroup, _activeSgPreset, sg);
            UpdateStatusBar();
        }

        private void UpdateStatusBar()
        {
            if (topStatusText == null) return;
            string hzW = _hzWeather.valid ? $"{Mathf.RoundToInt(_hzWeather.temperatureC)}°{(_hzWeather.IsRaining ? "雨 " : " ")}" : "";
            string sgW = _sgWeather.valid ? $"{Mathf.RoundToInt(_sgWeather.temperatureC)}°{(_sgWeather.IsRaining ? "雨 " : " ")}" : "";
            topStatusText.text = $"杭州 {hzW}{GetHzShortCn()} · 新加坡 {sgW}{GetSgShortCn()}";
        }

        private bool _lastForceRain;

        private void Update()
        {
            if (_lastForceRain != forceRainPreview)
            {
                _lastForceRain = forceRainPreview;
                ApplyWeatherToSkyAndRain(hzSkyRenderer, hzRoomRenderer, hzRainGroup, _activeHzPreset, _hzWeather);
                ApplyWeatherToSkyAndRain(sgSkyRenderer, sgRoomRenderer, sgRainGroup, _activeSgPreset, _sgWeather);
            }
            FitCameraToPortrait();
            HandleTap();
            HandleDesktopShortcuts();
            UpdateActionTimelines();
            UpdateNaturalEyeBlinks();
            AnimateLivingRoomMicroFx();
            AnimateSeamHeart();
            AnimateBubbles();
            AnimateRain();
            AnimatePaperPlane();
            AnimatePokeHeart();
            Update1314Celebration();
            CheckDaily1314Clock();
            UpdateToastTimer();
        }

        private void HandleDesktopShortcuts()
        {
#if !UNITY_WEBGL || UNITY_EDITOR
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && kb.tKey.wasPressedThisFrame) Trigger1314Celebration(openWebCard: false);
#else
            if (Input.GetKeyDown(KeyCode.T)) Trigger1314Celebration(openWebCard: false);
#endif
#endif
        }

        private void CheckDaily1314Clock()
        {
            _clockCheckTimer += Time.deltaTime;
            if (_clockCheckTimer < 2.0f) return;
            _clockCheckTimer = 0f;

            DateTime utc8 = DateTime.UtcNow.AddHours(8);
            if (utc8.Hour == 13 && utc8.Minute == 14)
            {
                string todayKey = utc8.ToString("yyyy-MM-dd");
                if (PlayerPrefs.GetString(PrefKeyLast1314Date, "") != todayKey)
                {
                    PlayerPrefs.SetString(PrefKeyLast1314Date, todayKey);
                    PlayerPrefs.Save();
                    Trigger1314Celebration(openWebCard: true);
                }
            }
        }

        public void Trigger1314Celebration(bool openWebCard)
        {
            _celebration1314Timer = 3.6f;
            _celebrationSpawnAcc = 0f;
            _seamBoostTimer = 3.6f;

            SetHzActionSequence(CharPoseFrame.Happy, 3.2f);
            SetSgActionSequence(CharPoseFrame.Happy, 3.2f);
            TriggerHzBubble(3.2f);
            TriggerSgBubble(3.2f);

            if (hzCharAnchor != null) SpawnJoyBurst(hzCharAnchor.position, 6);
            if (sgCharAnchor != null) SpawnJoyBurst(sgCharAnchor.position, 6);
            if (seamHeart != null) SpawnGoldBurst(seamHeart.position, 8);

            ShowToast("13:14 心动时刻！杭州 ↔ 新加坡同一秒想你~");
#if UNITY_WEBGL && !UNITY_EDITOR
            if (openWebCard) DualCity_TriggerWeb1314Banner("");
#endif
        }

        public void Trigger1314CelebrationFromWeb(string _unused)
        {
            Trigger1314Celebration(openWebCard: false);
        }

        public void TriggerJoyCelebrationFromWeb(string _unused)
        {
            _seamBoostTimer = 2.0f;
            SetHzActionSequence(CharPoseFrame.Happy, 2.2f);
            SetSgActionSequence(CharPoseFrame.Happy, 2.2f);
            TriggerHzBubble(2.2f);
            TriggerSgBubble(2.2f);
            if (hzCharAnchor != null) SpawnJoyBurst(hzCharAnchor.position, 5);
            if (sgCharAnchor != null) SpawnJoyBurst(sgCharAnchor.position, 5);
        }

        private void Update1314Celebration()
        {
            if (_celebration1314Timer <= 0f) return;
            _celebration1314Timer -= Time.deltaTime;
            _celebrationSpawnAcc += Time.deltaTime;
            if (_celebrationSpawnAcc >= 0.14f)
            {
                _celebrationSpawnAcc = 0f;
                Sprite spr = (UnityEngine.Random.value < 0.65f && goldHeartParticleSprite != null)
                    ? goldHeartParticleSprite
                    : heartParticleSprite;
                float rx = UnityEngine.Random.Range(-5.8f, 5.8f);
                float ry = UnityEngine.Random.Range(-9.5f, 8.8f);
                SpawnFloatingSprite(spr, new Vector3(rx, ry, 0f), UnityEngine.Random.Range(0.95f, 1.35f), 1.65f, UnityEngine.Random.Range(1.2f, 2.1f));
                if (sparkleFxSprite != null && UnityEngine.Random.value < 0.45f)
                {
                    SpawnFloatingSprite(sparkleFxSprite, new Vector3(rx + 0.35f, ry + 0.25f, 0f), 0.9f, 0.9f, 1.4f);
                }
            }
        }

        private void FitCameraToPortrait()
        {
            if (_cam == null || !_cam.orthographic || Screen.height <= 0) return;
            float aspect = (float)Screen.width / Screen.height;
            float targetHalfHeight = 15.35f;
            float minHalfWidth = 7.12f;
            float sizeByWidth = minHalfWidth / Mathf.Max(0.25f, aspect);
            float ortho = Mathf.Max(targetHalfHeight, sizeByWidth);
            _cam.orthographicSize = ortho;

            // Visually center the two joined room cards cleanly between the top safe-area/banner/love-pill and bottom dock!
            // Moving camera UP (+Y) shifts the world scene DOWN cleanly out of the Dynamic Island / Top Banner zone!
            float topInset = _webTopInsetRatio;
            float botInset = _webBottomInsetRatio;
            if (topInset <= 0.0001f && Screen.safeArea.height > 0 && Screen.safeArea.height < Screen.height)
            {
                topInset = (Screen.height - (Screen.safeArea.y + Screen.safeArea.height)) / Screen.height;
                botInset = Screen.safeArea.y / Screen.height;
            }
            float camCenterY = 0.65f + (topInset - botInset) * ortho * 1.15f;
            _cam.transform.position = new Vector3(0f, camCenterY, -10f);
        }

        private void HandleTap()
        {
            if (rolePickerPanel != null && rolePickerPanel.activeSelf) return;

            bool pressed = false;
            Vector2 screenPos = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
            var pointer = Pointer.current;
            if (pointer != null && pointer.press.wasPressedThisFrame)
            {
                pressed = true;
                screenPos = pointer.position.ReadValue();
            }
#else
            if (Input.GetMouseButtonDown(0))
            {
                pressed = true;
                screenPos = Input.mousePosition;
            }
#endif

            if (!pressed || _cam == null) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            Vector3 world3 = _cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -_cam.transform.position.z));
            Collider2D hit = Physics2D.OverlapPoint(new Vector2(world3.x, world3.y));
            if (hit == null) return;

            bool isHzDevice = _myRole == CityRole.Hangzhou;
            string n = hit.gameObject.name;

            if (n.Contains("SeamHeart"))
            {
                Trigger1314Celebration(openWebCard: true);
                return;
            }

            if (n.Contains("HZ_CharAnchor"))
            {
                if (isHzDevice)
                {
                    if (_activeHzPreset.isSleep)
                    {
                        SpawnGoldBurst(hzCharAnchor.position, 3);
                        ShowToast("你正在杭州熟睡中，晚安好梦~");
                    }
                    else
                    {
                        SetHzActionSequence(CharPoseFrame.Happy, 1.35f);
                        TriggerHzBubble(1.4f);
                        SpawnJoyBurst(hzCharAnchor.position, 4);
                        ShowToast($"你在杭州（{GetHzLabelCn()}）开心地挥了挥手~");
                    }
                }
                else
                {
                    LaunchCrossCityPoke(fromHzToSg: false, publishSync: true);
                }
            }
            else if (n.Contains("SG_CharAnchor"))
            {
                if (!isHzDevice)
                {
                    if (_activeSgPreset.isSleep)
                    {
                        SpawnGoldBurst(sgCharAnchor.position, 3);
                        ShowToast("你正在新加坡熟睡中，晚安好梦~");
                    }
                    else
                    {
                        SetSgActionSequence(CharPoseFrame.Happy, 1.35f);
                        TriggerSgBubble(1.4f);
                        SpawnJoyBurst(sgCharAnchor.position, 4);
                        ShowToast($"你在新加坡（{GetSgLabelCn()}）开心地挥了挥手~");
                    }
                }
                else
                {
                    LaunchCrossCityPoke(fromHzToSg: true, publishSync: true);
                }
            }
        }

        private void TriggerHzBubble(float duration)
        {
            _hzBubbleTimer = duration;
            if (hzHeartBubble != null) hzHeartBubble.SetActive(true);
        }

        private void TriggerSgBubble(float duration)
        {
            _sgBubbleTimer = duration;
            if (sgHeartBubble != null) sgHeartBubble.SetActive(true);
        }

        private void AnimateBubbles()
        {
            if (_hzBubbleTimer > 0f && hzHeartBubble != null)
            {
                _hzBubbleTimer -= Time.deltaTime;
                hzHeartBubble.transform.localPosition = _hzBubbleBasePos + new Vector3(0f, Mathf.Sin(Time.time * 8f) * 0.14f, 0f);
                if (_hzBubbleTimer <= 0f) hzHeartBubble.SetActive(false);
            }
            if (_sgBubbleTimer > 0f && sgHeartBubble != null)
            {
                _sgBubbleTimer -= Time.deltaTime;
                sgHeartBubble.transform.localPosition = _sgBubbleBasePos + new Vector3(0f, Mathf.Sin(Time.time * 8f) * 0.14f, 0f);
                if (_sgBubbleTimer <= 0f) sgHeartBubble.SetActive(false);
            }
        }

        private void AnimateSeamHeart()
        {
            if (seamHeart == null) return;
            float beat = 1f + Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Time.time * 3.2f)), 4f) * 0.16f;
            float boost = 1f;
            if (_seamBoostTimer > 0f)
            {
                _seamBoostTimer -= Time.deltaTime;
                boost = 1f + Mathf.Clamp01(_seamBoostTimer) * 0.42f * (0.75f + 0.25f * Mathf.Sin(Time.time * 14f));
            }
            seamHeart.localScale = Vector3.one * (0.85f * beat * boost);
            var sr = seamHeart.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.color = _seamBoostTimer > 0f
                    ? Color.Lerp(Color.white, new Color(1f, 0.90f, 0.55f, 1f), Mathf.Clamp01(_seamBoostTimer))
                    : Color.white;
            }
        }

        private void AnimateRain()
        {
            AnimateDepthOccludedRainGroup(hzRainGroup, _activeHzPreset);
            AnimateDepthOccludedRainGroup(sgRainGroup, _activeSgPreset);
        }

        private static void AnimateDepthOccludedRainGroup(GameObject group, SceneIllustrationPreset preset)
        {
            if (group == null || !group.activeSelf) return;
            Rect normRect = preset.windowNormRect;
            float halfW = Mathf.Max(0.2f, normRect.width) * CardWorldW * 0.5f;
            float halfH = Mathf.Max(0.2f, normRect.height) * CardWorldH * 0.5f;
            float padY = preset.isOutdoor ? -0.35f : 0.35f;
            float topY = halfH + padY;
            float botY = -halfH - padY;

            foreach (Transform drop in group.transform)
            {
                Vector3 p = drop.localPosition;
                p.y -= 4.4f * Time.deltaTime;
                p.x -= 1.05f * Time.deltaTime;
                if (p.y < botY || p.x < -halfW - 0.30f)
                {
                    p.y = topY + UnityEngine.Random.Range(0.0f, 0.35f);
                    p.x = UnityEngine.Random.Range(-halfW * 0.75f, halfW * 1.15f);
                }
                drop.localPosition = p;
                if (preset.isOutdoor)
                {
                    var sr = drop.GetComponent<SpriteRenderer>();
                    if (sr != null)
                    {
                        float edgeFade = Mathf.Clamp01(Mathf.Min(topY - p.y, p.y - botY) * 1.8f);
                        sr.color = new Color(0.84f, 0.93f, 1f, 0.74f * edgeFade);
                    }
                }
            }
        }

        private void LaunchCrossCityPoke(bool fromHzToSg, bool publishSync)
        {
            if (heartParticleSprite == null || hzCharAnchor == null || sgCharAnchor == null) return;
            if (_pokeHeartObj != null) Destroy(_pokeHeartObj);

            if (publishSync) IncrementDailyPoke();

            _pokeHeartObj = new GameObject("CrossCityPokeHeart");
            var sr = _pokeHeartObj.AddComponent<SpriteRenderer>();
            sr.sprite = heartParticleSprite;
            sr.sortingOrder = 35;
            _pokeHeartObj.transform.localScale = Vector3.one * 1.25f;

            _pokeHzToSg = fromHzToSg;
            _pokeT = 0f;
            _pokeHeartFlying = true;

            if (fromHzToSg)
            {
                SetHzActionSequence(CharPoseFrame.Happy, 0.95f);
                TriggerHzBubble(0.8f);
                SpawnJoyBurst(hzCharAnchor.position, 2);
            }
            else
            {
                SetSgActionSequence(CharPoseFrame.Happy, 0.95f);
                TriggerSgBubble(0.8f);
                SpawnJoyBurst(sgCharAnchor.position, 2);
            }

            if (publishSync) PublishSyncEvent(includeMyState: false, poke: true);

            bool targetSleeping = fromHzToSg ? _activeSgPreset.isSleep : _activeHzPreset.isSleep;
            ShowToast(targetSleeping
                ? $"轻轻给熟睡中的 TA 盖好被子（今日戳一戳 {_dailyPokeCount}次）"
                : (fromHzToSg
                    ? $"跨过 3,580 km 戳了戳 {GetSgLabelCn()} 的 TA（今日 {_dailyPokeCount}次）"
                    : $"跨过 3,580 km 戳了戳 {GetHzLabelCn()} 的 TA（今日 {_dailyPokeCount}次）"));
        }

        private void AnimatePokeHeart()
        {
            if (!_pokeHeartFlying || _pokeHeartObj == null || hzCharAnchor == null || sgCharAnchor == null) return;

            _pokeT += Time.deltaTime * 1.45f;
            Vector3 startPos = (_pokeHzToSg ? hzCharAnchor : sgCharAnchor).position;
            Vector3 endPos = (_pokeHzToSg ? sgCharAnchor : hzCharAnchor).position;
            Vector3 midPos = (startPos + endPos) * 0.5f + new Vector3(_pokeHzToSg ? -2.2f : 2.2f, 0.2f, 0f);

            _pokeHeartObj.transform.position = QuadBezier(startPos, midPos, endPos, Mathf.Clamp01(_pokeT));

            if (_pokeT >= 1f)
            {
                _pokeHeartFlying = false;
                Destroy(_pokeHeartObj);
                if (_pokeHzToSg)
                {
                    SetSgActionSequence(CharPoseFrame.Happy, 1.55f);
                    TriggerSgBubble(1.6f);
                }
                else
                {
                    SetHzActionSequence(CharPoseFrame.Happy, 1.55f);
                    TriggerHzBubble(1.6f);
                }
                SpawnJoyBurst(endPos, 5);
            }
        }

        private void BeginPaperPlaneFlight(bool hzToSg, bool publishSync)
        {
            if (paperPlane == null) return;
            if (publishSync) IncrementDailyPlane();

            _planeHzToSg = hzToSg;
            _planeWindup = true;
            _planeWindupTimer = 0.24f;
            _planeFlying = false;
            _planeT = 0f;
            _planeTrailTimer = 0f;
            _planeTrailStep = 0;
            _planeSeamBoosted = false;
            paperPlane.gameObject.SetActive(false);

            if (_planeHzToSg)
            {
                SetHzActionSequence(CharPoseFrame.Throw, 0.62f, CharPoseFrame.Happy, 0.85f);
                TriggerHzBubble(1.0f);
                if (hzCharAnchor != null) SpawnThrowBurst(hzCharAnchor.position);
            }
            else
            {
                SetSgActionSequence(CharPoseFrame.Throw, 0.62f, CharPoseFrame.Happy, 0.85f);
                TriggerSgBubble(1.0f);
                if (sgCharAnchor != null) SpawnThrowBurst(sgCharAnchor.position);
            }

            if (publishSync) PublishSyncEvent(includeMyState: false, plane: true);

            ShowToast(_planeHzToSg
                ? $"从杭州放飞第 {_dailyPlaneCount} 架纸飞机前往新加坡..."
                : $"从新加坡放飞第 {_dailyPlaneCount} 架纸飞机前往杭州...");
        }

        private void AnimatePaperPlane()
        {
            if (paperPlane == null || hzCharAnchor == null || sgCharAnchor == null) return;

            if (_planeWindup)
            {
                _planeWindupTimer -= Time.deltaTime;
                if (_planeWindupTimer <= 0f)
                {
                    _planeWindup = false;
                    _planeFlying = true;
                    paperPlane.gameObject.SetActive(true);
                    paperPlane.position = (_planeHzToSg ? hzCharAnchor : sgCharAnchor).position;
                }
                return;
            }

            if (!_planeFlying) return;

            _planeT += Time.deltaTime * 0.82f;
            Vector3 startPos = (_planeHzToSg ? hzCharAnchor : sgCharAnchor).position;
            Vector3 endPos = (_planeHzToSg ? sgCharAnchor : hzCharAnchor).position;
            Vector3 midPos = (startPos + endPos) * 0.5f + new Vector3(_planeHzToSg ? 3.8f : -3.8f, 0.35f, 0f);

            float t = Mathf.Clamp01(_planeT);
            float easedT = t * t * (3f - 2f * t);
            Vector3 pos = QuadBezier(startPos, midPos, endPos, easedT);
            pos.x += Mathf.Sin(t * Mathf.PI * 3f) * 0.14f;
            Vector3 nextPos = QuadBezier(startPos, midPos, endPos, Mathf.Clamp01(easedT + 0.03f));
            paperPlane.position = pos;

            Vector2 dir = (nextPos - pos).normalized;
            paperPlane.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 45f);
            paperPlane.localScale = Vector3.one * (0.92f + Mathf.Sin(t * Mathf.PI) * 0.34f);

            if (!_planeSeamBoosted && t >= 0.46f)
            {
                _planeSeamBoosted = true;
                _seamBoostTimer = 1.15f;
                if (seamHeart != null) SpawnGoldBurst(seamHeart.position, 4);
            }

            _planeTrailTimer += Time.deltaTime;
            if (_planeTrailTimer >= 0.085f)
            {
                _planeTrailTimer = 0f;
                _planeTrailStep++;
                Sprite trailSpr = (_planeTrailStep % 2 == 0 && sparkleFxSprite != null) ? sparkleFxSprite : heartParticleSprite;
                SpawnFloatingSprite(trailSpr, pos, 0.82f, 0.82f, 0.85f);
            }

            if (_planeT >= 1f)
            {
                _planeFlying = false;
                paperPlane.gameObject.SetActive(false);

                bool isSleep = _planeHzToSg ? _activeSgPreset.isSleep : _activeHzPreset.isSleep;
                if (_planeHzToSg)
                {
                    SetSgActionSequence(CharPoseFrame.Happy, 1.85f);
                    TriggerSgBubble(2.0f);
                }
                else
                {
                    SetHzActionSequence(CharPoseFrame.Happy, 1.85f);
                    TriggerHzBubble(2.0f);
                }

                bool isGym = !_planeHzToSg && _hzScene == HzScene.Office && _hzState == HzState.Gym;
                bool isBed = _planeHzToSg ? (_sgScene == SgScene.Home && _sgState == SgState.Bed) : (_hzScene == HzScene.Home && _hzState == HzState.Bed);
                bool isDesk = _planeHzToSg ? (_sgScene == SgScene.School) : ((_hzScene == HzScene.Home && _hzState == HzState.PC) || (_hzScene == HzScene.Office && _hzState == HzState.Work));
                bool isOut = _planeHzToSg ? (_sgScene == SgScene.Outdoor) : (_hzScene == HzScene.Outdoor);

                SpawnJoyBurst(endPos, isGym ? 7 : 5);
                SpawnGoldBurst(endPos, 3);

                string cn = isSleep ? "轻手轻脚把纸飞机放在熟睡的 TA 枕边，晚安好梦~"
                    : (isBed ? "纸飞机轻落床头，正在床上刷手机的 TA 开心挥手收到啦!"
                    : (isDesk ? "纸飞机稳稳落到桌前，忙碌的 TA 惊喜回头挥手啦!"
                    : (isGym ? "纸飞机飞进健身房，正在举铁的 TA 瞬间充满电!"
                    : (isOut ? (_planeHzToSg ? $"纸飞机乘着晚风飞到 {GetSgLabelCn()} 的 TA 手里!" : "纸飞机乘着西湖晚风飞到散步的 TA 手里!")
                    : (_planeHzToSg ? "纸飞机飞进了新加坡小窝，TA 开心挥手收到啦!" : "纸飞机飞回了杭州小窝，TA 开心挥手收到啦!")))));

                ShowToast(cn);
            }
        }

        private static Vector3 QuadBezier(Vector3 a, Vector3 b, Vector3 c, float t)
        {
            float u = 1f - t;
            return u * u * a + 2f * u * t * b + t * t * c;
        }

        private void SpawnThrowBurst(Vector3 worldPos)
        {
            if (whooshFxSprite != null)
                SpawnFloatingSprite(whooshFxSprite, worldPos + new Vector3(0.25f, 0.35f, 0f), 1.35f, 0.52f, 0.65f);
            if (sparkleFxSprite != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    Vector3 off = new Vector3(UnityEngine.Random.Range(-0.55f, 0.55f), UnityEngine.Random.Range(-0.15f, 0.55f), 0f);
                    SpawnFloatingSprite(sparkleFxSprite, worldPos + off, 0.92f, 0.68f, 1.3f);
                }
            }
        }

        private void SpawnGoldBurst(Vector3 worldPos, int count)
        {
            Sprite spr = goldHeartParticleSprite != null ? goldHeartParticleSprite : heartParticleSprite;
            for (int i = 0; i < count; i++)
            {
                Vector3 off = new Vector3(UnityEngine.Random.Range(-0.8f, 0.8f), UnityEngine.Random.Range(-0.25f, 0.55f), 0f);
                SpawnFloatingSprite(spr, worldPos + off, UnityEngine.Random.Range(0.95f, 1.28f), UnityEngine.Random.Range(1.05f, 1.55f), UnityEngine.Random.Range(1.1f, 1.85f));
            }
        }

        private void SpawnJoyBurst(Vector3 worldPos, int heartCount)
        {
            for (int i = 0; i < heartCount; i++)
            {
                Vector3 off = new Vector3(UnityEngine.Random.Range(-0.75f, 0.75f), UnityEngine.Random.Range(-0.15f, 0.55f), 0f);
                SpawnFloatingSprite(heartParticleSprite, worldPos + off, 1.0f, UnityEngine.Random.Range(0.95f, 1.45f), UnityEngine.Random.Range(1.2f, 1.9f));
            }
            if (sparkleFxSprite != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    Vector3 off = new Vector3(UnityEngine.Random.Range(-0.95f, 0.95f), UnityEngine.Random.Range(0.15f, 0.95f), 0f);
                    SpawnFloatingSprite(sparkleFxSprite, worldPos + off, 1.0f, 0.85f, 1.45f);
                }
            }
            if (musicNoteFxSprite != null)
            {
                SpawnFloatingSprite(musicNoteFxSprite, worldPos + new Vector3(-0.65f, 0.65f, 0f), 1.0f, 1.15f, 1.35f);
                SpawnFloatingSprite(musicNoteFxSprite, worldPos + new Vector3(0.65f, 0.80f, 0f), 0.95f, 1.25f, 1.50f);
            }
        }

        private static void SpawnFloatingSprite(Sprite spr, Vector3 worldPos, float scale, float life, float rise)
        {
            if (spr == null) return;
            var obj = new GameObject("PixelFx");
            obj.transform.position = worldPos;
            obj.transform.localScale = Vector3.one * scale;
            var sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.sortingOrder = 35;
            var fx = obj.AddComponent<PixelFloatingParticle>();
            fx.lifetime = life;
            fx.riseSpeed = rise;
            fx.swayAmplitude = UnityEngine.Random.Range(0.14f, 0.30f);
        }

        private void ShowToast(string cnText)
        {
            if (toastHintText != null)
            {
                toastHintText.text = cnText;
                _toastTimer = 3.6f;
            }
#if UNITY_WEBGL && !UNITY_EDITOR
            DualCity_ShowToast(cnText);
#endif
        }

        private void UpdateToastTimer()
        {
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.deltaTime;
                if (_toastTimer <= 0f) RefreshDefaultHintText();
            }
        }

        // ===== CLOUDFLARE TWO-PHONE SYNC BRIDGE =====
        private void PublishSyncEvent(bool includeMyState, bool plane = false, bool poke = false)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            bool isHz = _myRole == CityRole.Hangzhou;
            string roleStr = isHz ? "hz" : "sg";
            int sc = isHz ? (int)_hzScene : (int)_sgScene;
            int st = isHz ? (int)_hzState : (int)_sgState;
            string json = includeMyState
                ? $"{{\"role\":\"{roleStr}\",\"scene\":{sc},\"state\":{st},\"plane\":{(plane ? "true" : "false")},\"poke\":{(poke ? "true" : "false")}}}"
                : $"{{\"role\":\"{roleStr}\",\"plane\":{(plane ? "true" : "false")},\"poke\":{(poke ? "true" : "false")}}}";
            DualCity_PublishSyncEvent(json);
#endif
        }

        public void ApplyRemoteSyncJson(string jsonStr)
        {
            if (string.IsNullOrWhiteSpace(jsonStr)) return;
            try
            {
                var p = JsonUtility.FromJson<RemoteSyncPayload>(jsonStr);
                if (p == null) return;

                if (!string.IsNullOrEmpty(p.noteText)) _latestNote = p.noteText;

                EnsureDailyStatsToday();
                bool statsChanged = false;
                if (p.planeCount >= 0 && p.planeCount != _dailyPlaneCount)
                {
                    _dailyPlaneCount = p.planeCount;
                    statsChanged = true;
                }
                if (p.pokeCount >= 0 && p.pokeCount != _dailyPokeCount)
                {
                    _dailyPokeCount = p.pokeCount;
                    statsChanged = true;
                }
                if (statsChanged)
                {
                    SaveDailyStats();
                    if (_toastTimer <= 0f) RefreshDefaultHintText();
                }

                if (p.partnerRole == "hz" && _myRole == CityRole.Singapore)
                {
                    bool changed = false;
                    if (p.partnerScene >= 0 && p.partnerScene <= 2 && (int)_hzScene != p.partnerScene)
                    {
                        _hzScene = (HzScene)p.partnerScene;
                        changed = true;
                    }
                    if (p.partnerState >= 0 && p.partnerState <= 5 && (int)_hzState != p.partnerState)
                    {
                        _hzState = (HzState)p.partnerState;
                        changed = true;
                    }
                    if (changed) ApplyHangzhouVisuals();
                }
                else if (p.partnerRole == "sg" && _myRole == CityRole.Hangzhou)
                {
                    bool changed = false;
                    if (p.partnerScene >= 0 && p.partnerScene <= 2 && (int)_sgScene != p.partnerScene)
                    {
                        _sgScene = (SgScene)p.partnerScene;
                        changed = true;
                    }
                    if (p.partnerState >= 0 && p.partnerState <= 5 && (int)_sgState != p.partnerState)
                    {
                        _sgState = (SgState)p.partnerState;
                        changed = true;
                    }
                    if (changed) ApplySingaporeVisuals();
                }

                if (p.triggerPlaneFrom == "hz") BeginPaperPlaneFlight(hzToSg: true, publishSync: false);
                else if (p.triggerPlaneFrom == "sg") BeginPaperPlaneFlight(hzToSg: false, publishSync: false);

                if (p.triggerPokeFrom == "hz") LaunchCrossCityPoke(fromHzToSg: true, publishSync: false);
                else if (p.triggerPokeFrom == "sg") LaunchCrossCityPoke(fromHzToSg: false, publishSync: false);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[BotHome] ApplyRemoteSyncJson error: " + ex.Message);
            }
        }

        // ===== CLEAN 3-BUTTON WARM DOCK ACTIONS (场景 / 放纸飞机 / 互动) =====
        public void LaunchPaperPlane()
        {
            BeginPaperPlaneFlight(_myRole == CityRole.Hangzhou, publishSync: true);
        }

        public void OpenDailyHub()
        {
            CloseScenePanel();
#if UNITY_WEBGL && !UNITY_EDITOR
            DualCity_OpenFeatureModal("daily", (int)_myRole);
#else
            OnNoteSubmitted(_myRole == CityRole.Hangzhou ? "杭州想你啦~" : "新加坡想你啦~");
#endif
        }

        public void OpenNoteInput()
        {
            bool isHz = _myRole == CityRole.Hangzhou;
            string modalTitle = isHz ? "给新加坡的 TA 贴便利贴" : "给杭州的 TA 贴便利贴";
#if UNITY_WEBGL && !UNITY_EDITOR
            DualCity_OpenNoteInput(gameObject.name, nameof(OnNoteSubmitted), _latestNote, modalTitle);
#else
            OnNoteSubmitted(isHz ? "杭州想你啦~" : "新加坡想你啦~");
#endif
        }

        public void OnNoteSubmitted(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            _latestNote = text.Trim();
            bool isHz = _myRole == CityRole.Hangzhou;
            LaunchCrossCityPoke(fromHzToSg: isHz, publishSync: false);
            ShowToast((isHz ? "杭州便利贴 → 新加坡：" : "新加坡便利贴 → 杭州：") + _latestNote);
        }
    }
}
