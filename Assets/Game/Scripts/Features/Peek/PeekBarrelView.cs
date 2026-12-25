using Game.Features.Gameplay;
using Game.Features.Online.Voice;
using Game.Foundation.Tween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.Peek
{
    /// <summary>
    /// Một người ngồi trong thùng, thò lên thụt xuống (prefab PeekPlayer; quản trò cũng dùng lớp này, chỉ khác hình và không có tim, tên).
    /// Gốc nằm ở đáy thùng. Thân nằm giữa hai lớp thùng và luôn bị cắt ngang miệng thùng (Image kiểu Filled), nên thụt xuống là khuất.
    /// </summary>
    public class PeekBarrelView : MonoBehaviour
    {
        /// <summary>Cỡ thiết kế: bề ngang thùng, chiều cao khi thò hết, phần nằm dưới đáy thùng (tim và tên).</summary>
        public const float DesignWidth = 350, DesignHeight = 475, DesignBelow = 134;

        [SerializeField] RectTransform _shake;
        [SerializeField] Image _back, _body, _front;
        [Tooltip("Miệng thùng cách đáy bao nhiêu")] [SerializeField] float _rim = 183;
        [Tooltip("Thụt hết, thò hết thì thấy bao nhiêu phần của hình thân")] [SerializeField] float _hidden = .03f, _shown = .66f;
        [Tooltip("Lúc nghỉ: 0 là thụt hết, 1 là thò hết")] [SerializeField] float _rest = .5f;
        [Header("Chỉ người chơi mới có")]
        [SerializeField] Image[] _hearts;
        [SerializeField] RectTransform _tag;
        [SerializeField] Image _tagBg;
        [SerializeField] TMP_Text _name;
        [SerializeField] GameObject _outMark;
        [SerializeField] RectTransform _dizzy;
        [Tooltip("Mũi tên trên đầu bạn")] [SerializeField] RectTransform _arrow;
        [SerializeField] Color _meTagColor = new Color(.13f, .6f, .98f);
        [Tooltip("Bảng tên của người chỉ còn một mạng")] [SerializeField] Color _lowTagColor = new Color(.88f, .2f, .18f);
        [SerializeField] Color _lostHeart = new Color(.25f, .2f, .3f, .55f), _wrongColor = new Color(1, .5f, .45f), _outColor = new Color(.6f, .58f, .67f, 1);

        public int Index { get; private set; }
        public Image Body => _body;

        RectTransform _rt;
        public RectTransform Rect => _rt != null ? _rt : _rt = (RectTransform)transform;

        CharacterData _look;
        Vector2 _arrowAt;
        Color _tagColor;
        float _pop = .5f, _speed, _want = .5f;
        int _lives = -1;
        bool _out;
        Coroutine _hurt;

        public void Setup(int index, string playerName, CharacterData look, bool me, int lives)
        {
            Index = index; _look = look;
            if (look != null) _body.sprite = look.Normal;
            if (me) _tagBg.color = _meTagColor;
            _tagColor = _tagBg.color;
            _name.text = playerName;
            _arrow.gameObject.SetActive(me); _arrowAt = _arrow.anchoredPosition;
            _dizzy.gameObject.SetActive(false); _outMark.SetActive(false);
            Rest(); SetLives(lives);
        }

        public void SetVoice(string id, bool mic) => VoiceBadge.For(_tag, Vector2.zero, 52).Bind(id, mic);

        /// <summary>0 là thụt hết, 1 là thò hết.</summary>
        public void To(float pop) { if (!_out) _want = pop; }
        public void Rest() => To(_rest);

        /// <summary>Còn mấy mạng. Vừa mất thì thùng rung và tim rớt.</summary>
        public void SetLives(int lives)
        {
            lives = Mathf.Clamp(lives, 0, _hearts.Length);
            bool hurt = _lives > lives;
            for (int i = 0; i < _hearts.Length; i++)
            {
                _hearts[i].color = i < lives ? Color.white : _lostHeart;
                if (!hurt || i < lives || i >= _lives) continue;
                var h = _hearts[i].rectTransform;
                Tweener.Run(420, k => h.localScale = Vector3.one * Tweener.Keys(k, new[] { 0, .25f, 1 }, new[] { 1f, 1.7f, 1 }), null, h);
            }
            _lives = lives;
            _tagBg.color = lives <= 1 ? _lowTagColor : _tagColor;
            if (!hurt) return;
            Tweener.Stop(_hurt);
            _hurt = Tweener.Run(380, k =>
            {
                _shake.anchoredPosition = new Vector2(Mathf.Sin(k * 38) * 20 * (1 - k), 0);
                if (!_out) _body.color = _front.color = Color.Lerp(_wrongColor, Color.white, k);
            }, () => _shake.anchoredPosition = Vector2.zero, this);
        }

        /// <summary>Bị loại: xám, choáng.</summary>
        public void SetOut()
        {
            To(1); _out = true;
            _body.color = _back.color = _front.color = _outColor;
            _dizzy.gameObject.SetActive(true); _outMark.SetActive(true); _arrow.gameObject.SetActive(false);
        }

        /// <summary>Thắng: thò lên reo.</summary>
        public void Cheer() { To(1); if (_look != null) _body.sprite = _look.Yell; }

        void LateUpdate()
        {
            // lò xo: bật nhanh, hơi quá đà rồi về
            float dt = Mathf.Min(Time.deltaTime, .033f);
            _speed += ((_want - _pop) * 1000 - _speed * 40) * dt;
            _pop += _speed * dt;

            var b = _body.rectTransform;
            float fill = Mathf.Clamp01(Mathf.LerpUnclamped(_hidden, _shown, _pop) + .006f * Mathf.Sin(Time.time * 4 + Index)), size = b.sizeDelta.y;
            _body.fillAmount = fill;
            b.anchoredPosition = new Vector2(b.anchoredPosition.x, _rim + (fill - .5f) * size);

            float t = Time.time;
            if (_arrow != null && _arrow.gameObject.activeSelf) _arrow.anchoredPosition = _arrowAt + new Vector2(0, 14 * Mathf.Abs(Mathf.Sin(t * 5)));
            if (_out) _dizzy.localScale = new Vector3(1 + .05f * Mathf.Sin(t * 5), 1 + .12f * Mathf.Sin(t * 5 + 1), 1);
        }
    }
}
