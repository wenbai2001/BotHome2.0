using UnityEngine;

namespace DualCity
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class AmbientMoteAnimator : MonoBehaviour
    {
        public Vector2 boundsHalfSize = new Vector2(6.2f, 4.4f);
        public float driftSpeed = 0.25f;
        public float twinkleSpeed = 2.2f;
        public float baseAlpha = 0.55f;

        private SpriteRenderer _sr;
        private Vector3 _origin;
        private float _phaseX;
        private float _phaseY;
        private float _phaseA;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _origin = transform.localPosition;
            _phaseX = Random.Range(0f, 6.28f);
            _phaseY = Random.Range(0f, 6.28f);
            _phaseA = Random.Range(0f, 6.28f);
        }

        private void Update()
        {
            float t = Time.time;
            float x = _origin.x + Mathf.Sin(t * driftSpeed + _phaseX) * 0.65f;
            float y = _origin.y + Mathf.Cos(t * driftSpeed * 0.85f + _phaseY) * 0.45f;
            x = Mathf.Clamp(x, -boundsHalfSize.x, boundsHalfSize.x);
            y = Mathf.Clamp(y, -boundsHalfSize.y, boundsHalfSize.y);
            transform.localPosition = new Vector3(x, y, 0f);

            if (_sr != null)
            {
                Color c = _sr.color;
                c.a = baseAlpha * (0.45f + 0.55f * Mathf.Sin(t * twinkleSpeed + _phaseA));
                _sr.color = c;
            }
        }
    }
}
