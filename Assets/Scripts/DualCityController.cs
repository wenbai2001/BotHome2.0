using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DualCity
{
    public class DualCityController : MonoBehaviour
    {
        [Header("Scene Roots")]
        public Transform stageRoot;
        public Transform hangzhouRoom;
        public Transform singaporeRoom;
        public Transform cloudGroup;

        [Header("Avatars")]
        public Transform hangzhouAvatar;
        public Transform singaporeAvatar;

        [Header("Interactive Lamps & Windows")]
        public Light hangzhouLampLight;
        public Light singaporeLampLight;
        public Renderer hangzhouLampBulb;
        public Renderer singaporeLampBulb;
        public Renderer hangzhouWindowGlow;
        public Renderer singaporeWindowGlow;

        [Header("Cross-City Paper Plane")]
        public Transform paperPlane;

        [Header("Weather Service")]
        public DualCityWeatherService weatherService;

        [Header("HUD References")]
        public Text topStatusText;
        public Text fpsText;
        public Text mergeButtonLabel;

        private Camera _cam;
        private bool _isMerged;
        private bool _hzLampOn = true;
        private bool _sgLampOn = true;

        private float _yawTarget = -26f;
        private float _yawCurrent = -26f;
        private bool _isDragging;
        private Vector2 _pointerDownPos;
        private Vector2 _lastPointerPos;
        private bool _pointerStartedOverUI;

        private float _hzBounceTimer;
        private float _sgBounceTimer;
        private Vector3 _hzAvatarBaseLocalPos;
        private Vector3 _sgAvatarBaseLocalPos;

        private bool _planeFlying;
        private float _planeT;
        private bool _planeHzToSg = true;

        private float _fpsAccum;
        private int _fpsFrames;
        private int _fpsValue = 60;

        private string _latestNote = "Miss you!";
        private CityWeather _hzWeather;
        private CityWeather _sgWeather;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void DualCity_OpenNoteInput(string gameObjectName, string methodName, string initialText);

        [DllImport("__Internal")]
        private static extern void DualCity_ShowToast(string text);
#endif

        private void Start()
        {
            Application.targetFrameRate = 60;
            _cam = Camera.main;

            if (hangzhouAvatar != null) _hzAvatarBaseLocalPos = hangzhouAvatar.localPosition;
            if (singaporeAvatar != null) _sgAvatarBaseLocalPos = singaporeAvatar.localPosition;
            if (paperPlane != null) paperPlane.gameObject.SetActive(false);

            ApplyLampVisuals();
            UpdateTopStatusText();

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

        private void HandleWeatherUpdated(CityWeather hz, CityWeather sg)
        {
            _hzWeather = hz;
            _sgWeather = sg;
            ApplyWindowMood(hangzhouWindowGlow, hz, new Color(1.0f, 0.78f, 0.52f));
            ApplyWindowMood(singaporeWindowGlow, sg, new Color(0.45f, 0.90f, 0.85f));
            UpdateTopStatusText();
        }

        private void ApplyWindowMood(Renderer windowRenderer, CityWeather w, Color fallbackDay)
        {
            if (windowRenderer == null || !w.valid) return;
            Color sky;
            if (!w.isDay)
                sky = new Color(0.18f, 0.24f, 0.48f);
            else if (w.IsRaining)
                sky = new Color(0.42f, 0.56f, 0.72f);
            else if (w.IsCloudy)
                sky = new Color(0.70f, 0.76f, 0.84f);
            else
                sky = fallbackDay;

            SetMaterialColor(windowRenderer, sky, sky * 0.65f);
        }

        private void UpdateTopStatusText()
        {
            if (topStatusText == null) return;
            string hz = _hzWeather.valid ? _hzWeather.SummaryTag : "Hangzhou";
            string sg = _sgWeather.valid ? _sgWeather.SummaryTag : "Singapore";
            topStatusText.text = $"HZ {hz}  ·  3,520 km  ·  SG {sg}";
        }

        private void Update()
        {
            UpdateFps();
            HandlePointer();
            AnimateStageAndRooms();
            AnimateAvatars();
            AnimateClouds();
            AnimatePaperPlane();
        }

        private void UpdateFps()
        {
            _fpsFrames++;
            _fpsAccum += Time.unscaledDeltaTime;
            if (_fpsAccum >= 0.5f)
            {
                _fpsValue = Mathf.RoundToInt(_fpsFrames / _fpsAccum);
                _fpsFrames = 0;
                _fpsAccum = 0f;
                if (fpsText != null)
                {
                    fpsText.text = $"FPS {_fpsValue}  |  {Screen.width}x{Screen.height}";
                }
            }
        }

        private void HandlePointer()
        {
            bool down = false;
            bool held = false;
            bool up = false;
            Vector2 pos = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
            var pointer = Pointer.current;
            if (pointer != null)
            {
                pos = pointer.position.ReadValue();
                down = pointer.press.wasPressedThisFrame;
                held = pointer.press.isPressed;
                up = pointer.press.wasReleasedThisFrame;
            }
#else
            pos = Input.mousePosition;
            down = Input.GetMouseButtonDown(0);
            held = Input.GetMouseButton(0);
            up = Input.GetMouseButtonUp(0);
#endif

            if (down)
            {
                _pointerStartedOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                if (!_pointerStartedOverUI)
                {
                    _isDragging = true;
                    _pointerDownPos = pos;
                    _lastPointerPos = pos;
                }
            }

            if (_isDragging && held)
            {
                float dx = pos.x - _lastPointerPos.x;
                _lastPointerPos = pos;
                _yawTarget = Mathf.Clamp(_yawTarget - dx * 0.25f, -60f, 22f);
            }

            if (up)
            {
                if (_isDragging && Vector2.Distance(_pointerDownPos, pos) < 14f)
                {
                    HandleSceneTap(pos);
                }
                _isDragging = false;
            }
        }

        private void HandleSceneTap(Vector2 screenPos)
        {
            if (_cam == null) return;
            Ray ray = _cam.ScreenPointToRay(screenPos);
            if (!Physics.Raycast(ray, out RaycastHit hit, 50f)) return;

            string hitName = hit.collider.gameObject.name;
            if (hitName.Contains("HZ_Lamp"))
            {
                ToggleHangzhouLamp();
            }
            else if (hitName.Contains("SG_Lamp"))
            {
                ToggleSingaporeLamp();
            }
            else if (hitName.Contains("HZ_Avatar"))
            {
                _hzBounceTimer = 0.65f;
                ShowWebToast("杭州小人开心蹦了一下!");
            }
            else if (hitName.Contains("SG_Avatar"))
            {
                _sgBounceTimer = 0.65f;
                ShowWebToast("新加坡小人向你比心!");
            }
            else if (hitName.Contains("Fridge"))
            {
                OpenNoteInput();
            }
        }

        private void AnimateStageAndRooms()
        {
            if (stageRoot == null || hangzhouRoom == null || singaporeRoom == null) return;

            _yawCurrent = Mathf.Lerp(_yawCurrent, _yawTarget, Time.deltaTime * 10f);
            stageRoot.rotation = Quaternion.Euler(18f, _yawCurrent, 0f);

            float bob = Mathf.Sin(Time.time * 1.6f) * 0.045f;
            Vector3 hzTarget = _isMerged
                ? new Vector3(-0.90f, bob * 0.5f, 0f)
                : new Vector3(0f, 1.85f + bob, 0f);
            Vector3 sgTarget = _isMerged
                ? new Vector3(0.90f, bob * 0.5f, 0f)
                : new Vector3(0f, -1.85f - bob, 0f);

            hangzhouRoom.localPosition = Vector3.Lerp(hangzhouRoom.localPosition, hzTarget, Time.deltaTime * 6f);
            singaporeRoom.localPosition = Vector3.Lerp(singaporeRoom.localPosition, sgTarget, Time.deltaTime * 6f);

            if (_cam != null)
            {
                float targetZ = _isMerged ? -17.2f : -14.8f;
                Vector3 p = _cam.transform.position;
                p.z = Mathf.Lerp(p.z, targetZ, Time.deltaTime * 5f);
                _cam.transform.position = p;
            }
        }

        private void AnimateAvatars()
        {
            if (hangzhouAvatar != null)
            {
                float idle = Mathf.Sin(Time.time * 2.6f) * 0.025f;
                float bounce = 0f;
                if (_hzBounceTimer > 0f)
                {
                    _hzBounceTimer = Mathf.Max(0f, _hzBounceTimer - Time.deltaTime);
                    bounce = Mathf.Sin((_hzBounceTimer / 0.65f) * Mathf.PI) * 0.42f;
                }
                Vector3 basePos = _hzAvatarBaseLocalPos + (_isMerged ? new Vector3(0.32f, 0f, 0f) : Vector3.zero);
                hangzhouAvatar.localPosition = Vector3.Lerp(
                    hangzhouAvatar.localPosition,
                    basePos + new Vector3(0f, idle + bounce, 0f),
                    Time.deltaTime * 12f
                );
            }

            if (singaporeAvatar != null)
            {
                float idle = Mathf.Sin(Time.time * 2.6f + 1.2f) * 0.025f;
                float bounce = 0f;
                if (_sgBounceTimer > 0f)
                {
                    _sgBounceTimer = Mathf.Max(0f, _sgBounceTimer - Time.deltaTime);
                    bounce = Mathf.Sin((_sgBounceTimer / 0.65f) * Mathf.PI) * 0.42f;
                }
                Vector3 basePos = _sgAvatarBaseLocalPos + (_isMerged ? new Vector3(-0.32f, 0f, 0f) : Vector3.zero);
                singaporeAvatar.localPosition = Vector3.Lerp(
                    singaporeAvatar.localPosition,
                    basePos + new Vector3(0f, idle + bounce, 0f),
                    Time.deltaTime * 12f
                );
            }
        }

        private void AnimateClouds()
        {
            if (cloudGroup == null) return;
            Vector3 targetScale = _isMerged ? Vector3.zero : Vector3.one;
            cloudGroup.localScale = Vector3.Lerp(cloudGroup.localScale, targetScale, Time.deltaTime * 7f);
            cloudGroup.localPosition = new Vector3(Mathf.Sin(Time.time * 0.45f) * 0.35f, 0.05f, -0.25f);
        }

        private void AnimatePaperPlane()
        {
            if (!_planeFlying || paperPlane == null || hangzhouAvatar == null || singaporeAvatar == null) return;

            _planeT += Time.deltaTime * 0.85f;
            Vector3 startPos = (_planeHzToSg ? hangzhouAvatar : singaporeAvatar).position + Vector3.up * 0.55f;
            Vector3 endPos = (_planeHzToSg ? singaporeAvatar : hangzhouAvatar).position + Vector3.up * 0.55f;
            Vector3 midPos = (startPos + endPos) * 0.5f + new Vector3(_planeHzToSg ? 1.1f : -1.1f, 0.4f, -1.6f);

            float t = Mathf.Clamp01(_planeT);
            Vector3 pos = QuadraticBezier(startPos, midPos, endPos, t);
            Vector3 nextPos = QuadraticBezier(startPos, midPos, endPos, Mathf.Clamp01(t + 0.03f));

            paperPlane.position = pos;
            Vector3 dir = nextPos - pos;
            if (dir.sqrMagnitude > 0.0001f)
            {
                paperPlane.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            }

            if (_planeT >= 1f)
            {
                _planeFlying = false;
                paperPlane.gameObject.SetActive(false);
                if (_planeHzToSg) _sgBounceTimer = 0.65f;
                else _hzBounceTimer = 0.65f;
                ShowWebToast(_planeHzToSg ? "纸飞机抵达新加坡小窝!" : "纸飞机飞回杭州小窝!");
                _planeHzToSg = !_planeHzToSg;
            }
        }

        private static Vector3 QuadraticBezier(Vector3 a, Vector3 b, Vector3 c, float t)
        {
            float u = 1f - t;
            return u * u * a + 2f * u * t * b + t * t * c;
        }

        // ===== UI Button Callbacks =====

        public void ToggleMergeRooms()
        {
            _isMerged = !_isMerged;
            if (mergeButtonLabel != null)
            {
                mergeButtonLabel.text = _isMerged ? "Split" : "Merge";
            }
            if (_isMerged)
            {
                _hzBounceTimer = 0.65f;
                _sgBounceTimer = 0.65f;
                ShowWebToast("杭州 + 新加坡合体成一个小窝啦!");
            }
        }

        public void LaunchPaperPlane()
        {
            if (paperPlane == null) return;
            _planeFlying = true;
            _planeT = 0f;
            paperPlane.gameObject.SetActive(true);
        }

        public void ToggleHangzhouLamp()
        {
            _hzLampOn = !_hzLampOn;
            ApplyLampVisuals();
            ShowWebToast(_hzLampOn ? "杭州小窝亮灯啦" : "杭州小窝关灯准备睡觉");
        }

        public void ToggleSingaporeLamp()
        {
            _sgLampOn = !_sgLampOn;
            ApplyLampVisuals();
            ShowWebToast(_sgLampOn ? "新加坡小窝亮灯啦" : "新加坡小窝关灯啦");
        }

        public void ToggleBothLamps()
        {
            bool next = !(_hzLampOn && _sgLampOn);
            _hzLampOn = next;
            _sgLampOn = next;
            ApplyLampVisuals();
            ShowWebToast(next ? "双城小灯已点亮" : "晚安模式: 小灯已关闭");
        }

        public void OpenNoteInput()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            DualCity_OpenNoteInput(gameObject.name, nameof(OnNoteSubmitted), _latestNote);
#else
            OnNoteSubmitted("Remember to drink warm water!");
#endif
        }

        public void OnNoteSubmitted(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            _latestNote = text.Trim();
            _hzBounceTimer = 0.65f;
            _sgBounceTimer = 0.65f;
            Debug.Log($"[DualCity] Sticky note updated: {_latestNote}");
        }

        private void ApplyLampVisuals()
        {
            if (hangzhouLampLight != null) hangzhouLampLight.intensity = _hzLampOn ? 3.2f : 0.25f;
            if (singaporeLampLight != null) singaporeLampLight.intensity = _sgLampOn ? 3.0f : 0.25f;

            if (hangzhouLampBulb != null)
            {
                Color c = _hzLampOn ? new Color(1f, 0.85f, 0.55f) : new Color(0.32f, 0.30f, 0.36f);
                SetMaterialColor(hangzhouLampBulb, c, _hzLampOn ? c * 1.4f : Color.black);
            }

            if (singaporeLampBulb != null)
            {
                Color c = _sgLampOn ? new Color(0.82f, 1f, 0.90f) : new Color(0.30f, 0.34f, 0.36f);
                SetMaterialColor(singaporeLampBulb, c, _sgLampOn ? c * 1.3f : Color.black);
            }
        }

        private static void SetMaterialColor(Renderer r, Color baseColor, Color emissionColor)
        {
            if (r == null) return;
            var mat = r.material;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            else mat.color = baseColor;

            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emissionColor);
            }
        }

        private static void ShowWebToast(string message)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            DualCity_ShowToast(message);
#else
            Debug.Log($"[DualCity Toast] {message}");
#endif
        }
    }
}
