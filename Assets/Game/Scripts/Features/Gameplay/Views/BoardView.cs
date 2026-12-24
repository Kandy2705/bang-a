using System;
using System.Collections.Generic;
using System.Linq;
using Game.Foundation.Tween;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Game.Features.Gameplay.Views
{
    /// <summary>
    /// Sàn chơi: ảnh phòng (thảm tròn vẽ sẵn), nhân vật ngồi đều trên elip quanh tâm và các hiệu ứng
    /// (prefab Gameplay/Prefabs/BoardView). Toạ độ tính kiểu màn hình (y hướng xuống), điểm của mỗi người là chân.
    /// </summary>
    public class BoardView : MonoBehaviour
    {
        [Header("Lớp")]
        [SerializeField] RectTransform _floor;
        [SerializeField] RectTransform _players;
        [SerializeField] RectTransform _fx;
        [SerializeField] TimerView _timer;
        [Header("Prefab")]
        [SerializeField] PlayerView _playerPrefab;
        [SerializeField] BangFxView _bangPrefab;
        [SerializeField] ShoutFxView _shoutPrefab;
        [SerializeField] FloatTextView _floatPrefab;
        [SerializeField] Image _popPrefab;
        [SerializeField] Image _flyGunPrefab;
        [Header("Hiệu ứng bắn trúng")]
        [SerializeField] Sprite _tracerSprite;
        [SerializeField] Sprite _hitSprite;
        [SerializeField] Sprite _hitRingSprite;
        [Header("Hình sàn")]
        [SerializeField] Sprite _room;

        readonly List<PlayerView> _views = new List<PlayerView>();
        Vector2[] _pos = new Vector2[0];
        float _w, _h, _cx, _cy, _rx, _ry;
        int _gunAt = -1, _gunAim = -1;
        bool _gunBusy;

        public float S { get; private set; } = 300;
        public bool Portrait { get; private set; }
        public TimerView Timer => _timer;
        public IReadOnlyList<PlayerView> Players => _views;
        public event Action<int> Picked;
        public event Action<bool> LayoutChanged;

        RectTransform Root => (RectTransform)transform;

        /* ---------- dựng ---------- */
        public void Build(IList<(string name, CharacterData look, bool me)> players)
        {
            Clear();
            for (int i = 0; i < players.Count; i++)
            {
                var v = Instantiate(_playerPrefab, _players);
                v.name = "Player " + players[i].name;
                v.Setup(i, players[i].name, players[i].look, players[i].me);
                v.Picked += idx => Picked?.Invoke(idx);
                _views.Add(v);
            }
            _w = _h = 0;
            Layout();
        }

        public void Clear()
        {
            foreach (var v in _views) if (v != null) Destroy(v.gameObject);
            _views.Clear();
            foreach (Transform ch in _fx) Destroy(ch.gameObject);
            _gunAt = -1;
        }

        void Update()
        {
            var r = Root.rect;
            if (Mathf.Abs(r.width - _w) > .5f || Mathf.Abs(r.height - _h) > .5f) Layout();
        }

        public Vector2 ToUI(Vector2 p) => new Vector2(p.x - _w / 2, _h / 2 - p.y);

        public void Layout()
        {
            _w = Root.rect.width; _h = Root.rect.height;
            if (_w <= 0 || _h <= 0) return;
            Portrait = _w < _h * 1.05f;
            int n = Mathf.Max(1, _views.Count);
            float crowd = Mathf.Clamp01((n - 3) / 5f);   // 3 người: 0, 8 người: 1
            if (!Portrait)
            {
                // khung 1920×1080: elip ~560×300 quanh (960, 560); nhân vật 320 (3 người) → 240 (8 người)
                S = Mathf.Min(_h * Mathf.Lerp(.296f, .222f, crowd), _w * Mathf.Lerp(.2f, .145f, crowd));   // màn gần vuông: thu theo bề ngang cho khỏi chen nhau
                // vòng ngồi giãn ra (dưới thấp hơn) để vòng đếm ngược ở giữa không đè lên ai
                // bên trái có bảng điểm nên cả vòng dời sang phải một chút; ít người thì thu lại cho khỏi đè nút Á
                _cx = _w * (n <= 6 ? .54f : .553f); _cy = _h * .62f;
                _rx = Mathf.Min(_w * (n <= 6 ? .275f : .31f), _h * .58f); _ry = _h * .28f;
            }
            else
            {
                S = Mathf.Min(_w * Mathf.Lerp(.3f, .22f, crowd), _h * Mathf.Lerp(.16f, .135f, crowd));
                _cx = _w / 2; _cy = _h * .55f;
                _rx = _w * .34f; _ry = Mathf.Min(_h * .22f, _w * .5f);
            }
            BuildFloor();

            // vòng đếm ngược nằm giữa thảm, ai cũng nhìn thấy
            var trt = (RectTransform)_timer.transform;
            trt.anchorMin = trt.anchorMax = trt.pivot = new Vector2(.5f, .5f);
            trt.anchoredPosition = ToUI(new Vector2(_cx, _cy - S * .35f));
            trt.SetAsLastSibling();
            _timer.SetSize(Mathf.Clamp(Mathf.Min(_rx, _ry) * .75f, 120, 260));

            _pos = new Vector2[_views.Count];
            for (int i = 0; i < _views.Count; i++)
            {
                float a = (90 + i * 360f / _views.Count) * Mathf.Deg2Rad;
                _pos[i] = new Vector2(_cx + Mathf.Cos(a) * _rx, _cy + Mathf.Sin(a) * _ry);
                _views[i].Rect.anchoredPosition = ToUI(_pos[i]);
                _views[i].SetSize(S);
            }
            // người ở gần (thấp hơn trên màn hình) vẽ đè lên người ở xa
            foreach (var (v, k) in _views.Select((v, k) => (v, k)).OrderBy(t => _pos[t.k].y)) v.transform.SetAsLastSibling();
            if (_gunAt >= 0 && !_gunBusy) _views[_gunAt].SetGunAngle(AngleTo(_gunAt, _gunAim));
            LayoutChanged?.Invoke(Portrait);
        }

        /// <summary>Vị trí phía trên vòng, dùng để đặt thông báo giữa lượt.</summary>
        public Vector2 ToastAnchor => ToUI(new Vector2(_cx, _cy - _ry - S * 1.1f));

        void BuildFloor()
        {
            if (_floor.childCount > 0) return;
            var go = new GameObject("Room", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
            var im = go.GetComponent<Image>();
            im.sprite = _room; im.raycastTarget = false;
            var rt = im.rectTransform;
            rt.SetParent(_floor, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var fit = go.GetComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = _room != null ? _room.rect.width / _room.rect.height : 16f / 9f;
        }

        /* ---------- súng ---------- */
        Vector2 Chest(int i) => _pos[i] - new Vector2(0, S * .45f);

        float AngleTo(int from, int to)
        {
            var a = Chest(from);
            var b = to < 0 ? new Vector2(_cx, _cy - S * .45f) : Chest(to);
            // chưa ngắm ai mà ngồi thẳng trên / dưới tâm: chĩa chếch sang phải, kẻo súng dựng đứng che mặt
            if (to < 0 && Mathf.Abs(b.x - a.x) < S * .3f) return b.y < a.y ? -30 : 30;
            return Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
        }

        public void GiveGun(int i, bool animate = true)
        {
            foreach (var v in _views) v.TakeGun();
            _gunAt = i; _gunAim = -1; _lastMouse = Vector2.zero;   // cầm súng là chĩa ngay về phía chuột đang đứng
            _views[i].GiveGun(AngleTo(i, -1), animate);
        }

        public void Aim(int to, float ms = 300)
        {
            if (_gunAt < 0) return;
            _gunAim = to;
            _views[_gunAt].SetGunAngle(AngleTo(_gunAt, to));
        }

        Vector2 _lastMouse;

        /// <summary>
        /// Súng của người đang cầm chĩa theo con chuột; trên điện thoại thì theo ngón tay đang đặt trên màn hình
        /// (nhấc tay thì giữ nguyên hướng). Gọi mỗi khung hình trong lúc bạn ngắm.
        /// </summary>
        public void AimAtPointer()
        {
            if (_gunAt < 0 || _gunBusy || !Pointer(out var screen)) return;
            var canvas = GetComponentInParent<Canvas>();
            var cam = canvas == null || canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.rootCanvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Root, screen, cam, out var local)) return;
            local -= Root.rect.center;
            var d = new Vector2(local.x + _w / 2, _h / 2 - local.y) - Chest(_gunAt);
            if (d.magnitude < S * .25f) return;   // ngay trên người mình thì không rõ hướng
            _views[_gunAt].SetGunAngle(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }

        /// <summary>Vị trí ngón tay hoặc chuột trên màn hình. false: không có gì mới để ngắm theo.</summary>
        bool Pointer(out Vector2 p)
        {
#if ENABLE_INPUT_SYSTEM
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.isPressed) { p = touch.primaryTouch.position.ReadValue(); return true; }
            p = Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
            if (Application.isMobilePlatform || Mouse.current == null) return false;
#else
            p = Input.mousePosition;
            if (Input.touchCount > 0) { p = Input.GetTouch(0).position; return true; }
            if (Application.isMobilePlatform) return false;
#endif
            if (p == Vector2.zero || p == _lastMouse) return false;   // chuột đứng yên thì giữ hướng cũ
            _lastMouse = p;
            return true;
        }

        public void PassGun(int from, int to, Action done)
        {
            _views[from].TakeGun();
            _gunBusy = true;
            var fly = Instantiate(_flyGunPrefab, _fx);
            fly.rectTransform.sizeDelta = new Vector2(S * .5f, S * .32f);
            Vector2 a = Chest(from), b = Chest(to);
            Tweener.Run(650, k =>
            {
                float e = Tweener.EaseInOut(k);
                fly.rectTransform.anchoredPosition = ToUI(Vector2.Lerp(a, b, e) + new Vector2(0, -S * .4f * Mathf.Sin(e * Mathf.PI)));
                fly.rectTransform.localEulerAngles = new Vector3(0, 0, -720 * e);
                fly.rectTransform.localScale = Vector3.one * (1 + .4f * Mathf.Sin(e * Mathf.PI));
            }, () => { Destroy(fly.gameObject); _gunBusy = false; GiveGun(to); done?.Invoke(); }, this);
        }

        /// <summary>blocked: người đang bị cấm bắn, hiện mờ đi (-1 = không có).</summary>
        public void SetPickable(bool on, int except, int blocked = -1)
        {
            for (int i = 0; i < _views.Count; i++)
            {
                _views[i].Pickable = on && i != except && i != blocked;
                _views[i].Blocked = on && i == blocked;
            }
        }

        /* ---------- hiệu ứng ---------- */
        public void Bang(int from, int to)
        {
            Vector2 a = Chest(from), b = Chest(to);
            float deg = AngleTo(from, to), ang = deg * Mathf.Deg2Rad;
            var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            var tip = a + dir * S * .55f;
            _views[from].SetGunAngle(deg);
            _views[from].Recoil();

            var pop = Instantiate(_popPrefab, _fx);
            pop.rectTransform.sizeDelta = Vector2.one * S * .4f;
            pop.rectTransform.anchoredPosition = ToUI(tip);
            Tweener.Run(320, k =>
            {
                pop.rectTransform.localScale = Vector3.one * Tweener.Keys(k, new[] { 0, .5f, 1 }, new[] { 0, 1.2f, .6f });
                pop.rectTransform.localEulerAngles = new Vector3(0, 0, -40 * k);
                pop.color = new Color(1, 1, 1, k < .5f ? 1 : 1 - (k - .5f) * 2);
            }, () => Destroy(pop.gameObject), pop);

            Shot(tip, b, to);

            // chữ BANG! cạnh súng, hướng về mục tiêu
            var bpos = tip + dir * S * .55f;
            float bw = S * 1.13f, bh = bw * .625f;
            bpos.x = Mathf.Clamp(bpos.x, bw / 2 + 6, _w - bw / 2 - 6);
            bpos.y = Mathf.Clamp(bpos.y, bh / 2 + 6, _h - bh / 2 - 6);
            var burst = Instantiate(_bangPrefab, _fx);
            ((RectTransform)burst.transform).anchoredPosition = ToUI(bpos);
            burst.Play(S, deg);

            float sh = S * .03f;
            Tweener.Run(260, k => Root.anchoredPosition = k >= 1 ? Vector2.zero : new Vector2(Mathf.Sin(k * 40) * sh, Mathf.Cos(k * 33) * sh) * (1 - k),
                () => Root.anchoredPosition = Vector2.zero, this);
        }

        /* ---------- đường đạn và hiệu ứng trúng ---------- */
        const float TravelMs = 140;

        Image FxImage(string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var im = go.GetComponent<Image>();
            im.sprite = sprite; im.color = color; im.raycastTarget = false;
            im.rectTransform.SetParent(_fx, false);
            return im;
        }

        /// <summary>Viên đạn bay từ nòng súng tới người bị bắn, để lại vệt sáng; tới nơi thì nổ, vòng đỏ loang và người đó giật mình.</summary>
        void Shot(Vector2 tip, Vector2 hit, int to)
        {
            var d = hit - tip;
            float len = d.magnitude, deg = -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;   // UI: y hướng lên
            var mid = (tip + hit) / 2;

            // vệt đạn: thanh sáng dài dần từ nòng súng tới mục tiêu rồi mờ đi
            var trail = FxImage("Tracer", _tracerSprite, new Color(1f, .95f, .55f, 1));
            var trt = trail.rectTransform;
            trt.pivot = new Vector2(0, .5f);
            trt.anchoredPosition = ToUI(tip);
            trt.localEulerAngles = new Vector3(0, 0, deg);
            float thick = Mathf.Max(10, S * .07f);
            Tweener.Run(TravelMs + 260, k =>
            {
                float t = k * (TravelMs + 260);
                float grow = Mathf.Clamp01(t / TravelMs);
                trt.sizeDelta = new Vector2(len * grow, thick * (t < TravelMs ? 1 : 1 - (t - TravelMs) / 260 * .6f));
                trail.color = new Color(1f, .95f, .55f, t < TravelMs ? 1 : 1 - (t - TravelMs) / 260);
            }, () => Destroy(trail.gameObject), trail);

            // đầu đạn sáng chạy dọc vệt
            var bullet = FxImage("Bullet", _popPrefab != null ? _popPrefab.sprite : null, Color.white);
            bullet.rectTransform.sizeDelta = Vector2.one * S * .22f;
            Tweener.Run(TravelMs, k => bullet.rectTransform.anchoredPosition = ToUI(Vector2.Lerp(tip, hit, k)), () => Destroy(bullet.gameObject), bullet);

            Tweener.Delay(TravelMs, () =>
            {
                if (to >= _views.Count) return;
                _views[to].HitFlash();
                _views[to].Shot = true;

                // vụ nổ trên ngực người bị bắn
                var burst = FxImage("HitBurst", _hitSprite != null ? _hitSprite : (_popPrefab != null ? _popPrefab.sprite : null), Color.white);
                var brt = burst.rectTransform;
                brt.sizeDelta = Vector2.one * S * .9f;
                brt.anchoredPosition = ToUI(hit);
                burst.preserveAspect = true;
                float spin = UnityEngine.Random.Range(-30f, 30f);
                Tweener.Run(520, k =>
                {
                    brt.localScale = Vector3.one * Tweener.Keys(k, new[] { 0, .3f, 1 }, new[] { .2f, 1.25f, 1.4f });
                    brt.localEulerAngles = new Vector3(0, 0, spin * k);
                    burst.color = new Color(1, 1, 1, k < .45f ? 1 : 1 - (k - .45f) / .55f);
                }, () => Destroy(burst.gameObject), burst);

                // vòng đỏ loang ra dưới chân
                var ring = FxImage("HitRing", _hitRingSprite, _hitRingSprite != null ? Color.white : new Color(1, .3f, .35f, .8f));
                var rrt = ring.rectTransform;
                rrt.anchoredPosition = ToUI(_pos[to]);
                Tweener.Run(600, k =>
                {
                    float e = Tweener.EaseOut(k);
                    rrt.sizeDelta = new Vector2(S * (.6f + 1.2f * e), S * (.3f + .6f * e));
                    ring.color = new Color(ring.color.r, ring.color.g, ring.color.b, 1 - k);
                }, () => Destroy(ring.gameObject), ring);

                // giật nhẹ cả sàn
                float sh2 = S * .04f;
                Tweener.Run(220, k => Root.anchoredPosition = k >= 1 ? Vector2.zero : new Vector2(Mathf.Sin(k * 50) * sh2, Mathf.Cos(k * 41) * sh2) * (1 - k),
                    () => Root.anchoredPosition = Vector2.zero, this);
            }, this);
        }

        const float HintBottom = .125f;   // mép dưới ô gợi ý trên màn ngang, tính theo chiều cao màn hình

        /// <summary>Người i hét Á: đổi tư thế, chữ Á xanh (đúng) hoặc đỏ (sai) trên đầu.</summary>
        public void Yell(int i, bool correct = true)
        {
            _views[i].Yell();
            var fx = Instantiate(_shoutPrefab, _fx);
            var at = _pos[i] - new Vector2(0, S * 1.05f);
            if (!Portrait && at.y - S * .3f < _h * HintBottom)   // hàng trên của màn ngang: trên đầu là ô gợi ý che mất chữ, nên để chữ bên trái đầu
                at = new Vector2(Mathf.Max(S * .3f, _pos[i].x - S * .62f), Mathf.Max(_pos[i].y - S * .8f, _h * HintBottom + S * .36f));
            ((RectTransform)fx.transform).anchoredPosition = ToUI(at);
            fx.Play(S, correct);
        }

        public void Aura(int i, bool red) => _views[i].Aura(red);
        public void AurasOff() { foreach (var v in _views) { v.AuraOff(); v.Shot = false; } }
        public void SetScore(int i, int value, bool bump = true) => _views[i].SetScore(value, bump);

        /// <summary>Chữ bay lên trên đầu nhân vật. sizeK: cỡ chữ theo S.</summary>
        public void Float(int i, string text, Color color, float sizeK, float dx = 0, float dy = 0)
        {
            var f = Instantiate(_floatPrefab, _fx);
            Put(f, FloatAt(i, sizeK, dx, dy));
            f.Play(text, color, S * sizeK, S);
        }

        /// <summary>Người i bấm chậm: hình chữ Chậm!, kèm chữ −1 nếu ván có trừ điểm. Hai chữ nằm trên đầu nhân vật, không đè nhau.</summary>
        public void FloatLate(int i, Color color, bool penalty)
        {
            const float sizeK = .55f;
            var foot = _pos[i];
            var late = Instantiate(_floatPrefab, _fx);
            float width = late.ShowLate(S);
            float room = foot.y / S;   // từ chân nhân vật lên mép trên màn hình; đầu nhân vật cao cỡ .75
            if (!penalty || room >= 1.6f)
            {
                // đủ chỗ: −1 ở trên, Chậm! ở dưới
                float up = penalty ? .53f : .6f;
                float rise = Mathf.Clamp(room - (penalty ? 1.17f : .85f), .1f, FloatTextView.Rise);
                if (!penalty) up = Mathf.Max(up, .95f - rise * .5f);
                float half = width * FloatTextView.Pop / 2;
                float x = Mathf.Clamp(foot.x, half, Mathf.Max(half, _w - half));   // điện thoại dọc: người ngồi sát mép không bị cắt chữ
                Put(late, new Vector2(x, foot.y - up * S)); late.Fly(S, rise);
                if (!penalty) return;
                var score = Instantiate(_floatPrefab, _fx);
                Put(score, new Vector2(foot.x, foot.y - .95f * S)); score.Play("−1", color, S * sizeK, S, rise);
            }
            else
            {
                // hàng trên sát mép màn hình: xếp −1 và Chậm! cạnh nhau, nhỏ hơn một chút, chỉ nhích lên nhẹ
                const float scale = .85f, pop = 1.15f, rise = .06f, scoreW = .48f, gap = .13f;
                float lateW = width / S, total = (scoreW + gap + lateW) * scale;
                float y = foot.y - .95f * S;
                Put(late, new Vector2(foot.x + (total - lateW * scale) / 2 * S, y)); late.Fly(S, rise, pop, scale);
                var score = Instantiate(_floatPrefab, _fx);
                Put(score, new Vector2(foot.x - (total - scoreW * scale) / 2 * S, y)); score.Play("−1", color, S * sizeK, S, rise, pop, scale);
            }
        }

        void Put(FloatTextView f, Vector2 at) => ((RectTransform)f.transform).anchoredPosition = ToUI(at);

        Vector2 FloatAt(int i, float sizeK, float dx, float dy)
        {
            var at = _pos[i] + new Vector2(dx * S, -S * .95f + dy * S);
            at.y = Mathf.Max(at.y, S * (FloatTextView.Rise + sizeK * .7f));   // người ngồi hàng trên: hạ xuống cho chữ khỏi bay ra ngoài màn hình
            return at;
        }
    }
}
