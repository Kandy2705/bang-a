using System;
using Game.Features.Online.Voice;
using Game.Foundation.Tween;
using Game.Foundation.UI.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.Gameplay.Views
{
    /// <summary>
    /// Một nhân vật ngồi quanh vòng (prefab Gameplay/Prefabs/PlayerView).
    /// Gốc (pivot) nằm ở chân; S là cạnh khung hình nhân vật. Ba tư thế vẽ sẵn: ngồi, cầm súng, hét Á.
    /// </summary>
    public class PlayerView : MonoBehaviour
    {
        [Header("Thân")]
        [SerializeField] RectTransform _bob;
        [SerializeField] Image _body;
        [SerializeField] Image _exclaim;
        [Header("Vòng dưới chân và hào quang")]
        [SerializeField] Image _ring;
        [SerializeField] Image _aura;
        [SerializeField] Image _targetMark;
        [SerializeField] Sprite _ringSeat, _ringMe, _ringGold, _ringGreen, _ringRed;
        [SerializeField] Sprite _auraGreen, _auraRed;
        [Header("Tên và điểm")]
        [SerializeField] RectTransform _tag;
        [SerializeField] TMP_Text _name;
        [SerializeField] RectTransform _scoreBg;
        [SerializeField] TMP_Text _score;
        [Header("Chạm để bắn")]
        [SerializeField] PressArea _hit;
        [SerializeField] Color _meNameColor = new Color(1f, .561f, .671f);

        public int Index { get; private set; }
        public bool IsMe { get; private set; }
        public Color Color { get; private set; }
        public CharacterData Look { get; private set; }
        public bool HasGun { get; private set; }
        public bool Pickable { get; set; }
        /// <summary>Đang bị cấm bắn: hiện mờ, chạm vào vẫn báo Picked để màn chơi nhắc chọn người khác.</summary>
        public bool Blocked { get; set; }
        public float S { get; private set; } = 300;
        public event Action<int> Picked;

        RectTransform _rt;
        public RectTransform Rect => _rt != null ? _rt : _rt = (RectTransform)transform;

        static readonly Color BlockedTint = new Color(.5f, .5f, .56f, .55f);

        float _bobPhase, _yellUntil, _shakeX, _gunAngle, _pop = 1;
        bool _hover;
        int _flash;            // 0 không, 1 xanh (đúng), 2 đỏ (sai)
        int _shownScore = int.MinValue;
        Coroutine _auraAnim;

        public void Setup(int index, string playerName, CharacterData look, bool isMe)
        {
            Index = index; IsMe = isMe; Look = look; Color = look != null ? look.Shirt : Color.white;
            _bobPhase = index * .37f;
            if (look != null) _body.sprite = look.Normal;
            BuildAim();
            // Baloo2 có dòng cao hơn thanh tên: để Ellipsis thì TMP cắt mất cả dòng (thanh trống trơn).
            // Cho tràn theo chiều dọc, không xuống dòng, tên dài thì tự rút gọn.
            _name.overflowMode = TextOverflowModes.Overflow;
            _name.textWrappingMode = TextWrappingModes.NoWrap;
            _name.text = Short(playerName, 10);
            _name.color = isMe ? _meNameColor : Color.white;
            if (isMe) MarkMe();
            _aura.color = new Color(1, 1, 1, 0);
            _targetMark.color = new Color(1, 1, 1, 0);
            _exclaim.color = new Color(1, 1, 1, 0);
            SetScore(0, false);
            _hit.Down += () => { if (Pickable || Blocked) Picked?.Invoke(Index); }; _hit.Quiet = true;
            _hit.Enter += () => _hover = true;
            _hit.Exit += () => _hover = false;
        }

        /* ---------- dấu nhận ra mình ---------- */
        // Chỗ ngồi cố định nên nhân vật của bạn có thể ở bất kỳ đâu trên sàn: thêm vòng xanh lớn dưới chân
        // (vẫn thấy khi vòng chính đổi vàng / xanh lá / đỏ) và bảng tên màu xanh.
        static readonly Color MeTagColor = new Color(.13f, .6f, .98f);
        const float MeRingScale = 1.36f, PulseSec = .9f;
        const int Pulses = 4;
        static Sprite _pill;
        Image _meRing, _mePulse;
        float _pulseAt;

        void MarkMe()
        {
            Image RingImage(string name)
            {
                var im = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                im.sprite = _ringMe; im.raycastTarget = false;
                var from = _ring.rectTransform; var rt = im.rectTransform;
                rt.SetParent(from.parent, false);
                rt.anchorMin = from.anchorMin; rt.anchorMax = from.anchorMax; rt.pivot = from.pivot;
                rt.anchoredPosition = from.anchoredPosition;
                rt.SetSiblingIndex(from.GetSiblingIndex());   // nằm dưới vòng chính
                return im;
            }
            _mePulse = RingImage("MePulse");
            _meRing = RingImage("MeRing");
            _pulseAt = Time.time;
            if (_name.transform.parent.TryGetComponent<Image>(out var bg)) { bg.sprite = Pill(); bg.type = Image.Type.Sliced; bg.color = MeTagColor; bg.pixelsPerUnitMultiplier = 1; }
            _name.color = Color.white;
        }

        void UpdateMe(float t)
        {
            if (_meRing == null) return;
            _meRing.rectTransform.localScale = Vector3.one * (MeRingScale + .04f * Mathf.Sin(t * 3.5f));
            // vào ván: vòng xanh loang ra vài lần để thấy ngay mình ngồi đâu
            float k = (t - _pulseAt) / PulseSec;
            bool on = k < Pulses;
            _mePulse.enabled = on;
            if (!on) return;
            k %= 1;
            _mePulse.rectTransform.localScale = Vector3.one * Mathf.Lerp(MeRingScale, 2.4f, Tweener.EaseOut(k));
            _mePulse.color = new Color(1, 1, 1, 1 - k);
        }

        /// <summary>Hình viên thuốc trắng để tô màu bảng tên của bạn (nền tên có sẵn màu tối, nhân màu không lên).</summary>
        static Sprite Pill()
        {
            if (_pill != null) return _pill;
            const int d = 64; const float r = d / 2f;
            var tex = new Texture2D(d, d, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < d; y++)
                for (int x = 0; x < d; x++)
                    tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(r - new Vector2(x + .5f - r, y + .5f - r).magnitude)));
            tex.Apply();
            return _pill = Sprite.Create(tex, new Rect(0, 0, d, d), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, Vector4.one * (r - 1));
        }

        /// <summary>Biểu tượng mic ở đầu bảng tên. voiceId rỗng (bot) thì ẩn.</summary>
        public void SetVoice(string voiceId, bool micOn) => VoiceBadge.For(_tag, new Vector2(0, 0), S * .17f).Bind(voiceId, micOn);

        static string Short(string s, int max) => string.IsNullOrEmpty(s) || s.Length <= max ? s : s.Substring(0, max - 1) + "…";

        public void SetSize(float s)
        {
            S = s;
            Rect.sizeDelta = new Vector2(s, s);
            _ring.rectTransform.sizeDelta = _targetMark.rectTransform.sizeDelta = new Vector2(s, s * .5f);
            _aura.rectTransform.sizeDelta = Vector2.one * s * 1.05f;
            if (_meRing != null) _meRing.rectTransform.sizeDelta = _mePulse.rectTransform.sizeDelta = new Vector2(s, s * .5f);
            _exclaim.rectTransform.sizeDelta = Vector2.one * s * .32f;
            _tag.sizeDelta = new Vector2(s * .95f, s * .15f);
            _tag.anchoredPosition = new Vector2(0, -s * .12f);
            _name.fontSize = _score.fontSize = s * .1f;
        }

        void Update()
        {
            float t = Time.time;
            bool yell = t < _yellUntil;
            var look = Look;
            if (look != null) _body.sprite = yell && look.Yell != null ? look.Yell : HasGun && look.Guns != null ? (_gun != null ? look.Guns.AimBody : look.Guns.Gun) : look.Normal;
            UpdateAim(yell);
            UpdateMe(t);

            _body.color = Blocked ? BlockedTint : Color.white;

            // nhún nhẹ khi ngồi (scale Y 1 → 0.97, 1.2 giây)
            float breathe = 1 - .03f * (Mathf.Sin((t / 1.2f + _bobPhase) * Mathf.PI * 2) * .5f + .5f);
            bool mark = Pickable && _hover;
            float k = (mark ? 1.06f : 1f) * _pop;
            _bob.localScale = new Vector3((_left && HasGun && !yell ? -1 : 1) * k, k * breathe, 1);
            _bob.anchoredPosition = new Vector2(_shakeX, 0);

            // người vừa bị bắn: vòng đỏ nhấp nháy dưới chân suốt lúc chờ Á, để ai cũng biết bắn trúng ai
            if (Shot) _targetMark.color = new Color(1f, .3f, .35f, .75f + .25f * Mathf.Sin(t * 12));
            else _targetMark.color = new Color(1, 1, 1, mark ? .5f + .25f * Mathf.Sin(t * 9) : 0);

            if (_flash > 0)
            {
                _ring.sprite = _flash == 2 ? _ringRed : _ringGreen;
                _ring.color = new Color(1, 1, 1, .8f + .2f * Mathf.Sin(t * 12));
            }
            else
            {
                _ring.sprite = HasGun ? _ringGold : IsMe ? _ringMe : _ringSeat;
                _ring.color = Color.white;
            }
        }

        /* ---------- điểm ---------- */
        static readonly Color LowBg = new Color(.93f, .33f, .36f);
        Image _scoreImage;
        Color _scoreBgColor, _scoreColor;

        /// <summary>Đang thấp điểm nhất (sắp bị loại): ô điểm tô đỏ.</summary>
        public void SetLow(bool on)
        {
            if (_scoreImage == null)
            {
                _scoreImage = _scoreBg.GetComponentInChildren<Image>();
                if (_scoreImage == null) return;
                _scoreBgColor = _scoreImage.color; _scoreColor = _score.color;
            }
            _scoreImage.color = on ? LowBg : _scoreBgColor;
            _score.color = on ? Color.white : _scoreColor;
        }

        public void SetScore(int value, bool bump = true)
        {
            if (_shownScore == value) return;
            _shownScore = value;
            _score.text = value.ToString();
            if (bump) Tweener.Run(350, k => _scoreBg.localScale = Vector3.one * (1 + .5f * Mathf.Sin(k * Mathf.PI)), () => _scoreBg.localScale = Vector3.one, _scoreBg);
        }

        /* ---------- súng ---------- */
        public float GunAngle => _gunAngle;

        public void GiveGun(float angleDeg, bool animate)
        {
            HasGun = true;
            _gunAngle = angleDeg;
            _left = Mathf.Cos(angleDeg * Mathf.Deg2Rad) < -.05f;
            _tilt = Elevation; _tiltSpeed = 0;
            if (animate) Pop();
        }

        public void TakeGun() => HasGun = false;

        /// <summary>Góc theo chiều kim đồng hồ trên màn hình (0 = sang phải). Chĩa sang trái thì lật hình.</summary>
        public void SetGunAngle(float deg) => _gunAngle = deg;

        // Súng và cẳng tay là hai lớp riêng nằm trên thân, súng xoay quanh cổ tay theo hướng ngắm.
        Image _gun, _hand;
        bool _left;                 // đang quay sang trái
        float _tilt, _tiltSpeed;    // độ ngước của súng, đuổi theo hướng ngắm như có lò xo nên hơi lắc lư

        /// <summary>Độ ngước của hướng ngắm (0 ngang, dương là lên). Lên thì không cho dựng đứng hẳn, kẻo che mặt; xuống thì gần thẳng, vì người ngồi hàng trên hay ngắm xuống.</summary>
        float Elevation
        {
            get
            {
                float r = _gunAngle * Mathf.Deg2Rad;
                return Mathf.Clamp(Mathf.Atan2(-Mathf.Sin(r), Mathf.Abs(Mathf.Cos(r))) * Mathf.Rad2Deg, -70, 75);
            }
        }

        void BuildAim()
        {
            if (Look?.Guns == null || Look.Guns.AimBody == null || Look.Guns.AimGun == null || Look.Guns.AimHand == null) return;
            Image Layer(string name, Sprite sprite, int order)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(Image));
                var im = go.GetComponent<Image>();
                im.sprite = sprite; im.raycastTarget = false; im.preserveAspect = true; im.enabled = false;
                var rt = im.rectTransform;
                rt.SetParent(_body.transform.parent, false);
                rt.SetSiblingIndex(_body.transform.GetSiblingIndex() + order);
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.pivot = new Vector2(Look.Guns.AimPivot.x / 512f, 1 - Look.Guns.AimPivot.y / 512f);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                return im;
            }
            _gun = Layer("Gun", Look.Guns.AimGun, 1);
            _hand = Layer("GunHand", Look.Guns.AimHand, 2);
        }

        void UpdateAim(bool yell)
        {
            float cos = Mathf.Cos(_gunAngle * Mathf.Deg2Rad);
            if (Mathf.Abs(cos) > .08f) _left = cos < 0;   // gần thẳng đứng thì giữ nguyên bên đang quay, khỏi lật qua lật lại
            if (_gun == null) return;
            _gun.enabled = _hand.enabled = HasGun && !yell;
            float dt = Mathf.Min(Time.deltaTime, 1 / 30f);
            _tiltSpeed += ((Elevation - _tilt) * 260 - _tiltSpeed * 19) * dt;
            _tilt += _tiltSpeed * dt;
            _gun.rectTransform.localEulerAngles = new Vector3(0, 0, _tilt - Look.Guns.AimAngle + Mathf.Sin(Time.time * 2.6f + _bobPhase) * 1.5f);
        }

        /// <summary>Giật súng: lùi 8px (theo khung 300) trong 0.08 giây rồi về.</summary>
        public void Recoil()
        {
            float back = -8f * S / 300f * (_left ? -1 : 1);
            Tweener.Run(160, k => _shakeX = back * (k < .5f ? k * 2 : 2 - k * 2), () => _shakeX = 0, this);
        }

        void Pop() => Tweener.Run(200, k => _pop = Tweener.Keys(k, new[] { 0, .5f, 1 }, new[] { .9f, 1.08f, 1f }), () => _pop = 1, this);

        /* ---------- hiệu ứng trên người ---------- */
        /// <summary>Bị bắn: dấu !! rung cạnh người.</summary>
        /// <summary>Đang là người bị bắn trong lượt này.</summary>
        public bool Shot;

        public void HitFlash()
        {
            var ex = _exclaim.rectTransform;
            var basePos = new Vector2(S * .42f, S * .85f);
            Tweener.Run(800, k =>
            {
                _exclaim.color = new Color(1, 1, 1, k < .8f ? 1 : (1 - k) * 5);
                ex.anchoredPosition = basePos + new Vector2(Mathf.Sin(k * 60) * S * .015f, 0);
                ex.localScale = Vector3.one * Mathf.Min(1, k * 8);
            }, () => _exclaim.color = new Color(1, 1, 1, 0), this);
        }

        /// <summary>Hét Á: đổi sang tư thế hét 0.6 giây, bật lên.</summary>
        public void Yell()
        {
            _yellUntil = Time.time + .6f;
            Pop();
        }

        /// <summary>Hào quang + vòng chân xanh (đúng) hoặc đỏ (sai), nhấp nháy tới khi tắt.</summary>
        public void Aura(bool red)
        {
            Tweener.Stop(_auraAnim);
            _flash = red ? 2 : 1;
            _aura.sprite = red ? _auraRed : _auraGreen;
            _auraAnim = Tweener.Run(150, k => _aura.color = new Color(1, 1, 1, k), null, _aura);
            if (red)
            {
                float sx = S * .04f;
                Tweener.Run(380, k => _shakeX = Mathf.Sin(k * Mathf.PI * 4) * sx * (1 - k), () => _shakeX = 0, this);
            }
        }

        public void AuraOff()
        {
            _flash = 0;
            if (_aura.color.a <= .01f) return;
            Tweener.Stop(_auraAnim);
            float a0 = _aura.color.a;
            _auraAnim = Tweener.Run(150, k => _aura.color = new Color(1, 1, 1, a0 * (1 - k)), null, _aura);
        }
    }
}
