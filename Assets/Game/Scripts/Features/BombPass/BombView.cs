using Game.Features.Gameplay.Core;
using Game.Foundation.Tween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.BombPass
{
    /// <summary>
    /// Quả bom (nằm sẵn trong prefab BombPassUI): đổi mặt theo ba mức, lửa cháy ở đầu ngòi, càng gần nổ càng rung.
    /// Tâm (pivot) của vật này là tâm thân bom. Kéo FuseTip1..3 để đổi chỗ ngọn lửa của từng mặt.
    /// </summary>
    public class BombView : MonoBehaviour
    {
        [SerializeField] RectTransform _shake;
        [SerializeField] Image _body;
        [SerializeField] Image _glow;
        [SerializeField] RectTransform _flame;
        [SerializeField] Sprite[] _faces;
        [Tooltip("Đầu ngòi của từng mặt bom, ngọn lửa bám theo")] [SerializeField] RectTransform[] _fuseTips;
        [Tooltip("Số giây còn lại, đi theo bom")] [SerializeField] TMP_Text _seconds;
        [Tooltip("Màu số giây của ba mức")] [SerializeField] Color[] _secondColors;

        [Tooltip("Vòng cạn dần: còn được cầm bom bao lâu")] [SerializeField] Image _holdRing;
        [SerializeField] GameObject _hold;
        [SerializeField] Color _holdColor, _holdLateColor;

        // lắc (độ), nhịp lắc, phồng, rung (px) của ba mức
        static readonly float[] Sway = { 4, 7, 9 }, Speed = { 3, 7, 16 }, Puff = { .02f, .05f, .09f }, Jitter = { 0, 1.5f, 5 };

        RectTransform _rt;
        public RectTransform Rect => _rt != null ? _rt : _rt = (RectTransform)transform;
        public int Stage { get; private set; }
        public bool Flying { get; private set; }

        Coroutine _move;
        float _pop = 1, _phase;
        float _left = -1, _most;   // ms còn lại; lúc bom chưa tới tay người đầu tiên thì số đứng yên ở _most
        int _shown = -1;
        float _holdLeft, _holdMax;
        Vector2 _secondsAt;
        float _side;     // 0: số nằm bên trái bom, 1: sang bên phải vì bom sát mép trái màn hình

        /// <summary>Số giây trên bom vừa đổi.</summary>
        public event System.Action<int> SecondPassed;
        public int SecondsShown => _shown;

        void Awake() => _secondsAt = _seconds.transform.localPosition;

        /// <summary>Đặt lại đồng hồ theo trọng tài: còn <paramref name="left"/> ms nữa nổ, số hiện ra không quá <paramref name="most"/>.</summary>
        public void SetFuse(float left, float most = float.MaxValue) { _left = left; _most = most; ShowSeconds(); }

        /// <summary>Bắt đầu đếm giờ cầm bom của người vừa nhận.</summary>
        public void StartHold(float ms) { _holdLeft = _holdMax = ms; ShowHold(); }

        void ShowHold()
        {
            _hold.SetActive(_holdLeft > 0 && !Flying);
            if (_holdMax <= 0) return;
            _holdRing.fillAmount = _holdLeft / _holdMax;
            _holdRing.color = _holdLeft <= 1000 ? _holdLateColor : _holdColor;
        }

        void ShowSeconds()
        {
            _seconds.gameObject.SetActive(_left >= 0);
            if (_left < 0) return;
            int s = Mathf.CeilToInt(Mathf.Min(_left, _most) / 1000), before = _shown;
            _seconds.color = _secondColors[s <= 3 ? 2 : Mathf.Min(Stage, 1)];
            if (s == before) return;
            _shown = s;
            _seconds.text = s.ToString();
            if (s < before) SecondPassed?.Invoke(s);
        }

        public void SetStage(int stage, bool pop = true)
        {
            Stage = Mathf.Clamp(stage, 0, _faces.Length - 1);
            _body.sprite = _faces[Stage];
            _flame.position = _fuseTips[Stage].position;
            if (pop) Tweener.Run(260, k => _pop = 1 + .45f * Mathf.Sin(k * Mathf.PI), () => _pop = 1, this);
        }

        public void Hide() { Stop(); _left = -1; _shown = -1; gameObject.SetActive(false); }

        void Stop() { Tweener.Stop(_move); _move = null; Flying = false; _holdLeft = 0; _hold.SetActive(false); }

        /// <summary>Đứng yên ở một chỗ (đang bay thì thôi, để tới nơi đã).</summary>
        public void StayAt(Vector2 pos) { if (!Flying) Rect.anchoredPosition = pos; }

        /// <summary>Hiện ra ở giữa sân, nảy tại chỗ rồi bay tới người cầm đầu tiên trong nửa giây cuối.</summary>
        public void Drop(Vector2 from, System.Func<Vector2> to, float ms, float height)
        {
            Stop();
            gameObject.SetActive(true);
            SetStage(BombStage.Calm, false);
            Flying = true;
            float fly = Mathf.Min(560, ms * .5f), wait = ms - fly;
            _move = Tweener.Run(ms, k =>
            {
                float t = k * ms;
                if (t < wait)
                {
                    _pop = Tweener.Keys(t / 350f, new[] { 0, .6f, 1 }, new[] { 0, 1.35f, 1.15f });
                    Rect.anchoredPosition = from + new Vector2(0, Mathf.Abs(Mathf.Sin(t / 260f)) * height * .25f);
                    return;
                }
                _pop = 1;
                Arc(from, to(), (t - wait) / fly, height);
            }, () => { Flying = false; Rect.localEulerAngles = Vector3.zero; }, this);
        }

        /// <summary>Bay vòng cung, xoay một vòng, tới nơi thì nảy nhẹ.</summary>
        public void Fly(Vector2 from, System.Func<Vector2> to, float ms, float height, System.Action landed)
        {
            Stop();
            gameObject.SetActive(true);
            Flying = true;
            _move = Tweener.Run(ms, k => Arc(from, to(), k, height), () =>
            {
                Flying = false;
                Rect.localEulerAngles = Vector3.zero;
                Tweener.Run(200, k => _pop = 1 - .22f * Mathf.Sin(k * Mathf.PI), () => _pop = 1, this);
                landed?.Invoke();
            }, this);
        }

        void Arc(Vector2 a, Vector2 b, float k, float height)
        {
            Rect.anchoredPosition = Vector2.Lerp(a, b, k) + new Vector2(0, height * 4 * k * (1 - k));
            Rect.localEulerAngles = new Vector3(0, 0, (b.x < a.x ? 360 : -360) * Tweener.EaseInOut(k));
        }

        void Update()
        {
            if (_left >= 0) { _left = Mathf.Max(0, _left - Time.deltaTime * 1000); ShowSeconds(); }
            if (_holdLeft > 0) { _holdLeft = Mathf.Max(0, _holdLeft - Time.deltaTime * 1000); ShowHold(); }
            _phase += Time.deltaTime * Speed[Stage];
            float t = Time.time;
            _shake.localEulerAngles = new Vector3(0, 0, Flying ? 0 : Sway[Stage] * Mathf.Sin(_phase));
            _shake.localScale = Vector3.one * (_pop * (1 + Puff[Stage] * (.5f + .5f * Mathf.Sin(_phase * 1.3f))));
            float j = Jitter[Stage];
            _shake.anchoredPosition = new Vector2(Mathf.Sin(t * 71) * j, Mathf.Sin(t * 83 + 1) * j);
            _flame.localScale = Vector3.one * (1 + .16f * Mathf.Sin(t * 23) + .1f * Mathf.Sin(t * 37));
            _flame.localEulerAngles = new Vector3(0, 0, 8 * Mathf.Sin(t * 17));
            _glow.color = new Color(1, 1, 1, Stage == 0 ? 0 : Stage == 1 ? .35f + .15f * Mathf.Sin(_phase) : .7f + .3f * Mathf.Sin(_phase));
        }

        // bom xoay lúc bay, số vẫn đứng thẳng ở một bên; mấy giây cuối nhún theo từng giây
        void LateUpdate()
        {
            var t = _seconds.transform;
            t.rotation = Rect.parent.rotation;
            var room = ((RectTransform)Rect.parent).rect;
            float k = Rect.localScale.x;
            Vector2 at = Rect.localPosition;
            bool right = at.x + (_secondsAt.x - 75) * k < room.xMin;
            _side = Mathf.MoveTowards(_side, right ? 1 : 0, Time.deltaTime * 8);
            // bên phải thì thấp xuống một chút để tránh ngọn lửa
            at += Vector2.Lerp(_secondsAt, new Vector2(-_secondsAt.x, _secondsAt.y - 35), _side) * k;
            at.y = Mathf.Min(at.y, room.yMax - 65 * k);
            t.position = Rect.parent.TransformPoint(at);
            float beat = Stage == 2 && _left > 0 ? _left % 1000 / 1000 : 0;
            t.localScale = Vector3.one * (1 + .35f * beat * beat);
        }
    }
}
