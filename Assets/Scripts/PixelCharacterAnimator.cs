using UnityEngine;

namespace DualCity
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class PixelCharacterAnimator : MonoBehaviour
    {
        [Header("6-Frame Chibi Sheet: 0=Idle0, 1=Idle1, 2=Blink, 3=Cheer, 4=Walk0, 5=Walk1")]
        public Sprite[] frames = new Sprite[6];
        public GameObject heartBubble;

        private SpriteRenderer _sr;
        private Vector3 _homeLocalPos;
        private Vector3 _targetLocalPos;

        private float _breatheTimer;
        private bool _breatheAlt;
        private float _blinkCountdown;
        private float _blinkHoldTimer;
        private float _happyTimer;
        private float _walkAnimTimer;
        private bool _walkAlt;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _homeLocalPos = transform.localPosition;
            _targetLocalPos = _homeLocalPos;
            _blinkCountdown = Random.Range(2.4f, 4.8f);
            if (heartBubble != null) heartBubble.SetActive(false);
        }

        public void SetHomeOffset(Vector3 offsetFromHome)
        {
            _targetLocalPos = _homeLocalPos + offsetFromHome;
        }

        public void TriggerHappy(float duration = 1.25f)
        {
            _happyTimer = duration;
            if (heartBubble != null) heartBubble.SetActive(true);
        }

        private void Update()
        {
            if (frames == null || frames.Length < 6) return;

            // Smooth horizontal/vertical walk toward target
            Vector3 curNoJump = new Vector3(transform.localPosition.x, transform.localPosition.y, transform.localPosition.z);
            float dist = Vector2.Distance(curNoJump, _targetLocalPos);
            bool isWalking = dist > 0.04f && _happyTimer <= 0f;

            Vector3 nextPos;
            if (isWalking)
            {
                float dx = _targetLocalPos.x - curNoJump.x;
                if (Mathf.Abs(dx) > 0.02f) _sr.flipX = dx < 0f;
                nextPos = Vector3.MoveTowards(curNoJump, _targetLocalPos, Time.deltaTime * 2.4f);

                _walkAnimTimer += Time.deltaTime;
                if (_walkAnimTimer >= 0.18f)
                {
                    _walkAnimTimer = 0f;
                    _walkAlt = !_walkAlt;
                }
                _sr.sprite = _walkAlt ? frames[4] : frames[5];
                transform.localPosition = nextPos;
                return;
            }
            else
            {
                _sr.flipX = false;
                nextPos = _targetLocalPos;
            }

            // Happy cheer bounce animation!
            if (_happyTimer > 0f)
            {
                _happyTimer -= Time.deltaTime;
                float jump = Mathf.Abs(Mathf.Sin(_happyTimer * 7.5f)) * 0.34f;
                transform.localPosition = nextPos + new Vector3(0f, jump, 0f);
                _sr.sprite = frames[3];

                if (heartBubble != null)
                {
                    heartBubble.SetActive(true);
                    heartBubble.transform.localPosition = new Vector3(0f, 1.95f + Mathf.Sin(Time.time * 8f) * 0.08f, 0f);
                }

                if (_happyTimer <= 0f)
                {
                    transform.localPosition = nextPos;
                    if (heartBubble != null) heartBubble.SetActive(false);
                }
                return;
            }

            // Idle breathing + natural blinking
            transform.localPosition = nextPos;
            _breatheTimer += Time.deltaTime;
            if (_breatheTimer >= 0.55f)
            {
                _breatheTimer = 0f;
                _breatheAlt = !_breatheAlt;
            }

            if (_blinkHoldTimer > 0f)
            {
                _blinkHoldTimer -= Time.deltaTime;
                _sr.sprite = frames[2];
            }
            else
            {
                _blinkCountdown -= Time.deltaTime;
                if (_blinkCountdown <= 0f)
                {
                    _blinkHoldTimer = 0.14f;
                    _blinkCountdown = Random.Range(2.8f, 5.2f);
                    _sr.sprite = frames[2];
                }
                else
                {
                    _sr.sprite = _breatheAlt ? frames[1] : frames[0];
                }
            }
        }
    }
}
