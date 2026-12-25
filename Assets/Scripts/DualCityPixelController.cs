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
        public Sprite artSprite;        // Base pose (Lights ON)
        public Sprite darkSprite;       // Base pose (Lights OFF)
        public Sprite throwSprite;      // True drawn Throw Paper Plane keyframe (Lights ON, room pixel-locked!)
        public Sprite throwDarkSprite;  // True drawn Throw Paper Plane keyframe (Lights OFF, room pixel-locked!)
        public Sprite happySprite;      // True drawn Happy Catch / Wave keyframe (Lights ON, room pixel-locked!)
        public Sprite happyDarkSprite;  // True drawn Happy Catch / Wave keyframe (Lights OFF, room pixel-locked!)
        public Sprite windowMaskSprite; // Pixel-perfect exterior window glass mask (behind character!)
        public Vector2 charNormPos;     // (0..1, 0..1) hitbox & throw/catch hand anchor on card
        public Vector2 bubbleNormPos;   // where heart speech bubble pops
        public Vector2 glowNormPos;     // where lamp glow pulses when Lights ON
        public Color glowColor;
        public float glowScale;
        public bool keepPhoneGlowWhenDark; // Bed state: subtle cool blue phone glow when Lights OFF
        public Vector2 phoneGlowNormPos;
        public Rect windowNormRect;     // Bounding rect (uMin, vMin, w, h) for rain drop spawn/wrap
    }

    public class DualCityPixelController : MonoBehaviour
    {
        private const string PrefKeyRole = "DualCity_DeviceRole";
        private const string PrefKeyHzScene = "DualCity_HzScene";
        private const string PrefKeyHzState = "DualCity_HzState";
        private const string PrefKeySgScene = "DualCity_SgScene";
        private const string PrefKeySgState = "DualCity_SgState";

        public const float CardWorldW = 360f / 26f;
        public const float CardWorldH = 270f / 26f;

        // Permanently seamlessly joined dual-city framing
        public const float HzRoomY = 5.0423f;
        public const float SgRoomY = -5.3423f;

        [Header("Card Containers (Seamlessly Joined)")]
        public Transform hangzhouRoom;
        public Transform singaporeRoom;
        public Transform seamHeart;

        [Header("Hangzhou Lo-Fi Scene Layers & Presets")]
        public SpriteRenderer hzArtCurrent;
        public SpriteRenderer hzArtFadeFrom;
        public SceneIllustrationPreset hzHomeIdle;
        public SceneIllustrationPreset hzHomeBed;
        public SceneIllustrationPreset hzHomePc;
        public SceneIllustrationPreset hzOfficeWork;
        public SceneIllustrationPreset hzOfficeGym;
        public SceneIllustrationPreset hzOutdoor;

        [Header("Singapore Lo-Fi Scene Layers & Presets")]
        public SpriteRenderer sgArtCurrent;
        public SpriteRenderer sgArtFadeFrom;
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

        [Header("Living Lighting, Lights-Off Overlay & Window-Only Weather")]
        public SpriteRenderer hzAmbientGlow;
        public SpriteRenderer sgAmbientGlow;
        public SpriteRenderer hzNightOverlay;
        public SpriteRenderer sgNightOverlay;
        public SpriteMask hzWindowWeatherMask;
        public SpriteMask sgWindowWeatherMask;
        public Sprite cardFullMaskSprite;
        public SpriteRenderer hzWindowWeatherTint;
        public SpriteRenderer sgWindowWeatherTint;
        public GameObject hzRainGroup;
        public GameObject sgRainGroup;
        public DualCityWeatherService weatherService;

        [Header("Effects & Flying Plane")]
        public Transform paperPlane;
        public Sprite heartParticleSprite;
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
        private float _hzFadeAlpha;
        private float _sgFadeAlpha;

        private bool _hzLightsOn = true;
        private bool _sgLightsOn = true;

        // True Frame-by-Frame Action Timeline (ZERO rubber stretch, ZERO background movement!)
        private CharPoseFrame _hzPoseFrame = CharPoseFrame.Base;
        private float _hzPoseTimer;
        private CharPoseFrame _hzNextPoseFrame = CharPoseFrame.Base;
        private float _hzNextPoseDur;

        private CharPoseFrame _sgPoseFrame = CharPoseFrame.Base;
        private float _sgPoseTimer;
        private CharPoseFrame _sgNextPoseFrame = CharPoseFrame.Base;
        private float _sgNextPoseDur;

        private float _hzBubbleTimer;
        private float _sgBubbleTimer;
        private Vector3 _hzBubbleBasePos;
        private Vector3 _sgBubbleBasePos;

        private bool _planeFlying;
        private float _planeT;
        private float _planeTrailTimer;
        private bool _planeHzToSg = true;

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
            if (scenePanel != null) scenePanel.SetActive(false);

            LoadSavedScenesAndStates();
            InitializeDeviceRole();
            ApplyHangzhouVisuals(crossfade: false);
            ApplySingaporeVisuals(crossfade: false);
            UpdateStatusBar();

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

        private static Sprite ResolveSpriteForFrame(SceneIllustrationPreset preset, bool lightsOn, CharPoseFrame frame)
        {
            if (frame == CharPoseFrame.Throw)
            {
                Sprite s = lightsOn ? preset.throwSprite : (preset.throwDarkSprite != null ? preset.throwDarkSprite : preset.throwSprite);
                if (s != null) return s;
                // Fallback to happy action pose if throw pose wasn't drawn separately
                s = lightsOn ? preset.happySprite : (preset.happyDarkSprite != null ? preset.happyDarkSprite : preset.happySprite);
                if (s != null) return s;
            }
            else if (frame == CharPoseFrame.Happy)
            {
                Sprite s = lightsOn ? preset.happySprite : (preset.happyDarkSprite != null ? preset.happyDarkSprite : preset.happySprite);
                if (s != null) return s;
            }

            return (!lightsOn && preset.darkSprite != null) ? preset.darkSprite : preset.artSprite;
        }

        private void ApplyHangzhouVisuals(bool crossfade)
        {
            SanitizeStates();
            var next = ResolveHzPreset();
            Sprite desired = ResolveSpriteForFrame(next, _hzLightsOn, _hzPoseFrame);

            if (crossfade && hzArtCurrent != null && hzArtFadeFrom != null && hzArtCurrent.sprite != null && hzArtCurrent.sprite != desired)
            {
                hzArtFadeFrom.sprite = hzArtCurrent.sprite;
                _hzFadeAlpha = 1f;
                SetAlpha(hzArtFadeFrom, 1f);
            }

            _activeHzPreset = next;
            if (hzArtCurrent != null)
            {
                hzArtCurrent.sprite = desired;
                hzArtCurrent.transform.localPosition = Vector3.zero;
                hzArtCurrent.transform.localScale = Vector3.one;
            }

            if (hzCharAnchor != null) hzCharAnchor.localPosition = NormToCardLocal(next.charNormPos);
            if (hzHeartBubble != null)
            {
                _hzBubbleBasePos = NormToCardLocal(next.bubbleNormPos);
                hzHeartBubble.transform.localPosition = _hzBubbleBasePos;
            }

            ConfigureGlowForLighting(hzAmbientGlow, next, _hzLightsOn);
            ConfigureWindowWeatherMask(hzWindowWeatherMask, hzWindowWeatherTint, hzRainGroup, next, cardFullMaskSprite);
            ApplyWeatherToWindow(hzWindowWeatherTint, hzRainGroup, _hzWeather);
            UpdateLampButtonText();
            UpdateStatusBar();
        }

        private void ApplySingaporeVisuals(bool crossfade)
        {
            SanitizeStates();
            var next = ResolveSgPreset();
            Sprite desired = ResolveSpriteForFrame(next, _sgLightsOn, _sgPoseFrame);

            if (crossfade && sgArtCurrent != null && sgArtFadeFrom != null && sgArtCurrent.sprite != null && sgArtCurrent.sprite != desired)
            {
                sgArtFadeFrom.sprite = sgArtCurrent.sprite;
                _sgFadeAlpha = 1f;
                SetAlpha(sgArtFadeFrom, 1f);
            }

            _activeSgPreset = next;
            if (sgArtCurrent != null)
            {
                sgArtCurrent.sprite = desired;
                sgArtCurrent.transform.localPosition = Vector3.zero;
                sgArtCurrent.transform.localScale = Vector3.one;
            }

            if (sgCharAnchor != null) sgCharAnchor.localPosition = NormToCardLocal(next.charNormPos);
            if (sgHeartBubble != null)
            {
                _sgBubbleBasePos = NormToCardLocal(next.bubbleNormPos);
                sgHeartBubble.transform.localPosition = _sgBubbleBasePos;
            }

            ConfigureGlowForLighting(sgAmbientGlow, next, _sgLightsOn);
            ConfigureWindowWeatherMask(sgWindowWeatherMask, sgWindowWeatherTint, sgRainGroup, next, cardFullMaskSprite);
            ApplyWeatherToWindow(sgWindowWeatherTint, sgRainGroup, _sgWeather);
            UpdateLampButtonText();
            UpdateStatusBar();
        }

        // Crisp 1:1 pixel-art frame swap (NO blurry crossfade, NO stretching, NO background movement!)
        private void SetHzActionSequence(CharPoseFrame firstFrame, float firstDur, CharPoseFrame secondFrame = CharPoseFrame.Base, float secondDur = 0f)
        {
            _hzPoseFrame = firstFrame;
            _hzPoseTimer = firstDur;
            _hzNextPoseFrame = secondFrame;
            _hzNextPoseDur = secondDur;
            if (hzArtCurrent != null)
                hzArtCurrent.sprite = ResolveSpriteForFrame(_activeHzPreset, _hzLightsOn, _hzPoseFrame);
        }

        private void SetSgActionSequence(CharPoseFrame firstFrame, float firstDur, CharPoseFrame secondFrame = CharPoseFrame.Base, float secondDur = 0f)
        {
            _sgPoseFrame = firstFrame;
            _sgPoseTimer = firstDur;
            _sgNextPoseFrame = secondFrame;
            _sgNextPoseDur = secondDur;
            if (sgArtCurrent != null)
                sgArtCurrent.sprite = ResolveSpriteForFrame(_activeSgPreset, _sgLightsOn, _sgPoseFrame);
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
                    if (hzArtCurrent != null)
                        hzArtCurrent.sprite = ResolveSpriteForFrame(_activeHzPreset, _hzLightsOn, _hzPoseFrame);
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
                    if (sgArtCurrent != null)
                        sgArtCurrent.sprite = ResolveSpriteForFrame(_activeSgPreset, _sgLightsOn, _sgPoseFrame);
                }
            }
        }

        private static void ConfigureGlowForLighting(SpriteRenderer glow, SceneIllustrationPreset preset, bool lightsOn)
        {
            if (glow == null) return;
            if (lightsOn)
            {
                glow.transform.localPosition = NormToCardLocal(preset.glowNormPos);
                glow.transform.localScale = Vector3.one * Mathf.Max(0.5f, preset.glowScale);
                glow.color = new Color(preset.glowColor.r, preset.glowColor.g, preset.glowColor.b, 0.34f);
            }
            else if (preset.keepPhoneGlowWhenDark)
            {
                glow.transform.localPosition = NormToCardLocal(preset.phoneGlowNormPos);
                glow.transform.localScale = Vector3.one * 0.95f;
                glow.color = new Color(0.55f, 0.84f, 1.0f, 0.38f);
            }
            else
            {
                glow.color = new Color(0f, 0f, 0f, 0f);
            }
        }

        private static void ConfigureWindowWeatherMask(SpriteMask mask, SpriteRenderer tintSr, GameObject rainGroup, SceneIllustrationPreset preset, Sprite fallbackCardMask)
        {
            Rect normRect = preset.windowNormRect;
            if (normRect.width <= 0.01f || normRect.height <= 0.01f)
            {
                normRect = new Rect(0f, 0f, 1f, 1f);
            }

            Vector2 centerNorm = new Vector2(normRect.x + normRect.width * 0.5f, normRect.y + normRect.height * 0.5f);
            Vector3 centerLocal = NormToCardLocal(centerNorm);
            Vector3 worldSize = new Vector3(normRect.width * CardWorldW, normRect.height * CardWorldH, 1f);

            if (mask != null)
            {
                if (preset.windowMaskSprite != null)
                {
                    mask.sprite = preset.windowMaskSprite;
                    mask.transform.localPosition = Vector3.zero;
                    mask.transform.localScale = Vector3.one;
                }
                else
                {
                    mask.sprite = fallbackCardMask;
                    mask.transform.localPosition = centerLocal;
                    mask.transform.localScale = worldSize;
                }
            }

            if (tintSr != null)
            {
                tintSr.transform.localPosition = centerLocal;
                tintSr.transform.localScale = worldSize;
            }

            if (rainGroup != null)
            {
                rainGroup.transform.localPosition = centerLocal;
                float halfW = worldSize.x * 0.5f;
                float halfH = worldSize.y * 0.5f;
                int count = rainGroup.transform.childCount;
                for (int i = 0; i < count; i++)
                {
                    Transform drop = rainGroup.transform.GetChild(i);
                    float rx = count > 1 ? Mathf.Lerp(-halfW, halfW, (float)i / (count - 1)) : 0f;
                    float ry = (((i * 37) % 100) / 100f * 2f - 1f) * halfH;
                    drop.localPosition = new Vector3(rx, ry, 0f);
                }
            }
        }

        private static void ApplyWeatherToWindow(SpriteRenderer tintSr, GameObject rainGroup, CityWeather w)
        {
            if (rainGroup != null)
            {
                rainGroup.SetActive(w.valid && w.IsRaining);
            }

            if (tintSr == null) return;
            if (!w.valid)
            {
                tintSr.color = new Color(0f, 0f, 0f, 0f);
                return;
            }

            if (!w.isDay)
                tintSr.color = new Color(0.08f, 0.12f, 0.30f, w.IsRaining ? 0.38f : 0.24f);
            else if (w.IsRaining)
                tintSr.color = new Color(0.32f, 0.44f, 0.62f, 0.34f);
            else if (w.IsCloudy)
                tintSr.color = new Color(0.56f, 0.62f, 0.74f, 0.18f);
            else
                tintSr.color = new Color(1.0f, 0.88f, 0.66f, 0.14f);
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
                ApplyHangzhouVisuals(crossfade: true);
                ShowToast($"HZ: {GetHzLabel()}", $"杭州已切换: {GetHzLabelCn()}");
            }
            else
            {
                _sgScene = (SgScene)Mathf.Clamp(index, 0, 2);
                _sgPoseFrame = CharPoseFrame.Base;
                SanitizeStates();
                SaveScenesAndStates();
                ApplySingaporeVisuals(crossfade: true);
                ShowToast($"SG: {GetSgLabel()}", $"新加坡已切换: {GetSgLabelCn()}");
            }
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
                ApplyHangzhouVisuals(crossfade: true);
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
                ApplySingaporeVisuals(crossfade: true);
                TriggerSgBubble(0.95f);
                ShowToast($"SG: {GetSgLabel()}", $"新加坡状态: {GetSgLabelCn()}");
            }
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
        }

        public void SelectRoleSingapore()
        {
            if (rolePickerPanel != null) rolePickerPanel.SetActive(false);
            ApplyRole(CityRole.Singapore, savePref: true, showGreeting: true);
            SetSgActionSequence(CharPoseFrame.Happy, 1.15f);
            TriggerSgBubble(1.2f);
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
            ApplyWeatherToWindow(hzWindowWeatherTint, hzRainGroup, hz);
            ApplyWeatherToWindow(sgWindowWeatherTint, sgRainGroup, sg);
            UpdateStatusBar();
        }

        private void UpdateStatusBar()
        {
            if (topStatusText == null) return;
            string hzW = _hzWeather.valid ? $"{Mathf.RoundToInt(_hzWeather.temperatureC)}C{(_hzWeather.IsRaining ? " Rain" : "")} " : "";
            string sgW = _sgWeather.valid ? $"{Mathf.RoundToInt(_sgWeather.temperatureC)}C{(_sgWeather.IsRaining ? " Rain" : "")} " : "";
            topStatusText.text = $"HZ {hzW}{GetHzLabel()} · SG {sgW}{GetSgLabel()}";
        }

        private void Update()
        {
            FitCameraToPortrait();
            HandleTap();
            AnimateCrossfades();
            UpdateActionTimelines();
            AnimateLightingAndSeam();
            AnimateBubbles();
            AnimateRain();
            AnimatePaperPlane();
            AnimatePokeHeart();
            UpdateToastTimer();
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

        private void AnimateCrossfades()
        {
            if (_hzFadeAlpha > 0f && hzArtFadeFrom != null)
            {
                _hzFadeAlpha = Mathf.Max(0f, _hzFadeAlpha - Time.deltaTime * 4.2f);
                SetAlpha(hzArtFadeFrom, _hzFadeAlpha);
            }
            if (_sgFadeAlpha > 0f && sgArtFadeFrom != null)
            {
                _sgFadeAlpha = Mathf.Max(0f, _sgFadeAlpha - Time.deltaTime * 4.2f);
                SetAlpha(sgArtFadeFrom, _sgFadeAlpha);
            }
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
                    LaunchCrossCityPoke(fromHzToSg: false);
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
                    LaunchCrossCityPoke(fromHzToSg: true);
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

        private void AnimateLightingAndSeam()
        {
            if (seamHeart != null)
            {
                float beat = 1f + Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Time.time * 3.2f)), 4f) * 0.16f;
                seamHeart.localScale = Vector3.one * (0.85f * beat);
            }

            float hzDarkOverlayTarget = _hzLightsOn ? 0f : (_activeHzPreset.darkSprite != null ? 0.06f : 0.62f);
            float sgDarkOverlayTarget = _sgLightsOn ? 0f : (_activeSgPreset.darkSprite != null ? 0.06f : 0.62f);
            LerpAlpha(hzNightOverlay, hzDarkOverlayTarget);
            LerpAlpha(sgNightOverlay, sgDarkOverlayTarget);

            if (hzAmbientGlow != null)
            {
                float targetA = _hzLightsOn
                    ? (0.34f + Mathf.Sin(Time.time * 2.4f) * 0.09f)
                    : (_activeHzPreset.keepPhoneGlowWhenDark ? (0.34f + Mathf.Sin(Time.time * 3.0f) * 0.09f) : 0f);
                LerpAlpha(hzAmbientGlow, Mathf.Clamp01(targetA));
            }
            if (sgAmbientGlow != null)
            {
                float targetA = _sgLightsOn
                    ? (0.34f + Mathf.Sin(Time.time * 2.4f + 1.4f) * 0.09f)
                    : (_activeSgPreset.keepPhoneGlowWhenDark ? (0.34f + Mathf.Sin(Time.time * 3.0f + 1.2f) * 0.09f) : 0f);
                LerpAlpha(sgAmbientGlow, Mathf.Clamp01(targetA));
            }
        }

        private static void SetAlpha(SpriteRenderer sr, float a)
        {
            if (sr == null) return;
            Color c = sr.color;
            c.a = a;
            sr.color = c;
        }

        private static void LerpAlpha(SpriteRenderer sr, float targetAlpha)
        {
            if (sr == null) return;
            Color c = sr.color;
            c.a = Mathf.Lerp(c.a, targetAlpha, Time.deltaTime * 7f);
            sr.color = c;
        }

        private void AnimateRain()
        {
            AnimateWindowRainGroup(hzRainGroup, _activeHzPreset.windowNormRect);
            AnimateWindowRainGroup(sgRainGroup, _activeSgPreset.windowNormRect);
        }

        private static void AnimateWindowRainGroup(GameObject group, Rect normRect)
        {
            if (group == null || !group.activeSelf) return;
            float halfW = Mathf.Max(0.2f, normRect.width) * CardWorldW * 0.5f;
            float halfH = Mathf.Max(0.2f, normRect.height) * CardWorldH * 0.5f;

            foreach (Transform drop in group.transform)
            {
                Vector3 p = drop.localPosition;
                p.y -= 5.2f * Time.deltaTime;
                p.x -= 1.2f * Time.deltaTime;
                if (p.y < -halfH - 0.5f || p.x < -halfW - 0.5f)
                {
                    p.y = halfH + UnityEngine.Random.Range(0.0f, 0.8f);
                    p.x = UnityEngine.Random.Range(-halfW * 0.9f, halfW * 1.15f);
                }
                drop.localPosition = p;
            }
        }

        private void LaunchCrossCityPoke(bool fromHzToSg)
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
                SetHzActionSequence(CharPoseFrame.Throw, 0.55f, CharPoseFrame.Happy, 0.45f);
                TriggerHzBubble(0.8f);
                SpawnThrowBurst(hzCharAnchor.position);
            }
            else
            {
                SetSgActionSequence(CharPoseFrame.Throw, 0.55f, CharPoseFrame.Happy, 0.45f);
                TriggerSgBubble(0.8f);
                SpawnThrowBurst(sgCharAnchor.position);
            }

            ShowToast(
                fromHzToSg ? $"Poked SG ({GetSgLabel()}) <3" : $"Poked HZ ({GetHzLabel()}) <3",
                fromHzToSg ? $"跨过 3,520 km 戳了戳正在 {GetSgLabelCn()} 的 TA!" : $"跨过 3,520 km 戳了戳正在 {GetHzLabelCn()} 的 TA!"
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

        private void AnimatePaperPlane()
        {
            if (!_planeFlying || paperPlane == null || hzCharAnchor == null || sgCharAnchor == null) return;

            _planeT += Time.deltaTime * 0.85f;
            Vector3 startPos = (_planeHzToSg ? hzCharAnchor : sgCharAnchor).position;
            Vector3 endPos = (_planeHzToSg ? sgCharAnchor : hzCharAnchor).position;
            Vector3 midPos = (startPos + endPos) * 0.5f + new Vector3(_planeHzToSg ? 3.8f : -3.8f, 0.35f, 0f);

            float t = Mathf.Clamp01(_planeT);
            Vector3 pos = QuadBezier(startPos, midPos, endPos, t);
            Vector3 nextPos = QuadBezier(startPos, midPos, endPos, Mathf.Clamp01(t + 0.03f));
            paperPlane.position = pos;

            Vector2 dir = (nextPos - pos).normalized;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 45f;
            paperPlane.rotation = Quaternion.Euler(0f, 0f, angle);

            _planeTrailTimer += Time.deltaTime;
            if (_planeTrailTimer >= 0.10f)
            {
                _planeTrailTimer = 0f;
                SpawnFloatingSprite(heartParticleSprite, pos, 0.85f, 0.85f, 0.95f);
            }

            if (_planeT >= 1f)
            {
                _planeFlying = false;
                paperPlane.gameObject.SetActive(false);

                // Receiver plays genuine drawn Happy Catch / Wave pixel-art keyframe!
                if (_planeHzToSg)
                {
                    SetSgActionSequence(CharPoseFrame.Happy, 1.75f);
                    TriggerSgBubble(1.9f);
                }
                else
                {
                    SetHzActionSequence(CharPoseFrame.Happy, 1.75f);
                    TriggerHzBubble(1.9f);
                }

                bool isGym = !_planeHzToSg && _hzScene == HzScene.Office && _hzState == HzState.Gym;
                bool isBed = _planeHzToSg ? (_sgScene == SgScene.Home && _sgState == SgState.Bed) : (_hzScene == HzScene.Home && _hzState == HzState.Bed);
                bool isDesk = _planeHzToSg ? (_sgScene == SgScene.School) : ((_hzScene == HzScene.Home && _hzState == HzState.PC) || (_hzScene == HzScene.Office && _hzState == HzState.Work));
                bool isOut = _planeHzToSg ? (_sgScene == SgScene.Outdoor) : (_hzScene == HzScene.Outdoor);

                SpawnJoyBurst(endPos, isGym ? 7 : 5);

                string en = isBed ? "Plane landed softly by TA's pillow!"
                    : (isDesk ? "Plane landed right on TA's desk!"
                    : (isGym ? "Plane flew into the gym! Energized!"
                    : (isOut ? "Plane glided through the evening breeze to TA!"
                    : (_planeHzToSg ? "Plane arrived in Singapore!" : "Plane arrived in Hangzhou!"))));

                string cn = isBed ? "纸飞机轻落床头，正在床上刷手机的 TA 开心接住啦!"
                    : (isDesk ? "纸飞机稳稳落到电脑桌前，忙碌的 TA 惊喜抬头啦!"
                    : (isGym ? "纸飞机飞进健身房，正在举铁的 TA 瞬间充满电!"
                    : (isOut ? (_planeHzToSg ? $"纸飞机乘着晚风飞到 {GetSgLabelCn()} 的 TA 手里!" : "纸飞机乘着西湖晚风飞到散步的 TA 手里!")
                    : (_planeHzToSg ? "纸飞机飞进了新加坡小窝，TA 开心接住挥手啦!" : "纸飞机飞回了杭州小窝，TA 开心接住挥手啦!"))));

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
                SpawnFloatingSprite(whooshFxSprite, worldPos + new Vector3(0.25f, 0.35f, 0f), 1.3f, 0.50f, 0.65f);
            }
            if (sparkleFxSprite != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    Vector3 off = new Vector3(UnityEngine.Random.Range(-0.55f, 0.55f), UnityEngine.Random.Range(-0.15f, 0.55f), 0f);
                    SpawnFloatingSprite(sparkleFxSprite, worldPos + off, 0.9f, 0.65f, 1.3f);
                }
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
            sr.sortingOrder = 34;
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
                        ? $"ME: Hangzhou ({GetHzLabel()})"
                        : $"ME: Singapore ({GetSgLabel()})";
                }
            }
        }

        // ===== BOTTOM 4-ICON PIXEL DOCK ACTIONS =====
        public void LaunchPaperPlane()
        {
            if (paperPlane == null) return;
            _planeHzToSg = (_myRole == CityRole.Hangzhou);
            _planeFlying = true;
            _planeT = 0f;
            _planeTrailTimer = 0f;
            paperPlane.gameObject.SetActive(true);

            // Sender plays genuine drawn Throw Paper Plane -> Happy Smile keyframe sequence!
            if (_planeHzToSg)
            {
                SetHzActionSequence(CharPoseFrame.Throw, 0.72f, CharPoseFrame.Happy, 0.55f);
                TriggerHzBubble(0.85f);
                if (hzCharAnchor != null) SpawnThrowBurst(hzCharAnchor.position);
            }
            else
            {
                SetSgActionSequence(CharPoseFrame.Throw, 0.72f, CharPoseFrame.Happy, 0.55f);
                TriggerSgBubble(0.85f);
                if (sgCharAnchor != null) SpawnThrowBurst(sgCharAnchor.position);
            }

            ShowToast(
                _planeHzToSg ? $"Plane: {GetHzLabel()} -> SG!" : $"Plane: {GetSgLabel()} -> HZ!",
                _planeHzToSg ? $"正在从杭州 ({GetHzLabelCn()}) 放飞纸飞机..." : $"正在从新加坡 ({GetSgLabelCn()}) 放飞纸飞机..."
            );
        }

        public void ToggleMyLamp()
        {
            if (_myRole == CityRole.Hangzhou)
            {
                _hzLightsOn = !_hzLightsOn;
                ApplyHangzhouVisuals(crossfade: true);
                ShowToast(
                    _hzLightsOn ? "Hangzhou lights ON!" : "Hangzhou lights OFF (Sleep)",
                    _hzLightsOn ? "杭州房间开灯啦!" : "杭州已关灯，晚安好梦~"
                );
            }
            else
            {
                _sgLightsOn = !_sgLightsOn;
                ApplySingaporeVisuals(crossfade: true);
                ShowToast(
                    _sgLightsOn ? "Singapore lights ON!" : "Singapore lights OFF (Sleep)",
                    _sgLightsOn ? "新加坡房间开灯啦!" : "新加坡已关灯，晚安好梦~"
                );
            }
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
            LaunchCrossCityPoke(fromHzToSg: isHz);
            ShowToast(
                (isHz ? "[HZ->SG] " : "[SG->HZ] ") + _latestNote,
                (isHz ? "杭州便利贴 → 新加坡: " : "新加坡便利贴 → 杭州: ") + _latestNote
            );
        }
    }
}
