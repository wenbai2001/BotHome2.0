using UnityEngine;

namespace DualCity
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class PixelFloatingParticle : MonoBehaviour
    {
        public float lifetime = 1.2f;
        public float riseSpeed = 1.35f;
        public float swayAmplitude = 0.18f;
        public float swayFreq = 5f;
        public bool bounceFall = false;

        private SpriteRenderer _sr;
        private float _age;
        private float _startX;
        private float _vy = 2.6f;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _startX = transform.position.x;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            float t = _age / lifetime;
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }

            if (bounceFall)
            {
                _vy -= 9.5f * Time.deltaTime;
                transform.position += new Vector3(swayAmplitude * Time.deltaTime * 4f, _vy * Time.deltaTime, 0f);
            }
            else
            {
                float x = _startX + Mathf.Sin(_age * swayFreq) * swayAmplitude;
                float y = transform.position.y + riseSpeed * Time.deltaTime;
                transform.position = new Vector3(x, y, transform.position.z);
            }

            Color c = _sr.color;
            c.a = t < 0.7f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.7f) / 0.3f);
            _sr.color = c;
        }
    }
}
