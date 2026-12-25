using System;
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
    public enum HzState { Idle = 0, Bed = 1, PC = 2, Work = 3, Gym = 4 }

    public enum SgScene { Home = 0, School = 1, Outdoor = 2 }
    public enum SgState { Idle = 0, Bed = 1, Work = 2, Park = 3, Street = 4 }

    public enum CharPoseFrame { Base = 0, Throw = 1, Happy = 2 }

    [Serializable]
    public struct SceneIllustrationPreset
    {
        public bool isOutdoor;          // Outdoor: no window hole, rain renders in front of scene; Indoor: rain physically behind walls!
        public Sprite skySprite;        // Layer 0: pure exterior sky/scenery behind opaque house walls (Lights ON)
        public Sprite skyDarkSprite;    // Layer 0: pure exterior sky/scenery behind opaque house walls (Lights OFF)
        public Sprite artSprite;        // Layer 2: opaque room & character with REAL Alpha=0 transparent window cutout (Lights ON)
        public Sprite darkSprite;       // Layer 2: opaque dark room & character with REAL Alpha=0 window cutout (Lights OFF)
        public Sprite throwSprite;      // Layer 2: Paper Plane Throw keyframe (ONLY used when launching paper plane!)
        public Sprite throwDarkSprite;
        public Sprite happySprite;      // Layer 2: Pure Happy Smile/Wave keyframe (NO paper plane! Ordinary tap/poke/receive)
        public Sprite happyDarkSprite;
        public Sprite blinkSprite;      // Tiny pixel-locked eye-blink patch (Lit)
        public Sprite blinkDarkSprite;  // Tiny pixel-locked eye-blink patch (Dark)
        public Vector2 blinkNormPos;    // Exact normalized center of eye-blink patch on 960x720 card
        public Vector2 charNormPos;     // (0..1, 0..1) hitbox & plane/particle anchor on card
        public Vector2 bubbleNormPos;   // where heart speech bubble pops
        public Rect windowNormRect;     // Window bounding rect (uMin, vMin, w, h) for rain/cloud behind walls
        public Vector2 glowNormPos;     // Living-room ambient light source (monitor, smartphone, lamp)
        public float glowScale;         // World scale of soft breathing glow
        public Color glowColorLit;      // Subtle tint when lights ON (alpha=0 disables)
        public Color glowColorDark;     // Subtle tint when lights OFF (alpha=0 disables)
        public bool hasSteam;           // Rising hot coffee/tea steam wisp
        public Vector2 steamNormPos;    // Normalized coffee mug position
    }

    [Serializable]
    internal class RemoteSyncPayload
    {
        public string partnerRole;
        public int partnerScene = -1;
        public int partnerState = -1;
        public int partnerLampOn = -1;
        public string triggerPlaneFrom;
        public string triggerPokeFrom;
        public string noteText;
    }

    public class DualCityPixelController : MonoBehaviour
    {
        private const string PrefKeyRole = "DualCity_DeviceRole";
        private const string PrefKeyHzScene = "DualCity_HzScene";
        private const string PrefKeyHzState = "DualCity_HzState";
        private const string PrefKeySgScene = "DualCity_SgScene";
        private const string PrefKeySgState = "DualCity_SgState";
        private const string PrefKeyLast1314Date = "DualCity_Last1314Date";

        public const float CardWorldW = 360f / 26f;
        public const float CardWorldH = 270f / 26f;

        // Permanently seamlessly joined dual-city framing
        public const float HzRoomY = 5.0423f;
        public const float SgRoomY = -5.3423f;

        // Non-overlapping sorting orders so HZ & SG true physical depth layers NEVER interfere!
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

        [Header("Card Containers (Seamlessly Joined)")]
        public Transform hangzhouRoom;
        public Transform singaporeRoom;
        public Transform seamHeart;

        [Header("Hangzhou True Multi-Layer Renderers & Presets")]
        public SpriteRenderer hzSkyRenderer;   // Layer 0 (Physically BEHIND walls!)
        public SpriteRenderer hzRoomRenderer;  // Layer 2 (Opaque room/char with REAL Alpha=0 window cutout!)
        public SpriteRenderer hzBlinkRenderer; // Pixel-locked subtle eye blink overlay
        public SpriteRenderer hzGlowRenderer;  // Soft monitor/phone/lamp breathing glow
        public Transform hzWindowClouds;       // Layer 0.5 drifting clouds physically behind window walls
        public Transform hzSteamGroup;         // Rising hot coffee steam wisps
        public Transform hzMotesGroup;         // Gentle floating ambient dust motes / fireflies
        public SceneIllustrationPreset hzHomeIdle;
        public SceneIllustrationPreset hzHomeBed;
        public SceneIllustrationPreset hzHomePc;
        public SceneIllustrationPreset hzOfficeWork;
        public SceneIllustrationPreset hzOfficeGym;
        public SceneIllustrationPreset hzOutdoor;

        [Header("Singapore True Multi-Layer Renderers & Presets")]
        public SpriteRenderer sgSkyRenderer;   // Layer 0 (Physically BEHIND walls!)
        public SpriteRenderer sgRoomRenderer;  // Layer 2 (Opaque room/char with REAL Alpha=0 window cutout!)
        public SpriteRenderer sgBlinkRenderer; // Pixel-locked subtle eye blink overlay
        public SpriteRenderer sgGlowRenderer;  // Soft phone/lamp breathing glow
        public Transform sgWindowClouds;       // Layer 0.5 drifting twilight clouds behind walls
        public Transform sgSteamGroup;         // Subtle ambient wisp group
        public Transform sgMotesGroup;         // Gentle floating ambient dust motes / fireflies
        public SceneIllustrationPreset sgHomeIdle;
        public SceneIllustrationPreset sgHomeBed;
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
        [Tooltip("Tick in Inspector during Play Mode to test window-behind-wall rain even on sunny days")]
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
        public Text lampButtonLabel;
        public GameObject rolePickerPanel;

        [Header("Scene & State Switcher Panel")]
        public GameObject scenePanel;
        public Text scenePanelTitle;
        public Button[] sceneChoiceButtons = new Button[3];
        public Text[] sceneChoiceLabels = new Text[3];
        public Button[] stateChoiceButtons = new Button[3];
        public Text[] stateChoiceLabels = new Text[3];
        public Text stateHintText;

        private Camera _cam;
        private CityRole _myRole = CityRole.Hangzhou;
        private HzScene _hzScene = HzScene.Home;
        private HzState _hzState = HzState.Idle;
        private SgScene _sgScene = SgScene.Home;
        private SgState _sgState = SgState.Idle;

        private SceneIllustrationPreset _activeHzPreset;
        private SceneIllustrationPreset _activeSgPreset;

        private bool _hzLightsOn = true;
        private bool _sgLightsOn = true;

        // Clean Frame-by-Frame Action Timeline
        private CharPoseFrame _hzPoseFrame = CharPoseFrame.Base;
        private float _hzPoseTimer;
        private CharPoseFrame _hzNextPoseFrame = CharPoseFrame.Base;
        private float _hzNextPoseDur;

        private CharPoseFrame _sgPoseFrame = CharPoseFrame.Base;
        private float _sgPoseTimer;
        private CharPoseFrame _sgNextPoseFrame = CharPoseFrame.Base;
        private float _sgNextPoseDur;

        // Natural Human Eye-Blink State Machine (independent organic cadence per character!)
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

        // Upgraded 3-Stage Paper Plane Choreography (wind-up -> curved glide + seam boost -> joyful catch!)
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

        private static readonly Color ColBtnActiveHz = new Color(0.95f, 0.54f, 0.60f, 1f);
        private static readonly Color ColBtnActiveSg = new Color(0.40f, 0.78f, 0.76f, 1f);
        private static readonly Color ColBtnIdle = new Color(0.74f, 0.72f, 0.86f, 1f);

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
            if (scenePanel != null) scenePanel.SetActive(false);

            LoadSavedScenesAndStates();
            InitializeDeviceRole();
            ApplyHangzhouVisuals();
            ApplySingaporeVisuals();
            UpdateStatusBar();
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

        private void LoadSavedScenesAndStates()
        {
            _hzScene = (HzScene)Mathf.Clamp(PlayerPrefs.GetInt(PrefKeyHzScene, 0), 0, 2);
            _hzState = (HzState)Mathf.Clamp(PlayerPrefs.GetInt(PrefKeyHzState, 0), 0, 4);
            _sgScene = (SgScene)Mathf.Clamp(PlayerPrefs.GetInt(PrefKeySgScene, 0), 0, 2);
            _sgState = (SgState)Mathf.Clamp(PlayerPrefs.GetInt(PrefKeySgState, 0), 0, 4);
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
            if (_hzScene == HzScene.Home && _hzState != HzState.Idle && _hzState != HzState.Bed && _hzState != HzState.PC)
                _hzState = HzState.Idle;
            if (_hzScene == HzScene.Office && _hzState != HzState.Work && _hzState != HzState.Gym)
                _hzState = HzState.Work;

            if (_sgScene == SgScene.Home && _sgState != SgState.Idle && _sgState != SgState.Bed)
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
                Debug.LogWarning("[DualCity] URL role read skipped: " + ex.Message);
            }
#endif
            if (PlayerPrefs.HasKey(PrefKeyRole))
            {
                CityRole saved = (CityRole)Mathf.Clamp(PlayerPrefs.GetInt(PrefKeyRole, 0), 0, 1);
                ApplyRole(saved, savePref: false, showGreeting: true);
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
                return _hzState == HzState.Bed ? hzHomeBed : (_hzState == HzState.PC ? hzHomePc : hzHomeIdle);
            if (_hzScene == HzScene.Office)
                return _hzState == HzState.Gym ? hzOfficeGym : hzOfficeWork;
            return hzOutdoor;
        }

        private SceneIllustrationPreset ResolveSgPreset()
        {
            if (_sgScene == SgScene.Home)
                return _sgState == SgState.Bed ? sgHomeBed : sgHomeIdle;
            if (_sgScene == SgScene.School)
                return sgSchoolWork;
            return _sgState == SgState.Street ? sgOutdoorStreet : sgOutdoorPark;
        }

        private static Sprite ResolveRoomSprite(SceneIllustrationPreset preset, bool lightsOn, CharPoseFrame frame)
        {
            if (frame == CharPoseFrame.Throw)
            {
                Sprite s = lightsOn ? preset.throwSprite : (preset.throwDarkSprite != null ? preset.throwDarkSprite : preset.throwSprite);
                if (s != null) return s;
            }
            else if (frame == CharPoseFrame.Happy)
            {
                Sprite s = lightsOn ? preset.happySprite : (preset.happyDarkSprite != null ? preset.happyDarkSprite : preset.happySprite);
                if (s != null) return s;
            }

            return (!lightsOn && preset.darkSprite != null) ? preset.darkSprite : preset.artSprite;
        }

        private static Sprite ResolveSkySprite(SceneIllustrationPreset preset, bool lightsOn)
        {
            if (preset.isOutdoor || preset.skySprite == null) return null;
            return (!lightsOn && preset.skyDarkSprite != null) ? preset.skyDarkSprite : preset.skySprite;
        }

        private static Sprite ResolveBlinkSprite(SceneIllustrationPreset preset, bool lightsOn)
        {
            return (!lightsOn && preset.blinkDarkSprite != null) ? preset.blinkDarkSprite : preset.blinkSprite;
        }

        private void ApplyHangzhouVisuals()
        {
            SanitizeStates();
            var next = ResolveHzPreset();
            _activeHzPreset = next;

            if (hzSkyRenderer != null)
            {
                Sprite sky = ResolveSkySprite(next, _hzLightsOn);
                hzSkyRenderer.sprite = sky;
                hzSkyRenderer.gameObject.SetActive(sky != null);
            }

            if (hzRoomRenderer != null)
            {
                hzRoomRenderer.sprite = ResolveRoomSprite(next, _hzLightsOn, _hzPoseFrame);
                hzRoomRenderer.color = Color.white;
            }

            if (hzBlinkRenderer != null)
            {
                hzBlinkRenderer.sprite = ResolveBlinkSprite(next, _hzLightsOn);
                hzBlinkRenderer.transform.localPosition = NormToCardLocal(next.blinkNormPos);
                hzBlinkRenderer.gameObject.SetActive(false);
            }

            ConfigureAmbientFxForCard(hzGlowRenderer, hzWindowClouds, hzSteamGroup, hzMotesGroup, next, _hzLightsOn);

            if (hzCharAnchor != null) hzCharAnchor.localPosition = NormToCardLocal(next.charNormPos);
            if (hzHeartBubble != null)
            {
                _hzBubbleBasePos = NormToCardLocal(next.bubbleNormPos);
                hzHeartBubble.transform.localPosition = _hzBubbleBasePos;
            }

            ConfigureDepthOccludedRain(hzRainGroup, next, next.isOutdoor ? HzRainOutdoorOrder : HzRainIndoorOrder);
            ApplyWeatherToSkyAndRain(hzSkyRenderer, hzRoomRenderer, hzRainGroup, next, _hzWeather);
            UpdateLampButtonText();
            UpdateStatusBar();
        }

        private void ApplySingaporeVisuals()
        {
            SanitizeStates();
            var next = ResolveSgPreset();
            _activeSgPreset = next;

            if (sgSkyRenderer != null)
            {
                Sprite sky = ResolveSkySprite(next, _sgLightsOn);
                sgSkyRenderer.sprite = sky;
                sgSkyRenderer.gameObject.SetActive(sky != null);
            }

            if (sgRoomRenderer != null)
            {
                sgRoomRenderer.sprite = ResolveRoomSprite(next, _sgLightsOn, _sgPoseFrame);
                sgRoomRenderer.color = Color.white;
            }

            if (sgBlinkRenderer != null)
            {
                sgBlinkRenderer.sprite = ResolveBlinkSprite(next, _sgLightsOn);
                sgBlinkRenderer.transform.localPosition = NormToCardLocal(next.blinkNormPos);
                sgBlinkRenderer.gameObject.SetActive(false);
            }

            ConfigureAmbientFxForCard(sgGlowRenderer, sgWindowClouds, sgSteamGroup, sgMotesGroup, next, _sgLightsOn);

            if (sgCharAnchor != null) sgCharAnchor.localPosition = NormToCardLocal(next.charNormPos);
            if (sgHeartBubble != null)
            {
                _sgBubbleBasePos = NormToCardLocal(next.bubbleNormPos);
                sgHeartBubble.transform.localPosition = _sgBubbleBasePos;
            }

            ConfigureDepthOccludedRain(sgRainGroup, next, next.isOutdoor ? SgRainOutdoorOrder : SgRainIndoorOrder);
            ApplyWeatherToSkyAndRain(sgSkyRenderer, sgRoomRenderer, sgRainGroup, next, _sgWeather);
            UpdateLampButtonText();
            UpdateStatusBar();
        }

        private static void ConfigureAmbientFxForCard(
            SpriteRenderer glowSr,
            Transform cloudsRoot,
            Transform steamRoot,
            Transform motesRoot,
            SceneIllustrationPreset preset,
            bool lightsOn)
        {
            if (glowSr != null)
            {
                Color c = lightsOn ? preset.glowColorLit : preset.glowColorDark;
                bool active = c.a > 0.01f && preset.glowScale > 0.01f;
                glowSr.gameObject.SetActive(active);
                if (active)
                {
                    glowSr.transform.localPosition = NormToCardLocal(preset.glowNormPos);
                    glowSr.transform.localScale = Vector3.one * preset.glowScale;
                    glowSr.color = c;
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
                steamRoot.gameObject.SetActive(preset.hasSteam);
                if (preset.hasSteam)
                {
                    steamRoot.localPosition = NormToCardLocal(preset.steamNormPos);
                }
            }

            if (motesRoot != null)
            {
                motesRoot.gameObject.SetActive(lightsOn || preset.isOutdoor);
            }
        }

        private void SetHzActionSequence(CharPoseFrame firstFrame, float firstDur, CharPoseFrame secondFrame = CharPoseFrame.Base, float secondDur = 0f)
        {
            _hzPoseFrame = firstFrame;
            _hzPoseTimer = firstDur;
            _hzNextPoseFrame = secondFrame;
            _hzNextPoseDur = secondDur;
            if (hzBlinkRenderer != null) hzBlinkRenderer.gameObject.SetActive(false);
            if (hzRoomRenderer != null)
                hzRoomRenderer.sprite = ResolveRoomSprite(_activeHzPreset, _hzLightsOn, _hzPoseFrame);
        }

        private void SetSgActionSequence(CharPoseFrame firstFrame, float firstDur, CharPoseFrame secondFrame = CharPoseFrame.Base, float secondDur = 0f)
        {
            _sgPoseFrame = firstFrame;
            _sgPoseTimer = firstDur;
            _sgNextPoseFrame = secondFrame;
            _sgNextPoseDur = secondDur;
            if (sgBlinkRenderer != null) sgBlinkRenderer.gameObject.SetActive(false);
            if (sgRoomRenderer != null)
                sgRoomRenderer.sprite = ResolveRoomSprite(_activeSgPreset, _sgLightsOn, _sgPoseFrame);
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
                    else
                    {
                        _hzPoseFrame = CharPoseFrame.Base;
                    }
                    if (hzRoomRenderer != null)
                        hzRoomRenderer.sprite = ResolveRoomSprite(_activeHzPreset, _hzLightsOn, _hzPoseFrame);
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
                    else
                    {
                        _sgPoseFrame = CharPoseFrame.Base;
                    }
                    if (sgRoomRenderer != null)
                        sgRoomRenderer.sprite = ResolveRoomSprite(_activeSgPreset, _sgLightsOn, _sgPoseFrame);
                }
            }
        }

        private void UpdateNaturalEyeBlinks()
        {
            StepCharacterBlink(hzBlinkRenderer, _hzPoseFrame, ref _hzBlinkWait, ref _hzBlinkOpenTimer, ref _hzDoubleBlinkPending);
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
                    else
                    {
                        waitTimer = UnityEngine.Random.Range(2.8f, 5.6f);
                    }
                }
                return;
            }

            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
            {
                blinkSr.gameObject.SetActive(true);
                closedTimer = UnityEngine.Random.Range(0.11f, 0.15f);
                if (!doublePending && UnityEngine.Random.value < 0.22f)
                {
                    doublePending = true;
                }
            }
        }

        private void AnimateLivingRoomMicroFx()
        {
            float t = Time.time;

            // 1. Soft breathing screen / phone / lamp glow
            PulseAmbientGlow(hzGlowRenderer, _activeHzPreset, _hzLightsOn, t, 0f);
            PulseAmbientGlow(sgGlowRenderer, _activeSgPreset, _sgLightsOn, t, 1.7f);

            // 2. Drifting exterior window clouds (Layer 0.5 — physically behind curtains & walls!)
            AnimateWindowClouds(hzWindowClouds, _activeHzPreset, _hzLightsOn, t, 0.20f);
            AnimateWindowClouds(sgWindowClouds, _activeSgPreset, _sgLightsOn, t, 0.16f);

            // 3. Rising hot coffee steam wisps
            AnimateSteamGroup(hzSteamGroup, t);
            AnimateSteamGroup(sgSteamGroup, t + 0.9f);

            // 4. Gently drifting light dust motes / evening fireflies
            AnimateMotesGroup(hzMotesGroup, _activeHzPreset.isOutdoor, t, 0f);
            AnimateMotesGroup(sgMotesGroup, _activeSgPreset.isOutdoor, t, 2.3f);
        }

        private static void PulseAmbientGlow(SpriteRenderer sr, SceneIllustrationPreset preset, bool lightsOn, float t, float phase)
        {
            if (sr == null || !sr.gameObject.activeSelf) return;
            Color baseCol = lightsOn ? preset.glowColorLit : preset.glowColorDark;
            float wave = 0.80f + 0.20f * Mathf.Sin(t * 2.1f + phase) + 0.06f * Mathf.Sin(t * 5.7f + phase);
            sr.color = new Color(baseCol.r, baseCol.g, baseCol.b, Mathf.Clamp01(baseCol.a * wave));
            float sWave = 1f + 0.045f * Mathf.Sin(t * 1.8f + phase);
            sr.transform.localScale = Vector3.one * (preset.glowScale * sWave);
        }

        private static void AnimateWindowClouds(Transform cloudsRoot, SceneIllustrationPreset preset, bool lightsOn, float t, float speed)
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
                    float alpha = lightsOn ? 0.34f : 0.17f;
                    sr.color = new Color(0.92f, 0.96f, 1f, alpha);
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
                if (sr != null)
                {
                    float fade = Mathf.Sin(cyc * Mathf.PI);
                    sr.color = new Color(1f, 0.98f, 0.94f, fade * 0.48f);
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
                        : new Color(1f, 0.95f, 0.80f, twinkle * 0.34f);
                }
            }
        }

        private static void ConfigureDepthOccludedRain(GameObject rainGroup, SceneIllustrationPreset preset, int sortingOrder)
        {
            if (rainGroup == null) return;

            Rect normRect = preset.windowNormRect;
            if (normRect.width <= 0.01f || normRect.height <= 0.01f)
            {
                normRect = new Rect(0f, 0f, 1f, 1f);
            }

            Vector2 centerNorm = new Vector2(normRect.x + normRect.width * 0.5f, normRect.y + normRect.height * 0.5f);
            Vector3 centerLocal = NormToCardLocal(centerNorm);
            Vector3 worldSize = new Vector3(normRect.width * CardWorldW, normRect.height * CardWorldH, 1f);

            rainGroup.transform.localPosition = centerLocal;
            float halfW = worldSize.x * 0.5f;
            float halfH = worldSize.y * 0.5f;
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
                if (isRaining)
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

        // ===== SCENE & STATE SWITCHER PANEL =====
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
                ShowToast($"HZ: {GetHzLabel()}", $"杭州已切换: {GetHzLabelCn()}");
            }
            else
            {
                _sgScene = (SgScene)Mathf.Clamp(index, 0, 2);
                _sgPoseFrame = CharPoseFrame.Base;
                SanitizeStates();
                SaveScenesAndStates();
                ApplySingaporeVisuals();
                ShowToast($"SG: {GetSgLabel()}", $"新加坡已切换: {GetSgLabelCn()}");
            }
            PublishSyncEvent(includeMyState: true);
            RefreshScenePanelUI();
        }

        public void OnClickStateChoice(int index)
        {
            if (_myRole == CityRole.Hangzhou)
            {
                if (_hzScene == HzScene.Home)
                    _hzState = index == 0 ? HzState.Idle : (index == 1 ? HzState.Bed : HzState.PC);
                else if (_hzScene == HzScene.Office)
                    _hzState = index == 0 ? HzState.Work : HzState.Gym;

                _hzPoseFrame = CharPoseFrame.Base;
                SaveScenesAndStates();
                ApplyHangzhouVisuals();
                TriggerHzBubble(0.95f);
                ShowToast($"HZ: {GetHzLabel()}", $"杭州状态: {GetHzLabelCn()}");
            }
            else
            {
                if (_sgScene == SgScene.Home)
                    _sgState = index == 0 ? SgState.Idle : SgState.Bed;
                else if (_sgScene == SgScene.School)
                    _sgState = SgState.Work;
                else if (_sgScene == SgScene.Outdoor)
                    _sgState = index == 0 ? SgState.Park : SgState.Street;

                _sgPoseFrame = CharPoseFrame.Base;
                SaveScenesAndStates();
                ApplySingaporeVisuals();
                TriggerSgBubble(0.95f);
                ShowToast($"SG: {GetSgLabel()}", $"新加坡状态: {GetSgLabelCn()}");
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
                scenePanelTitle.text = isHz ? "Hangzhou · Scene & State" : "Singapore · Scene & State";

            string[] scNames = isHz ? new[] { "Home", "Office", "Outdoor" } : new[] { "Home", "School", "Outdoor" };
            int activeScene = isHz ? (int)_hzScene : (int)_sgScene;
            for (int i = 0; i < 3; i++)
            {
                if (sceneChoiceButtons[i] != null)
                {
                    sceneChoiceButtons[i].gameObject.SetActive(true);
                    sceneChoiceButtons[i].image.color = (i == activeScene) ? activeCol : ColBtnIdle;
                }
                if (sceneChoiceLabels[i] != null) sceneChoiceLabels[i].text = scNames[i];
            }

            string[] stNames;
            int activeState;
            string hint = "";

            if (isHz)
            {
                if (_hzScene == HzScene.Home)
                {
                    stNames = new[] { "Idle", "Bed", "PC" };
                    activeState = _hzState == HzState.Idle ? 0 : (_hzState == HzState.Bed ? 1 : 2);
                }
                else if (_hzScene == HzScene.Office)
                {
                    stNames = new[] { "Work", "Gym" };
                    activeState = _hzState == HzState.Work ? 0 : 1;
                }
                else
                {
                    stNames = new string[0];
                    activeState = -1;
                    hint = "West Lake Evening Stroll";
                }
            }
            else
            {
                if (_sgScene == SgScene.Home)
                {
                    stNames = new[] { "Idle", "Bed" };
                    activeState = _sgState == SgState.Idle ? 0 : 1;
                }
                else if (_sgScene == SgScene.School)
                {
                    stNames = new[] { "Work" };
                    activeState = 0;
                    hint = "Singapore Campus Library";
                }
                else
                {
                    stNames = new[] { "Park", "Street" };
                    activeState = _sgState == SgState.Park ? 0 : 1;
                    hint = "Gardens by the Bay / Peranakan Street";
                }
            }

            for (int i = 0; i < 3; i++)
            {
                bool show = i < stNames.Length;
                if (stateChoiceButtons[i] != null)
                {
                    stateChoiceButtons[i].gameObject.SetActive(show);
                    if (show) stateChoiceButtons[i].image.color = (i == activeState) ? activeCol : ColBtnIdle;
                }
                if (show && stateChoiceLabels[i] != null) stateChoiceLabels[i].text = stNames[i];
            }

            if (stateHintText != null)
            {
                stateHintText.gameObject.SetActive(!string.IsNullOrEmpty(hint));
                stateHintText.text = hint;
            }
        }

        private string GetHzLabel() => _hzScene switch
        {
            HzScene.Home => $"Home·{_hzState}",
            HzScene.Office => $"Office·{_hzState}",
            _ => "WestLake"
        };

        private string GetHzLabelCn() => _hzScene switch
        {
            HzScene.Home => _hzState == HzState.Bed ? "家·躺床刷手机" : (_hzState == HzState.PC ? "家·看电脑" : "家·待机"),
            HzScene.Office => _hzState == HzState.Gym ? "公司·健身举铁" : "公司·工作",
            _ => "户外·西湖漫步"
        };

        private string GetSgLabel() => _sgScene switch
        {
            SgScene.Home => $"Home·{_sgState}",
            SgScene.School => "School·Work",
            _ => _sgState == SgState.Street ? "Street" : "Park"
        };

        private string GetSgLabelCn() => _sgScene switch
        {
            SgScene.Home => _sgState == SgState.Bed ? "家·躺床刷手机" : "家·待机",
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
            if (roleSwitchLabel != null) roleSwitchLabel.text = isHz ? "ME:HZ" : "ME:SG";
            if (planeButtonLabel != null) planeButtonLabel.text = isHz ? "To SG" : "To HZ";
            UpdateLampButtonText();

            if (showGreeting)
            {
                ShowToast(
                    isHz ? $"ME: Hangzhou ({GetHzLabel()})" : $"ME: Singapore ({GetSgLabel()})",
                    isHz ? $"当前身份: 杭州 ({GetHzLabelCn()})" : $"当前身份: 新加坡 ({GetSgLabelCn()})"
                );
            }
        }

        private void UpdateLampButtonText()
        {
            if (lampButtonLabel == null) return;
            bool myOn = _myRole == CityRole.Hangzhou ? _hzLightsOn : _sgLightsOn;
            lampButtonLabel.text = myOn ? "Light:ON" : "Light:OFF";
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
            string hzW = _hzWeather.valid ? $"{Mathf.RoundToInt(_hzWeather.temperatureC)}C{(_hzWeather.IsRaining ? " Rain" : "")} " : "";
            string sgW = _sgWeather.valid ? $"{Mathf.RoundToInt(_sgWeather.temperatureC)}C{(_sgWeather.IsRaining ? " Rain" : "")} " : "";
            topStatusText.text = $"HZ {hzW}{GetHzLabel()} · SG {sgW}{GetSgLabel()}";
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

            ShowToast("13:14 Heartbeat Moment! HZ <-> SG", "💕 13:14 心动时刻！杭州 ↔ 新加坡同一秒想你~");
#if UNITY_WEBGL && !UNITY_EDITOR
            if (openWebCard)
            {
                DualCity_TriggerWeb1314Banner("");
            }
#endif
        }

        // Callable via Unity SendMessage from index.html
        public void Trigger1314CelebrationFromWeb(string _unused)
        {
            Trigger1314Celebration(openWebCard: false);
        }

        // Callable via Unity SendMessage when Daily Question unlocks!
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
            float targetHalfHeight = 15.10f;
            float minHalfWidth = 7.12f;
            float sizeByWidth = minHalfWidth / Mathf.Max(0.25f, aspect);
            _cam.orthographicSize = Mathf.Max(targetHalfHeight, sizeByWidth);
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

            // Ordinary clicks ALWAYS play pure Smile/Wave reaction (NEVER holding a paper airplane!)
            if (n.Contains("HZ_CharAnchor"))
            {
                if (isHzDevice)
                {
                    SetHzActionSequence(CharPoseFrame.Happy, 1.35f);
                    TriggerHzBubble(1.4f);
                    SpawnJoyBurst(hzCharAnchor.position, 4);
                    ShowToast($"HZ ({GetHzLabel()}) waved!", $"你在杭州 ({GetHzLabelCn()}) 开心地挥了挥手~");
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
                    SetSgActionSequence(CharPoseFrame.Happy, 1.35f);
                    TriggerSgBubble(1.4f);
                    SpawnJoyBurst(sgCharAnchor.position, 4);
                    ShowToast($"SG ({GetSgLabel()}) waved!", $"你在新加坡 ({GetSgLabelCn()}) 开心地挥了挥手~");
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

            ShowToast(
                fromHzToSg ? $"Poked SG ({GetSgLabel()}) <3" : $"Poked HZ ({GetHzLabel()}) <3",
                fromHzToSg ? $"跨过 3,580 km 戳了戳正在 {GetSgLabelCn()} 的 TA!" : $"跨过 3,580 km 戳了戳正在 {GetHzLabelCn()} 的 TA!"
            );
        }

        private void AnimatePokeHeart()
        {
            if (!_pokeHeartFlying || _pokeHeartObj == null || hzCharAnchor == null || sgCharAnchor == null) return;

            _pokeT += Time.deltaTime * 1.45f;
            Vector3 startPos = (_pokeHzToSg ? hzCharAnchor : sgCharAnchor).position;
            Vector3 endPos = (_pokeHzToSg ? sgCharAnchor : hzCharAnchor).position;
            Vector3 midPos = (startPos + endPos) * 0.5f + new Vector3(_pokeHzToSg ? -2.2f : 2.2f, 0.2f, 0f);

            float t = Mathf.Clamp01(_pokeT);
            _pokeHeartObj.transform.position = QuadBezier(startPos, midPos, endPos, t);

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
                SpawnJoyBurst(endPos, 6);
            }
        }

        private void BeginPaperPlaneFlight(bool hzToSg, bool publishSync)
        {
            if (paperPlane == null) return;
            _planeHzToSg = hzToSg;
            _planeWindup = true;
            _planeWindupTimer = 0.24f;
            _planeFlying = false;
            _planeT = 0f;
            _planeTrailTimer = 0f;
            _planeTrailStep = 0;
            _planeSeamBoosted = false;
            paperPlane.gameObject.SetActive(false);

            // Stage 1: Wind-up Throw keyframe + anticipation whoosh -> smoothly transitions to Happy wave!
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

            ShowToast(
                _planeHzToSg ? $"Plane: {GetHzLabel()} -> SG!" : $"Plane: {GetSgLabel()} -> HZ!",
                _planeHzToSg ? $"正在从杭州 ({GetHzLabelCn()}) 放飞纸飞机..." : $"正在从新加坡 ({GetSgLabelCn()}) 放飞纸飞机..."
            );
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
            // Smooth ease-in-out + delicate glide flutter
            float easedT = t * t * (3f - 2f * t);
            Vector3 pos = QuadBezier(startPos, midPos, endPos, easedT);
            pos.x += Mathf.Sin(t * Mathf.PI * 3f) * 0.14f;
            Vector3 nextPos = QuadBezier(startPos, midPos, endPos, Mathf.Clamp01(easedT + 0.03f));
            paperPlane.position = pos;

            Vector2 dir = (nextPos - pos).normalized;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 45f;
            paperPlane.rotation = Quaternion.Euler(0f, 0f, angle);
            float scaleArc = 0.92f + Mathf.Sin(t * Mathf.PI) * 0.34f;
            paperPlane.localScale = Vector3.one * scaleArc;

            // Crossing the center seam heart triggers a golden heart flare!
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
                Sprite trailSpr = (_planeTrailStep % 2 == 0 && sparkleFxSprite != null)
                    ? sparkleFxSprite
                    : heartParticleSprite;
                SpawnFloatingSprite(trailSpr, pos, 0.82f, 0.82f, 0.85f);
            }

            if (_planeT >= 1f)
            {
                _planeFlying = false;
                paperPlane.gameObject.SetActive(false);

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

                SpawnJoyBurst(endPos, isGym ? 7 : 6);
                SpawnGoldBurst(endPos, 3);

                string en = isBed ? "Plane landed softly by TA's pillow!"
                    : (isDesk ? "Plane landed right on TA's desk!"
                    : (isGym ? "Plane flew into the gym! Energized!"
                    : (isOut ? "Plane glided through the evening breeze to TA!"
                    : (_planeHzToSg ? "Plane arrived in Singapore!" : "Plane arrived in Hangzhou!"))));

                string cn = isBed ? "纸飞机轻落床头，正在床上刷手机的 TA 开心挥手收到啦!"
                    : (isDesk ? "纸飞机稳稳落到电脑桌前，忙碌的 TA 惊喜回头挥手啦!"
                    : (isGym ? "纸飞机飞进健身房，正在举铁的 TA 瞬间充满电!"
                    : (isOut ? (_planeHzToSg ? $"纸飞机乘着晚风飞到 {GetSgLabelCn()} 的 TA 手里!" : "纸飞机乘着西湖晚风飞到散步的 TA 手里!")
                    : (_planeHzToSg ? "纸飞机飞进了新加坡小窝，TA 开心挥手收到啦!" : "纸飞机飞回了杭州小窝，TA 开心挥手收到啦!"))));

                ShowToast(en, cn);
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
            {
                SpawnFloatingSprite(whooshFxSprite, worldPos + new Vector3(0.25f, 0.35f, 0f), 1.35f, 0.52f, 0.65f);
            }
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

        private void ShowToast(string desktopText, string cnWebText)
        {
            if (toastHintText != null)
            {
                toastHintText.text = desktopText;
                _toastTimer = 3.8f;
            }
#if UNITY_WEBGL && !UNITY_EDITOR
            DualCity_ShowToast(cnWebText);
#endif
        }

        private void UpdateToastTimer()
        {
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.deltaTime;
                if (_toastTimer <= 0f && toastHintText != null)
                {
                    toastHintText.text = _myRole == CityRole.Hangzhou
                        ? $"ME: Hangzhou ({GetHzLabel()}) · Tap Heart=13:14"
                        : $"ME: Singapore ({GetSgLabel()}) · Tap Heart=13:14";
                }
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
            string lamp = (isHz ? _hzLightsOn : _sgLightsOn) ? "true" : "false";
            string json = includeMyState
                ? $"{{\"role\":\"{roleStr}\",\"scene\":{sc},\"state\":{st},\"lampOn\":{lamp},\"plane\":{(plane ? "true" : "false")},\"poke\":{(poke ? "true" : "false")}}}"
                : $"{{\"role\":\"{roleStr}\",\"plane\":{(plane ? "true" : "false")},\"poke\":{(poke ? "true" : "false")}}}";
            DualCity_PublishSyncEvent(json);
#endif
        }

        // Called from index.html when partner phone updates Cloudflare KV state!
        public void ApplyRemoteSyncJson(string jsonStr)
        {
            if (string.IsNullOrWhiteSpace(jsonStr)) return;
            try
            {
                var p = JsonUtility.FromJson<RemoteSyncPayload>(jsonStr);
                if (p == null) return;

                if (!string.IsNullOrEmpty(p.noteText)) _latestNote = p.noteText;

                if (p.partnerRole == "hz" && _myRole == CityRole.Singapore)
                {
                    bool changed = false;
                    if (p.partnerScene >= 0 && p.partnerScene <= 2 && (int)_hzScene != p.partnerScene)
                    {
                        _hzScene = (HzScene)p.partnerScene;
                        changed = true;
                    }
                    if (p.partnerState >= 0 && p.partnerState <= 4 && (int)_hzState != p.partnerState)
                    {
                        _hzState = (HzState)p.partnerState;
                        changed = true;
                    }
                    if (p.partnerLampOn >= 0)
                    {
                        bool nextLamp = p.partnerLampOn == 1;
                        if (_hzLightsOn != nextLamp) { _hzLightsOn = nextLamp; changed = true; }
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
                    if (p.partnerState >= 0 && p.partnerState <= 4 && (int)_sgState != p.partnerState)
                    {
                        _sgState = (SgState)p.partnerState;
                        changed = true;
                    }
                    if (p.partnerLampOn >= 0)
                    {
                        bool nextLamp = p.partnerLampOn == 1;
                        if (_sgLightsOn != nextLamp) { _sgLightsOn = nextLamp; changed = true; }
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
                Debug.LogWarning("[DualCity] ApplyRemoteSyncJson error: " + ex.Message);
            }
        }

        // ===== BOTTOM 5-ICON PIXEL DOCK ACTIONS =====
        public void LaunchPaperPlane()
        {
            BeginPaperPlaneFlight(_myRole == CityRole.Hangzhou, publishSync: true);
        }

        public void ToggleMyLamp()
        {
            if (_myRole == CityRole.Hangzhou)
            {
                _hzLightsOn = !_hzLightsOn;
                ApplyHangzhouVisuals();
                ShowToast(
                    _hzLightsOn ? "Hangzhou lights ON!" : "Hangzhou lights OFF (Sleep)",
                    _hzLightsOn ? "杭州房间开灯啦!" : "杭州已关灯，晚安好梦~"
                );
            }
            else
            {
                _sgLightsOn = !_sgLightsOn;
                ApplySingaporeVisuals();
                ShowToast(
                    _sgLightsOn ? "Singapore lights ON!" : "Singapore lights OFF (Sleep)",
                    _sgLightsOn ? "新加坡房间开灯啦!" : "新加坡已关灯，晚安好梦~"
                );
            }
            PublishSyncEvent(includeMyState: true);
        }

        public void OpenDailyHub()
        {
            CloseScenePanel();
#if UNITY_WEBGL && !UNITY_EDITOR
            DualCity_OpenFeatureModal("daily", (int)_myRole);
#else
            OnNoteSubmitted(_myRole == CityRole.Hangzhou ? "Daily Q & Note (WebGL on iPhone!)" : "Daily Q & Note (WebGL on iPhone!)");
#endif
        }

        public void OpenAlarmHub()
        {
            CloseScenePanel();
#if UNITY_WEBGL && !UNITY_EDITOR
            DualCity_OpenFeatureModal("alarm", (int)_myRole);
#else
            Trigger1314Celebration(openWebCard: false);
#endif
        }

        public void OpenNoteInput()
        {
            bool isHz = _myRole == CityRole.Hangzhou;
            string modalTitle = isHz ? "给新加坡的 TA 贴便利贴" : "给杭州的 TA 贴便利贴";
#if UNITY_WEBGL && !UNITY_EDITOR
            DualCity_OpenNoteInput(gameObject.name, nameof(OnNoteSubmitted), _latestNote, modalTitle);
#else
            OnNoteSubmitted(isHz ? "From HZ: Miss you in SG!" : "From SG: Stay warm in HZ!");
#endif
        }

        public void OnNoteSubmitted(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            _latestNote = text.Trim();
            bool isHz = _myRole == CityRole.Hangzhou;
            LaunchCrossCityPoke(fromHzToSg: isHz, publishSync: false);
            ShowToast(
                (isHz ? "[HZ->SG] " : "[SG->HZ] ") + _latestNote,
                (isHz ? "杭州便利贴 → 新加坡: " : "新加坡便利贴 → 杭州: ") + _latestNote
            );
        }
    }
}
