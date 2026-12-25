using UnityEngine;

namespace DualCity
{
    public enum CharacterPose
    {
        IdleStanding = 0,
        BedPhone = 1,
        DeskWork = 2,
        GymWorkout = 3,
        OutdoorStroll = 4
    }

    [RequireComponent(typeof(SpriteRenderer))]
    public class PixelCharacterAnimator : MonoBehaviour
    {
        [Header("Standing Idle (6 frames: 0=Idle0, 1=Idle1, 2=Blink, 3=Cheer, 4=Walk0, 5=Walk1)")]
        public Sprite[] frames = new Sprite[6];

        [Header("Pose-Specific 3-Frame Loops (0=LoopA, 1=LoopB, 2=HappyCheer)")]
        public Sprite[] bedFrames = new Sprite[3];
        public Sprite[] workFrames = new Sprite[3];
        public Sprite[] gymFrames = new Sprite[3];
        public Sprite[] outdoorFrames = new Sprite[3];

        public GameObject heartBubble;

        private SpriteRenderer _sr;
        private BoxCollider2D _col;
        private CharacterPose _pose = CharacterPose.IdleStanding;
        private Vector3 _homeLocalPos;
        private Vector3 _targetLocalPos;

        private float _animTimer;
        private bool _animAlt;
        private float _blinkCountdown;
        private float _blinkHoldTimer;
        private float _happyTimer;
        private float _walkAnimTimer;
        private bool _walkAlt;

        public CharacterPose CurrentPose => _pose;
        public bool CanWalkWhenMerged => _pose == CharacterPose.IdleStanding || _pose == CharacterPose.OutdoorStroll;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _col = GetComponent<BoxCollider2D>();
            _homeLocalPos = transform.localPosition;
            _targetLocalPos = _homeLocalPos;
            _blinkCountdown = Random.Range(2.4f, 4.8f);
            if (heartBubble != null) heartBubble.SetActive(false);
        }

        public void SetPoseAndHome(CharacterPose pose, Vector3 homeLocalPos)
        {
            _pose = pose;
            _homeLocalPos = homeLocalPos;
            _targetLocalPos = homeLocalPos;
            transform.localPosition = homeLocalPos;
            _sr.flipX = false;
            _animTimer = 0f;
            _animAlt = false;

            if (_col != null)
            {
                _col.size = (pose == CharacterPose.BedPhone) ? new Vector2(3.0f, 2.2f) : new Vector2(2.3f, 3.0f);
            }

            ApplyCurrentPoseSprite(happy: _happyTimer > 0f);
        }

        public void SetHomeOffset(Vector3 offsetFromHome)
        {
            if (!CanWalkWhenMerged)
            {
                _targetLocalPos = _homeLocalPos;
                return;
            }
            _targetLocalPos = _homeLocalPos + offsetFromHome;
        }

        public Vector3 GetEffectAnchorWorldPos()
        {
            float yOff = _pose == CharacterPose.BedPhone ? 0.55f : 0.85f;
            return transform.position + new Vector3(0f, yOff, 0f);
        }

        public void TriggerHappy(float duration = 1.25f)
        {
            _happyTimer = duration;
            if (heartBubble != null) heartBubble.SetActive(true);
            ApplyCurrentPoseSprite(happy: true);
        }

        private void Update()
        {
            if (_sr == null) return;

            // Walking only applies to standing/outdoor poses
            if (CanWalkWhenMerged)
            {
                float dist = Vector2.Distance(transform.localPosition, _targetLocalPos);
                if (dist > 0.04f && _happyTimer <= 0f)
                {
                    float dx = _targetLocalPos.x - transform.localPosition.x;
                    if (Mathf.Abs(dx) > 0.02f) _sr.flipX = dx < 0f;
                    transform.localPosition = Vector3.MoveTowards(transform.localPosition, _targetLocalPos, Time.deltaTime * 2.6f);

                    _walkAnimTimer += Time.deltaTime;
                    if (_walkAnimTimer >= 0.18f)
                    {
                        _walkAnimTimer = 0f;
                        _walkAlt = !_walkAlt;
                    }
                    if (frames != null && frames.Length >= 6)
                    {
                        _sr.sprite = _walkAlt ? frames[4] : frames[5];
                    }
                    return;
                }
                _sr.flipX = false;
            }

            // Happy reaction state tailored per pose!
            if (_happyTimer > 0f)
            {
                _happyTimer -= Time.deltaTime;
                float bounceAmp = _pose == CharacterPose.BedPhone ? 0.10f : (_pose == CharacterPose.DeskWork ? 0.16f : 0.34f);
                float jump = Mathf.Abs(Mathf.Sin(_happyTimer * 7.5f)) * bounceAmp;
                transform.localPosition = _targetLocalPos + new Vector3(0f, jump, 0f);
                ApplyCurrentPoseSprite(happy: true);

                if (heartBubble != null)
                {
                    heartBubble.SetActive(true);
                    float bubbleY = _pose == CharacterPose.BedPhone ? 1.45f : 1.95f;
                    heartBubble.transform.localPosition = new Vector3(0f, bubbleY + Mathf.Sin(Time.time * 8f) * 0.08f, 0f);
                }

                if (_happyTimer <= 0f)
                {
                    transform.localPosition = _targetLocalPos;
                    if (heartBubble != null) heartBubble.SetActive(false);
                }
                return;
            }

            transform.localPosition = _targetLocalPos;

            // Normal pose animation loop
            float interval = _pose switch
            {
                CharacterPose.DeskWork => 0.34f,
                CharacterPose.GymWorkout => 0.42f,
                CharacterPose.BedPhone => 0.65f,
                CharacterPose.OutdoorStroll => 0.56f,
                _ => 0.55f
            };

            _animTimer += Time.deltaTime;
            if (_animTimer >= interval)
            {
                _animTimer = 0f;
                _animAlt = !_animAlt;
            }

            if (_pose == CharacterPose.IdleStanding)
            {
                if (_blinkHoldTimer > 0f)
                {
                    _blinkHoldTimer -= Time.deltaTime;
                    if (frames != null && frames.Length > 2) _sr.sprite = frames[2];
                    return;
                }
                _blinkCountdown -= Time.deltaTime;
                if (_blinkCountdown <= 0f)
                {
                    _blinkHoldTimer = 0.14f;
                    _blinkCountdown = Random.Range(2.8f, 5.2f);
                    if (frames != null && frames.Length > 2) _sr.sprite = frames[2];
                    return;
                }
            }

            ApplyCurrentPoseSprite(happy: false);
        }

        private void ApplyCurrentPoseSprite(bool happy)
        {
            switch (_pose)
            {
                case CharacterPose.BedPhone:
                    SetFrom3Frame(bedFrames, happy);
                    break;
                case CharacterPose.DeskWork:
                    SetFrom3Frame(workFrames, happy);
                    break;
                case CharacterPose.GymWorkout:
                    SetFrom3Frame(gymFrames, happy);
                    break;
                case CharacterPose.OutdoorStroll:
                    SetFrom3Frame(outdoorFrames, happy);
                    break;
                default:
                    if (frames != null && frames.Length >= 4)
                        _sr.sprite = happy ? frames[3] : (_animAlt ? frames[1] : frames[0]);
                    break;
            }
        }

        private void SetFrom3Frame(Sprite[] set, bool happy)
        {
            if (set == null || set.Length < 3 || set[0] == null)
            {
                if (frames != null && frames.Length >= 4)
                    _sr.sprite = happy ? frames[3] : (_animAlt ? frames[1] : frames[0]);
                return;
            }
            _sr.sprite = happy ? set[2] : (_animAlt ? set[1] : set[0]);
        }
    }
}
