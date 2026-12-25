using System;
using Game.Features.Gameplay;
using Game.Features.Online.Voice;
using Game.Foundation.Tween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.LightRace
{
    /// <summary>
    /// Một người nhảy bao bố (prefab LightRunner). Gốc nằm ở đáy bao. Thân nằm giữa hai lớp bao và bị cắt ngang miệng bao
    /// (Image kiểu Filled), nên dùng lại được hình nhân vật ngồi. Bảng tên nằm riêng ở đầu đường chạy.
    /// </summary>
    public class LightRunnerView : MonoBehaviour
    {
        /// <summary>Cỡ thiết kế: bề ngang bao, chiều cao cả người.</summary>
        public const float DesignWidth = 345, DesignHeight = 470;

        [SerializeField] RectTransform _bob;
        [SerializeField] Image _back, _body, _front;
        [SerializeField] Image _shadow;
        [SerializeField] RectTransform _tag;
        [SerializeField] Image _tagBg;
        [SerializeField] TMP_Text _name;
        [Tooltip("Hạng, hiện trong bảng tên khi đã tới đích")] [SerializeField] TMP_Text _rank;
        [SerializeField] RectTransform _dizzy;
        [SerializeField] GameObject _outMark;
        [Tooltip("Mũi tên trên đầu bạn")] [SerializeField] RectTransform _arrow;
        [SerializeField] Color _meTagColor = new Color(.13f, .6f, .98f);
        [Tooltip("Bảng tên của người đang cuối")] [SerializeField] Color _lastTagColor = new Color(.88f, .2f, .18f);
        [Tooltip("Bảng tên của người đã tới đích")] [SerializeField] Color _safeTagColor = new Color(.2f, .66f, .3f);
        [SerializeField] Color _outColor = new Color(.6f, .58f, .67f, 1);
        [Tooltip("Một bước nhảy dài bao lâu (giây), cao bao nhiêu")] [SerializeField] float _hopTime = .36f, _hopHeight = 70;

        public int Index { get; private set; }
        /// <summary>Đang được vẽ ở đâu trên đường đua, 0..1.</summary>
        public float Shown { get; private set; }
        public RectTransform Tag => _tag;
        /// <summary>Vừa chạm đất sau một bước nhảy.</summary>
        public event Action Landed;

        RectTransform _rt;
        public RectTransform Rect => _rt != null ? _rt : _rt = (RectTransform)transform;

        CharacterData _look;
        Sprite _side;
        Vector2 _arrowAt;
        Color _tagColor;
        float _nameRight;
        bool _me, _running, _safe, _out, _stunned;
        float _hop, _want, _flying, _spin;
        Coroutine _fly;

        public void Setup(int index, string playerName, CharacterData look, LightPosesSO pose, bool me, RectTransform tagLayer)
        {
            Index = index; _look = look; _me = me;
            _side = pose != null && pose.Side != null ? pose.Side : look?.Normal;
            _body.sprite = _side;
            _tag.SetParent(tagLayer, false);
            _tag.name = "NameTag " + index;
            _name.text = playerName;
            if (me) _tagBg.color = _meTagColor;
            _tagColor = _tagBg.color;
            _rank.gameObject.SetActive(false);
            _nameRight = _name.rectTransform.offsetMax.x;
            NameRight(-_name.rectTransform.offsetMin.x);   // chưa có hạng thì tên nằm giữa bảng
            _arrow.gameObject.SetActive(me); _arrowAt = _arrow.anchoredPosition;
            _dizzy.gameObject.SetActive(false); _outMark.SetActive(false);
        }

        void NameRight(float x) => _name.rectTransform.offsetMax = new Vector2(x, _name.rectTransform.offsetMax.y);

        public void SetVoice(string id, bool mic) => VoiceBadge.For(_tag, Vector2.zero, 52).Bind(id, mic);

        /// <summary>Đang ở đâu, có đang nhảy không. Đang bị đưa về thì chờ bay xong.</summary>
        public void SetRun(float pos, bool running) { _want = pos; _running = running && !_out && !_safe; if (_running) Wake(); }

        /// <summary>Nhảy lúc đèn đỏ: bay ngược về vạch xuất phát, choáng tới đèn xanh sau.</summary>
        public void FlyBack()
        {
            _want = 0; _running = false; _stunned = true;
            float from = Shown;
            Tweener.Stop(_fly);
            _fly = Tweener.Run(Mathf.Lerp(260, 620, from), k =>
            {
                Shown = Mathf.Lerp(from, 0, Tweener.EaseOut(k));
                _flying = Mathf.Sin(k * Mathf.PI) * Mathf.Lerp(.25f, 1, from);
                _spin = from > .03f ? 360 * k : 14 * Mathf.Sin(k * Mathf.PI * 4) * (1 - k);
            }, () => { _fly = null; _flying = 0; _spin = 0; _dizzy.gameObject.SetActive(_stunned || _out); }, this);
        }

        /// <summary>Hết choáng.</summary>
        public void Wake()
        {
            if (!_stunned || _out) return;
            _stunned = false;
            _dizzy.gameObject.SetActive(false);
        }

        public void SetSafe(int rank)
        {
            _safe = true; _running = false; _want = 1;
            Wake();
            if (_look != null) _body.sprite = _look.Yell;
            _tagBg.color = _safeTagColor;
            NameRight(_nameRight);
            _rank.gameObject.SetActive(true); _rank.text = rank.ToString();
            _arrow.gameObject.SetActive(false);
            Tweener.Run(260, k => _tag.GetChild(0).localScale = Vector3.one * (1 + .2f * Mathf.Sin(k * Mathf.PI)), null, _tag);
        }

        /// <summary>Đang cuối đường đua: bảng tên đỏ.</summary>
        public void SetLast(bool on) { if (!_safe && !_out) _tagBg.color = on ? _lastTagColor : _tagColor; }

        public void SetOut()
        {
            _out = true; _running = false;
            if (_look != null) _body.sprite = _look.Normal;
            _body.color = _back.color = _front.color = _outColor;
            _tagBg.color = _lastTagColor;
            _dizzy.gameObject.SetActive(true); _outMark.SetActive(true); _arrow.gameObject.SetActive(false);
        }

        /// <summary>Diễn một khung hình. UI gọi rồi mới đặt người vào chỗ theo Shown.</summary>
        public void Step(float dt)
        {
            if (_fly == null) Shown = Mathf.Lerp(Shown, _want, 1 - Mathf.Exp(-dt * 16));
            float t = Time.time, wave = 0;
            bool cheer = _safe;
            if (_running || cheer || _hop > 0)
            {
                _hop += dt / (cheer ? _hopTime * 1.25f : _hopTime);
                if (_hop >= 1)
                {
                    if (_running) Landed?.Invoke();
                    _hop = _running || cheer ? _hop % 1 : 0;   // thả nút giữa chừng thì rơi xuống nốt
                }
                wave = Mathf.Sin(_hop * Mathf.PI);
            }
            float up = wave * _hopHeight * (cheer ? .5f : 1) + _flying * 190;
            // chạm đất thì bẹp, đang bay thì dài ra
            float stretch = _hop > 0 ? Mathf.Lerp(-.1f, .07f, wave) : _stunned || _out ? 0 : .012f * Mathf.Sin(t * 4 + Index);
            _bob.anchoredPosition = new Vector2(0, up);
            _bob.localScale = new Vector3(1 - stretch, 1 + stretch, 1);
            _bob.localRotation = Quaternion.Euler(0, 0, _spin - (_running ? 7 * wave : 0));
            _shadow.rectTransform.localScale = Vector3.one * (1 - Mathf.Clamp01(up / 300) * .5f);
            if (_arrow.gameObject.activeSelf) _arrow.anchoredPosition = _arrowAt + new Vector2(0, up + 14 * Mathf.Abs(Mathf.Sin(t * 5)));
            if (_dizzy.gameObject.activeSelf) _dizzy.localScale = new Vector3(1 + .05f * Mathf.Sin(t * 5), 1 + .12f * Mathf.Sin(t * 5 + 1), 1);
        }
    }
}
