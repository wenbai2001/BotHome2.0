using UnityEngine;

namespace DualCity
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class PixelSpriteAnimator : MonoBehaviour
    {
        public Sprite[] frames;
        public float framesPerSecond = 4f;
        public bool randomizePhase = true;
        public float bobAmplitude = 0f;
        public float bobSpeed = 2f;

        private SpriteRenderer _sr;
        private float _timer;
        private int _index;
        private Vector3 _baseLocalPos;
        private float _phase;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _baseLocalPos = transform.localPosition;
            _phase = randomizePhase ? Random.Range(0f, 6.28f) : 0f;
            if (frames != null && frames.Length > 0)
            {
                _index = randomizePhase ? Random.Range(0, frames.Length) : 0;
                _sr.sprite = frames[_index];
            }
        }

        private void Update()
        {
            if (frames != null && frames.Length > 1 && framesPerSecond > 0f)
            {
                _timer += Time.deltaTime;
                float step = 1f / framesPerSecond;
                if (_timer >= step)
                {
                    _timer -= step;
                    _index = (_index + 1) % frames.Length;
                    _sr.sprite = frames[_index];
                }
            }

            if (bobAmplitude > 0f)
            {
                float dy = Mathf.Sin(Time.time * bobSpeed + _phase) * bobAmplitude;
                transform.localPosition = _baseLocalPos + new Vector3(0f, dy, 0f);
            }
        }
    }
}
