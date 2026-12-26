using UnityEngine;

namespace DualCity
{
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rectTransform;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreenSize;
        private float _webTopRatio;
        private float _webBottomRatio;

        public float WebTopRatio => _webTopRatio;
        public float WebBottomRatio => _webBottomRatio;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            ApplySafeArea();
        }

        private void Update()
        {
            if (Screen.safeArea != _lastSafeArea ||
                Screen.width != _lastScreenSize.x ||
                Screen.height != _lastScreenSize.y)
            {
                ApplySafeArea();
            }
        }

        // Called from iPhone PWA index.html which measures real CSS env(safe-area-inset-top/bottom)!
        public void SetWebSafeAreaRatios(float topRatio, float bottomRatio)
        {
            _webTopRatio = Mathf.Clamp(topRatio, 0f, 0.14f);
            _webBottomRatio = Mathf.Clamp(bottomRatio, 0f, 0.10f);
            ApplySafeArea();
        }

        private void ApplySafeArea()
        {
            if (_rectTransform == null) _rectTransform = GetComponent<RectTransform>();
            if (Screen.width <= 0 || Screen.height <= 0) return;

            Rect safe = Screen.safeArea;
            _lastSafeArea = safe;
            _lastScreenSize = new Vector2Int(Screen.width, Screen.height);

            Vector2 anchorMin = safe.position;
            Vector2 anchorMax = safe.position + safe.size;
            anchorMin.x /= Screen.width;
            anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width;
            anchorMax.y /= Screen.height;

            // Merge real CSS iOS standalone PWA safe-area insets (Unity WebGL reports Screen.safeArea as full rect!)
            anchorMin.y = Mathf.Max(anchorMin.y, _webBottomRatio);
            anchorMax.y = Mathf.Min(anchorMax.y, 1f - _webTopRatio);

            _rectTransform.anchorMin = anchorMin;
            _rectTransform.anchorMax = anchorMax;
            _rectTransform.offsetMin = Vector2.zero;
            _rectTransform.offsetMax = Vector2.zero;
        }
    }
}
