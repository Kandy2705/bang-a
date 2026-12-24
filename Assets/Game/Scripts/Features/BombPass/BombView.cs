using Game.Features.Gameplay.Core;
using Game.Foundation.Tween;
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

        // lắc (độ), nhịp lắc, phồng, rung (px) của ba mức
        static readonly float[] Sway = { 4, 7, 9 }, Speed = { 3, 7, 16 }, Puff = { .02f, .05f, .09f }, Jitter = { 0, 1.5f, 5 };

        RectTransform _rt;
        public RectTransform Rect => _rt != null ? _rt : _rt = (RectTransform)transform;
        public int Stage { get; private set; }
        public bool Flying { get; private set; }

        Coroutine _move;
        float _pop = 1, _phase;

        public void SetStage(int stage, bool pop = true)
        {
            Stage = Mathf.Clamp(stage, 0, _faces.Length - 1);
            _body.sprite = _faces[Stage];
            _flame.position = _fuseTips[Stage].position;
            if (pop) Tweener.Run(260, k => _pop = 1 + .45f * Mathf.Sin(k * Mathf.PI), () => _pop = 1, this);
        }

        public void Hide() { Stop(); gameObject.SetActive(false); }

        void Stop() { Tweener.Stop(_move); _move = null; Flying = false; }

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
    }
}
