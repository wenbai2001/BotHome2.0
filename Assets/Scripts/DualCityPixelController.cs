using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DualCity
{
    public enum CityRole
    {
        Hangzhou = 0,
        Singapore = 1
    }

    public class DualCityPixelController : MonoBehaviour
    {
        private const string PrefKeyRole = "DualCity_DeviceRole";

        [Header("Room Containers")]
        public Transform hangzhouRoom;
        public Transform singaporeRoom;
        public Transform cloudDividerRoot;
        public Transform[] driftingClouds;

        [Header("Room Ownership Badges")]
        public SpriteRenderer hzRoleBadge;
        public SpriteRenderer sgRoleBadge;
        public Sprite badgeMeSprite;
        public Sprite badgeTaSprite;

        [Header("Characters & Cute Props")]
        public PixelCharacterAnimator hzAvatar;
        public PixelCharacterAnimator sgAvatar;
        public Transform hzCatTransform;
        public Transform sgGachaTransform;

        [Header("Lamps & Cozy Night Overlays")]
        public SpriteRenderer hzLampRenderer;
        public SpriteRenderer sgLampRenderer;
        public Sprite hzLampOnSprite;
        public Sprite hzLampOffSprite;
        public Sprite sgLampOnSprite;
        public Sprite sgLampOffSprite;
        public SpriteRenderer hzLampGlow;
        public SpriteRenderer sgLampGlow;
        public SpriteRenderer hzNightOverlay;
        public SpriteRenderer sgNightOverlay;

        [Header("Weather Windows & Rain")]
        public SpriteRenderer hzWindowSky;
        public SpriteRenderer sgWindowSky;
        public GameObject hzRainGroup;
        public GameObject sgRainGroup;
        public DualCityWeatherService weatherService;

        [Header("Effects & Flying Plane")]
        public Transform paperPlane;
        public Sprite heartParticleSprite;
        public Sprite capsuleParticleSprite;

        [Header("HUD & Role Picker")]
        public Text topStatusText;
        public Text toastHintText;
        public Text roleSwitchLabel;
        public Text planeButtonLabel;
        public Text lampButtonLabel;
        public GameObject rolePickerPanel;

        private Camera _cam;
        private CityRole _myRole = CityRole.Hangzhou;
        private bool _isMerged;
        private bool _hzLampOn = true;
        private bool _sgLampOn = true;

        // 240x520 pixel grid at PPU=16 (each room 220x166 = 13.75 x 10.375 units)
        private const float HzSplitY = 6.1875f;
        private const float SgSplitY = -6.9375f;
        private const float HzMergedY = 4.8125f;
        private const float SgMergedY = -5.5625f;

        // Directional plane flight state (always from sender -> receiver!)
        private bool _planeFlying;
        private float _planeT;
        private float _planeTrailTimer;
        private bool _planeHzToSg = true;

        // Cross-city flying poke heart state
        private bool _pokeHeartFlying;
        private float _pokeT;
        private bool _pokeHzToSg = true;
        private GameObject _pokeHeartObj;

        private float _catHopTimer;
        private Vector3 _catBaseLocalPos;
        private float _gachaShakeTimer;
        private Vector3 _gachaBaseLocalPos;
        private float _toastTimer;

        private string _latestNote = "想你啦!";
        private CityWeather _hzWeather;
        private CityWeather _sgWeather;

        private static readonly string[] GachaResults =
        {
            "Gacha: Hotpot tonight!",
            "Gacha: Watch a movie together!",
            "Gacha: Milk tea cloud cheers!",
            "Gacha: Walk by West Lake next trip!",
            "Gacha: Marina Bay night stroll!",
            "Gacha: Sweet voice call tonight!"
        };

        private static readonly string[] GachaResultsCn =
        {
            "扭蛋结果: 今晚奖励一顿火锅!",
            "扭蛋结果: 一起连麦看一部电影!",
            "扭蛋结果: 各自买一杯奶茶云干杯!",
            "扭蛋结果: 下次见面去西湖散步!",
            "扭蛋结果: 下次一起去滨海湾吹风!",
            "扭蛋结果: 今晚睡前打一通甜甜的语音!"
        };

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void DualCity_OpenNoteInput(string gameObjectName, string methodName, string initialText, string titleText);

        [DllImport("__Internal")]
        private static extern void DualCity_ShowToast(string text);

        [DllImport("__Internal")]
        private static extern string DualCity_GetUrlRole();
#endif

        private void Start()
        {
            Application.targetFrameRate = 60;
            _cam = Camera.main;

            if (hzCatTransform != null) _catBaseLocalPos = hzCatTransform.localPosition;
            if (sgGachaTransform != null) _gachaBaseLocalPos = sgGachaTransform.localPosition;
            if (paperPlane != null) paperPlane.gameObject.SetActive(false);
            if (hzRainGroup != null) hzRainGroup.SetActive(false);
            if (sgRainGroup != null) sgRainGroup.SetActive(false);

            InitializeDeviceRole();
            ApplyLampVisuals();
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

        private void InitializeDeviceRole()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            string urlRole = DualCity_GetUrlRole();
            if (urlRole == "hz" || urlRole == "hangzhou")
            {
                ApplyRole(CityRole.Hangzhou, savePref: true, showGreeting: true);
                if (rolePickerPanel != null) rolePickerPanel.SetActive(false);
                return;
            }
            if (urlRole == "sg" || urlRole == "singapore")
            {
                ApplyRole(CityRole.Singapore, savePref: true, showGreeting: true);
                if (rolePickerPanel != null) rolePickerPanel.SetActive(false);
                return;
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

        public void SelectRoleHangzhou()
        {
            if (rolePickerPanel != null) rolePickerPanel.SetActive(false);
            ApplyRole(CityRole.Hangzhou, savePref: true, showGreeting: true);
            if (hzAvatar != null) hzAvatar.TriggerHappy(1.1f);
        }

        public void SelectRoleSingapore()
        {
            if (rolePickerPanel != null) rolePickerPanel.SetActive(false);
            ApplyRole(CityRole.Singapore, savePref: true, showGreeting: true);
            if (sgAvatar != null) sgAvatar.TriggerHappy(1.1f);
        }

        public void ToggleDeviceRole()
        {
            CityRole next = _myRole == CityRole.Hangzhou ? CityRole.Singapore : CityRole.Hangzhou;
            ApplyRole(next, savePref: true, showGreeting: true);
            var myAv = GetMyAvatar();
            if (myAv != null) myAv.TriggerHappy(0.9f);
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
            if (lampButtonLabel != null) lampButtonLabel.text = isHz ? "HZ Lamp" : "SG Lamp";

            if (showGreeting)
            {
                ShowToast(
                    isHz ? "Device: Hangzhou (Send -> SG)" : "Device: Singapore (Send -> HZ)",
                    isHz ? "当前身份: 杭州小窝 (发送方向: 杭州 → 新加坡)" : "当前身份: 新加坡小窝 (发送方向: 新加坡 → 杭州)"
                );
            }
        }

        private PixelCharacterAnimator GetMyAvatar() => _myRole == CityRole.Hangzhou ? hzAvatar : sgAvatar;
        private PixelCharacterAnimator GetPartnerAvatar() => _myRole == CityRole.Hangzhou ? sgAvatar : hzAvatar;

        private void HandleWeatherUpdated(CityWeather hz, CityWeather sg)
        {
            _hzWeather = hz;
            _sgWeather = sg;
            ApplyWindowSky(hzWindowSky, hzRainGroup, hz, new Color(0.86f, 0.56f, 0.56f));
            ApplyWindowSky(sgWindowSky, sgRainGroup, sg, new Color(0.42f, 0.78f, 0.86f));
            UpdateStatusBar();
        }

        private static void ApplyWindowSky(SpriteRenderer sky, GameObject rain, CityWeather w, Color clearFallback)
        {
            if (sky == null || !w.valid) return;
            if (!w.isDay)
                sky.color = new Color(0.20f, 0.24f, 0.44f);
            else if (w.IsRaining)
                sky.color = new Color(0.44f, 0.55f, 0.68f);
            else if (w.IsCloudy)
                sky.color = new Color(0.68f, 0.73f, 0.82f);
            else
                sky.color = clearFallback;

            if (rain != null) rain.SetActive(w.IsRaining);
        }

        private void UpdateStatusBar()
        {
            if (topStatusText == null) return;
            string hz = _hzWeather.valid ? _hzWeather.SummaryTag : "Hangzhou";
            string sg = _sgWeather.valid ? _sgWeather.SummaryTag : "Singapore";
            topStatusText.text = $"HZ {hz}  ·  SG {sg}";
        }

        private void Update()
        {
            FitCameraToPortraitPixelCanvas();
            HandleTap();
            AnimateRoomsAndDivider();
            AnimateClouds();
            AnimateRain();
            AnimateCatAndGacha();
            AnimatePaperPlane();
            AnimatePokeHeart();
            UpdateToastTimer();
        }

        private void FitCameraToPortraitPixelCanvas()
        {
            if (_cam == null || !_cam.orthographic || Screen.height <= 0) return;
            float aspect = (float)Screen.width / Screen.height;
            float targetHalfHeight = 16.25f; // 520px / 2 / 16 PPU
            float minHalfWidth = 7.65f;      // 244px / 2 / 16 PPU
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

            string n = hit.gameObject.name;
            bool isHzDevice = _myRole == CityRole.Hangzhou;

            if (n.Contains("HZ_Avatar"))
            {
                if (isHzDevice)
                {
                    if (hzAvatar != null) hzAvatar.TriggerHappy();
                    SpawnHeartBurst(hit.transform.position + Vector3.up * 1.1f, 3);
                    ShowToast("You waved happily in Hangzhou!", "你在杭州小窝开心地挥了挥手~");
                }
                else
                {
                    LaunchCrossCityPoke(fromHzToSg: false);
                }
            }
            else if (n.Contains("SG_Avatar"))
            {
                if (!isHzDevice)
                {
                    if (sgAvatar != null) sgAvatar.TriggerHappy();
                    SpawnHeartBurst(hit.transform.position + Vector3.up * 1.1f, 3);
                    ShowToast("You waved happily in Singapore!", "你在新加坡小窝开心地挥了挥手~");
                }
                else
                {
                    LaunchCrossCityPoke(fromHzToSg: true);
                }
            }
            else if (n.Contains("HZ_Cat"))
            {
                _catHopTimer = 0.45f;
                SpawnHeartBurst(hit.transform.position + Vector3.up * 0.6f, 2);
                ShowToast(
                    isHzDevice ? "Petted your cozy tabby cat~" : "Remotely petted Hangzhou's cat!",
                    isHzDevice ? "撸了撸杭州小窝的小橘猫~" : "隔空云吸了一口杭州的小橘猫~"
                );
            }
            else if (n.Contains("HZ_Lamp"))
            {
                _hzLampOn = !_hzLampOn;
                ApplyLampVisuals();
                ShowToast(
                    isHzDevice ? (_hzLampOn ? "Your HZ lamp ON" : "Your HZ lamp OFF (Sleep)") : (_hzLampOn ? "Lit up HZ lamp!" : "Nudged HZ to sleep~"),
                    isHzDevice ? (_hzLampOn ? "杭州小窝亮灯啦" : "杭州关灯准备睡觉啦") : (_hzLampOn ? "帮杭州的小窝点亮了暖灯~" : "提醒杭州的 TA 早点关灯休息~")
                );
            }
            else if (n.Contains("SG_Lamp"))
            {
                _sgLampOn = !_sgLampOn;
                ApplyLampVisuals();
                ShowToast(
                    !isHzDevice ? (_sgLampOn ? "Your SG lamp ON" : "Your SG lamp OFF (Sleep)") : (_sgLampOn ? "Lit up SG lamp!" : "Nudged SG to sleep~"),
                    !isHzDevice ? (_sgLampOn ? "新加坡落地灯已点亮" : "新加坡关灯准备睡觉啦") : (_sgLampOn ? "帮新加坡的小窝点亮了落地灯~" : "提醒新加坡的 TA 早点关灯休息~")
                );
            }
            else if (n.Contains("HZ_Fridge"))
            {
                OpenNoteInput();
            }
            else if (n.Contains("SG_Gacha"))
            {
                TriggerGacha();
            }
        }

        private void LaunchCrossCityPoke(bool fromHzToSg)
        {
            if (heartParticleSprite == null || hzAvatar == null || sgAvatar == null) return;
            if (_pokeHeartObj != null) Destroy(_pokeHeartObj);

            _pokeHeartObj = new GameObject("CrossCityPokeHeart");
            var sr = _pokeHeartObj.AddComponent<SpriteRenderer>();
            sr.sprite = heartParticleSprite;
            sr.sortingOrder = 35;
            _pokeHeartObj.transform.localScale = Vector3.one * 1.25f;

            _pokeHzToSg = fromHzToSg;
            _pokeT = 0f;
            _pokeHeartFlying = true;

            var sender = fromHzToSg ? hzAvatar : sgAvatar;
            if (sender != null) sender.TriggerHappy(0.6f);

            ShowToast(
                fromHzToSg ? "Sent a poke to Singapore <3" : "Sent a poke to Hangzhou <3",
                fromHzToSg ? "跨过 3,520 km 戳了戳新加坡的 TA!" : "跨过 3,520 km 戳了戳杭州的 TA!"
            );
        }

        private void AnimatePokeHeart()
        {
            if (!_pokeHeartFlying || _pokeHeartObj == null || hzAvatar == null || sgAvatar == null) return;

            _pokeT += Time.deltaTime * 1.45f;
            Vector3 startPos = (_pokeHzToSg ? hzAvatar : sgAvatar).transform.position + Vector3.up * 0.8f;
            Vector3 endPos = (_pokeHzToSg ? sgAvatar : hzAvatar).transform.position + Vector3.up * 1.0f;
            Vector3 midPos = (startPos + endPos) * 0.5f + new Vector3(_pokeHzToSg ? -2.2f : 2.2f, 0.2f, 0f);

            float t = Mathf.Clamp01(_pokeT);
            _pokeHeartObj.transform.position = QuadBezier(startPos, midPos, endPos, t);

            if (_pokeT >= 1f)
            {
                _pokeHeartFlying = false;
                Destroy(_pokeHeartObj);
                var target = _pokeHzToSg ? sgAvatar : hzAvatar;
                if (target != null) target.TriggerHappy(1.35f);
                SpawnHeartBurst(endPos, 4);
            }
        }

        private void AnimateRoomsAndDivider()
        {
            if (hangzhouRoom != null)
            {
                float targetY = _isMerged ? HzMergedY : HzSplitY;
                Vector3 p = hangzhouRoom.localPosition;
                p.y = Mathf.Lerp(p.y, targetY, Time.deltaTime * 7f);
                hangzhouRoom.localPosition = p;
            }

            if (singaporeRoom != null)
            {
                float targetY = _isMerged ? SgMergedY : SgSplitY;
                Vector3 p = singaporeRoom.localPosition;
                p.y = Mathf.Lerp(p.y, targetY, Time.deltaTime * 7f);
                singaporeRoom.localPosition = p;
            }

            if (cloudDividerRoot != null)
            {
                Vector3 targetScale = _isMerged ? Vector3.zero : Vector3.one;
                cloudDividerRoot.localScale = Vector3.Lerp(cloudDividerRoot.localScale, targetScale, Time.deltaTime * 8f);
            }

            LerpAlpha(hzNightOverlay, _hzLampOn ? 0.0f : 0.44f);
            LerpAlpha(sgNightOverlay, _sgLampOn ? 0.0f : 0.44f);
            if (hzLampGlow != null)
            {
                float pulse = _hzLampOn ? (0.86f + Mathf.Sin(Time.time * 3f) * 0.12f) : 0f;
                LerpAlpha(hzLampGlow, pulse);
            }
            if (sgLampGlow != null)
            {
                float pulse = _sgLampOn ? (0.84f + Mathf.Sin(Time.time * 3f + 1.5f) * 0.12f) : 0f;
                LerpAlpha(sgLampGlow, pulse);
            }
        }

        private static void LerpAlpha(SpriteRenderer sr, float targetAlpha)
        {
            if (sr == null) return;
            Color c = sr.color;
            c.a = Mathf.Lerp(c.a, targetAlpha, Time.deltaTime * 7f);
            sr.color = c;
        }

        private void AnimateClouds()
        {
            if (driftingClouds == null) return;
            for (int i = 0; i < driftingClouds.Length; i++)
            {
                var t = driftingClouds[i];
                if (t == null) continue;
                float speed = 0.30f + (i % 3) * 0.14f;
                Vector3 p = t.localPosition;
                p.x += speed * Time.deltaTime;
                if (p.x > 8.6f) p.x = -8.6f;
                t.localPosition = p;
            }
        }

        private void AnimateRain()
        {
            AnimateRainGroup(hzRainGroup);
            AnimateRainGroup(sgRainGroup);
        }

        private static void AnimateRainGroup(GameObject group)
        {
            if (group == null || !group.activeSelf) return;
            foreach (Transform drop in group.transform)
            {
                Vector3 p = drop.localPosition;
                p.y -= 4.4f * Time.deltaTime;
                p.x -= 1.0f * Time.deltaTime;
                if (p.y < -1.6f)
                {
                    p.y = 1.7f;
                    p.x = Random.Range(-2.5f, 2.8f);
                }
                drop.localPosition = p;
            }
        }

        private void AnimateCatAndGacha()
        {
            if (_catHopTimer > 0f && hzCatTransform != null)
            {
                _catHopTimer -= Time.deltaTime;
                float hop = Mathf.Sin(Mathf.Clamp01(_catHopTimer / 0.45f) * Mathf.PI) * 0.34f;
                hzCatTransform.localPosition = _catBaseLocalPos + new Vector3(0f, hop, 0f);
                if (_catHopTimer <= 0f) hzCatTransform.localPosition = _catBaseLocalPos;
            }

            if (_gachaShakeTimer > 0f && sgGachaTransform != null)
            {
                _gachaShakeTimer -= Time.deltaTime;
                float shakeX = Mathf.Sin(_gachaShakeTimer * 55f) * 0.12f;
                sgGachaTransform.localPosition = _gachaBaseLocalPos + new Vector3(shakeX, 0f, 0f);
                if (_gachaShakeTimer <= 0f) sgGachaTransform.localPosition = _gachaBaseLocalPos;
            }
        }

        private void AnimatePaperPlane()
        {
            if (!_planeFlying || paperPlane == null || hzAvatar == null || sgAvatar == null) return;

            _planeT += Time.deltaTime * 0.88f;
            Vector3 startPos = (_planeHzToSg ? hzAvatar : sgAvatar).transform.position + Vector3.up * 0.8f;
            Vector3 endPos = (_planeHzToSg ? sgAvatar : hzAvatar).transform.position + Vector3.up * 0.8f;
            Vector3 midPos = (startPos + endPos) * 0.5f + new Vector3(_planeHzToSg ? 3.8f : -3.8f, 0.4f, 0f);

            float t = Mathf.Clamp01(_planeT);
            Vector3 pos = QuadBezier(startPos, midPos, endPos, t);
            Vector3 nextPos = QuadBezier(startPos, midPos, endPos, Mathf.Clamp01(t + 0.03f));
            paperPlane.position = pos;

            Vector2 dir = (nextPos - pos).normalized;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 45f;
            paperPlane.rotation = Quaternion.Euler(0f, 0f, angle);

            _planeTrailTimer += Time.deltaTime;
            if (_planeTrailTimer >= 0.12f)
            {
                _planeTrailTimer = 0f;
                SpawnHeartBurst(pos, 1);
            }

            if (_planeT >= 1f)
            {
                _planeFlying = false;
                paperPlane.gameObject.SetActive(false);
                if (_planeHzToSg)
                {
                    sgAvatar.TriggerHappy(1.45f);
                    SpawnHeartBurst(endPos, 5);
                    ShowToast("Paper plane landed in Singapore!", "从杭州寄出的纸飞机降落到新加坡啦!");
                }
                else
                {
                    hzAvatar.TriggerHappy(1.45f);
                    SpawnHeartBurst(endPos, 5);
                    ShowToast("Paper plane landed in Hangzhou!", "从新加坡寄出的纸飞机降落到杭州啦!");
                }
            }
        }

        private static Vector3 QuadBezier(Vector3 a, Vector3 b, Vector3 c, float t)
        {
            float u = 1f - t;
            return u * u * a + 2f * u * t * b + t * t * c;
        }

        private void SpawnHeartBurst(Vector3 worldPos, int count)
        {
            if (heartParticleSprite == null) return;
            for (int i = 0; i < count; i++)
            {
                var obj = new GameObject("HeartFx");
                obj.transform.position = worldPos + new Vector3(Random.Range(-0.55f, 0.55f), Random.Range(-0.15f, 0.30f), 0f);
                var sr = obj.AddComponent<SpriteRenderer>();
                sr.sprite = heartParticleSprite;
                sr.sortingOrder = 34;
                var fx = obj.AddComponent<PixelFloatingParticle>();
                fx.lifetime = Random.Range(0.85f, 1.35f);
                fx.riseSpeed = Random.Range(1.2f, 1.9f);
                fx.swayAmplitude = Random.Range(0.14f, 0.30f);
            }
        }

        private void TriggerGacha()
        {
            _gachaShakeTimer = 0.45f;
            if (sgGachaTransform != null && capsuleParticleSprite != null)
            {
                var obj = new GameObject("GachaCapsuleFx");
                obj.transform.position = sgGachaTransform.position + new Vector3(0.4f, -0.5f, 0f);
                var sr = obj.AddComponent<SpriteRenderer>();
                sr.sprite = capsuleParticleSprite;
                sr.sortingOrder = 34;
                var fx = obj.AddComponent<PixelFloatingParticle>();
                fx.lifetime = 1.15f;
                fx.bounceFall = true;
                fx.swayAmplitude = 0.55f;
            }
            if (sgAvatar != null) sgAvatar.TriggerHappy(1.0f);

            int idx = Random.Range(0, GachaResults.Length);
            ShowToast(GachaResults[idx], GachaResultsCn[idx]);
        }

        private void ApplyLampVisuals()
        {
            if (hzLampRenderer != null) hzLampRenderer.sprite = _hzLampOn ? hzLampOnSprite : hzLampOffSprite;
            if (sgLampRenderer != null) sgLampRenderer.sprite = _sgLampOn ? sgLampOnSprite : sgLampOffSprite;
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
                        ? "You are in Hangzhou (HZ -> SG)"
                        : "You are in Singapore (SG -> HZ)";
                }
            }
        }

        // ===== Per-Device Aware Bottom Pixel Dock Actions =====

        public void ToggleMergeRooms()
        {
            _isMerged = !_isMerged;
            if (hzAvatar != null)
                hzAvatar.SetHomeOffset(_isMerged ? new Vector3(0.8f, -1.0f, 0f) : Vector3.zero);
            if (sgAvatar != null)
                sgAvatar.SetHomeOffset(_isMerged ? new Vector3(-0.45f, 1.0f, 0f) : Vector3.zero);

            if (_isMerged)
            {
                if (hzAvatar != null) hzAvatar.TriggerHappy(1.5f);
                if (sgAvatar != null) sgAvatar.TriggerHappy(1.5f);
                SpawnHeartBurst(new Vector3(0f, -0.35f, 0f), 7);
                bool isHz = _myRole == CityRole.Hangzhou;
                ShowToast(
                    isHz ? "You invited Singapore to cuddle!" : "You invited Hangzhou to cuddle!",
                    isHz ? "你邀请新加坡的 TA 贴贴合体啦!" : "你邀请杭州的 TA 贴贴合体啦!"
                );
            }
            else
            {
                ShowToast("Split Dual-City View", "回到杭州 ↔ 新加坡双城视角");
            }
        }

        public void LaunchPaperPlane()
        {
            if (paperPlane == null) return;
            // Direction ALWAYS matches the current device's identity!
            _planeHzToSg = (_myRole == CityRole.Hangzhou);
            _planeFlying = true;
            _planeT = 0f;
            _planeTrailTimer = 0f;
            paperPlane.gameObject.SetActive(true);

            var sender = GetMyAvatar();
            if (sender != null) sender.TriggerHappy(0.65f);

            ShowToast(
                _planeHzToSg ? "Launching plane: HZ -> SG!" : "Launching plane: SG -> HZ!",
                _planeHzToSg ? "正在从杭州放飞纸飞机去新加坡..." : "正在从新加坡放飞纸飞机去杭州..."
            );
        }

        public void ToggleMyLamp()
        {
            if (_myRole == CityRole.Hangzhou)
            {
                _hzLampOn = !_hzLampOn;
                ApplyLampVisuals();
                ShowToast(
                    _hzLampOn ? "Hangzhou lamp ON" : "Hangzhou lamp OFF (Goodnight)",
                    _hzLampOn ? "杭州小窝亮灯啦!" : "杭州小窝关灯晚安啦~"
                );
            }
            else
            {
                _sgLampOn = !_sgLampOn;
                ApplyLampVisuals();
                ShowToast(
                    _sgLampOn ? "Singapore lamp ON" : "Singapore lamp OFF (Goodnight)",
                    _sgLampOn ? "新加坡小窝亮灯啦!" : "新加坡小窝关灯晚安啦~"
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
