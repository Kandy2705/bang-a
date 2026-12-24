using System;
using Game.Features.Gameplay;
using Game.Features.Online.Voice;
using Game.Foundation.Tween;
using Game.Foundation.UI.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.BombPass
{
    /// <summary>
    /// Một người ngồi quanh sân trong trò Bom chuyền tay (prefab BombPlayer). Gốc (pivot) ở chân.
    /// Prefab vẽ ở cỡ 300, lúc chơi phóng to thu nhỏ cả cụm theo số người và cỡ màn hình.
    /// </summary>
    public class BombPlayerView : MonoBehaviour
    {
        public const float DesignSize = 300;

        [SerializeField] RectTransform _bob;
        [SerializeField] Image _body;
        [SerializeField] Image _ring;
        [SerializeField] Image _meRing;
        [SerializeField] Image _target;
        [SerializeField] Sprite _ringSeat, _ringMe, _ringHold, _ringDanger;
        [SerializeField] RectTransform _tag;
        [SerializeField] Image _tagBg;
        [SerializeField] TMP_Text _name;
        [SerializeField] GameObject _dizzy;
        [SerializeField] GameObject _outMark;
        [SerializeField] PressArea _hit;
        [Tooltip("Mũi tên trên đầu người ném tới được")] [SerializeField] RectTransform _arrow;
        [Tooltip("Thẻ tròn trên mũi tên: phím A / D, hoặc mũi tên trái phải trên điện thoại")] [SerializeField] GameObject _key;
        [SerializeField] TMP_Text _keyText;
        [SerializeField] RectTransform _keyArrow;
        [Tooltip("Ổ khoá: vừa chuyền qua lại với người này, lần này không ném trả được")] [SerializeField] GameObject _lock;
        [Tooltip("Tâm quả bom khi người này cầm")] [SerializeField] RectTransform _bombSpot;
        [SerializeField] Color _meTagColor = new Color(.13f, .6f, .98f);
        [SerializeField] Color _outColor = new Color(.6f, .58f, .67f, 1);

        public int Index { get; private set; }
        public bool IsMe { get; private set; }
        public bool Holding { get; set; }
        public bool Danger { get; set; }
        public bool Pickable { get; set; }
        /// <summary>Ngồi cạnh nhưng đang bị cấm ném trả.</summary>
        public bool Blocked { get; set; }
        /// <summary>Ngồi xa, không ném tới được.</summary>
        public bool Dim { get; set; }
        public bool Out { get; private set; }
        public event Action<int> Picked;

        RectTransform _rt;
        public RectTransform Rect => _rt != null ? _rt : _rt = (RectTransform)transform;

        static readonly Color DimColor = new Color(.72f, .7f, .76f), BlockedColor = new Color(.5f, .48f, .55f);

        CharacterData _look;
        Vector2 _arrowAt;
        bool _hover;
        float _pop = 1, _phase, _shakeX, _cheerUntil;

        public void Setup(int index, string playerName, CharacterData look, bool me)
        {
            Index = index; IsMe = me; _look = look; _phase = index * .37f;
            _body.sprite = look?.Normal;
            _name.text = playerName;
            _meRing.gameObject.SetActive(me);
            if (me) _tagBg.color = _meTagColor;
            _dizzy.SetActive(false); _outMark.SetActive(false);
            _arrowAt = _arrow.anchoredPosition; _arrow.gameObject.SetActive(false); _lock.SetActive(false);
            _hit.Quiet = true;
            _hit.Down += () => { if (Pickable) { Pop(); Picked?.Invoke(Index); } };
            _hit.Enter += () => _hover = true;
            _hit.Exit += () => _hover = false;
        }

        /// <summary>Người này nằm ở phía nào của bạn: -1 trái, 1 phải, 0 không ghi. Máy tính ghi chữ của phím, điện thoại vẽ mũi tên như nút bấm.</summary>
        public void SetSide(int side, bool touch)
        {
            _key.SetActive(side != 0);
            _keyText.gameObject.SetActive(!touch);
            _keyText.text = side < 0 ? "A" : "D";
            _keyArrow.gameObject.SetActive(touch);
            _keyArrow.localScale = new Vector3(side < 0 ? -1 : 1, 1, 1);
        }

        /// <summary>Tâm quả bom khi người này cầm, tính trong lớp chứa các nhân vật. Theo chỗ ngồi, không theo nhịp nhún.</summary>
        public Vector2 BombPos => (Vector2)Rect.localPosition + (Vector2)Rect.InverseTransformPoint(_bombSpot.position) * Rect.localScale.x;

        public void SetVoice(string id, bool mic) => VoiceBadge.For(_tag, Vector2.zero, 52).Bind(id, mic);

        public void SetOut()
        {
            Out = true; Holding = Danger = Pickable = Blocked = Dim = false;
            _dizzy.SetActive(true); _outMark.SetActive(true);
            Tweener.Run(500, k => _shakeX = Mathf.Sin(k * Mathf.PI * 6) * 16 * (1 - k), () => _shakeX = 0, this);
        }

        public void Cheer(float seconds) => _cheerUntil = Time.time + seconds;

        /// <summary>Ném đi hoặc chụp được: nảy người một cái.</summary>
        public void Pop() => Tweener.Run(220, k => _pop = 1 + .12f * Mathf.Sin(k * Mathf.PI), () => _pop = 1, this);

        void Update()
        {
            float t = Time.time;
            bool up = Holding || t < _cheerUntil;
            if (_look != null) _body.sprite = up && _look.Yell != null ? _look.Yell : _look.Normal;
            _body.color = Out ? _outColor : Blocked ? BlockedColor : Dim ? DimColor : Color.white;
            if (_lock.activeSelf != Blocked) _lock.SetActive(Blocked);
            if (_arrow.gameObject.activeSelf != Pickable) _arrow.gameObject.SetActive(Pickable);
            if (Pickable) _arrow.anchoredPosition = _arrowAt + new Vector2(0, 12 * Mathf.Abs(Mathf.Sin(t * 5)));

            float breathe = 1 - .03f * (Mathf.Sin((t / 1.2f + _phase) * Mathf.PI * 2) * .5f + .5f);
            float shiver = Danger ? Mathf.Sin(t * 60) * 4 : 0;   // bom sắp nổ: run lẩy bẩy
            bool mark = Pickable && _hover;
            float k2 = _pop * (mark ? 1.07f : 1);
            _bob.localScale = new Vector3(k2, k2 * (Out ? 1 : breathe), 1);
            _bob.anchoredPosition = new Vector2(_shakeX + shiver, 0);

            _ring.sprite = Danger ? _ringDanger : Holding ? _ringHold : IsMe ? _ringMe : _ringSeat;
            _ring.color = new Color(1, 1, 1, Out ? .35f : Danger ? .75f + .25f * Mathf.Sin(t * 14) : 1);
            if (IsMe) _meRing.rectTransform.localScale = Vector3.one * (1 + .04f * Mathf.Sin(t * 3.5f));

            // chọn được: vòng nhấp nháy quanh người, rê chuột vào thì rõ hẳn
            _target.enabled = Pickable;
            if (Pickable)
            {
                float beat = .5f + .5f * Mathf.Sin(t * 6);
                _target.color = new Color(1, 1, 1, mark ? 1 : .55f + .35f * beat);
                _target.rectTransform.localScale = Vector3.one * (mark ? 1.12f : 1 + .06f * beat);
            }
            if (Out) _dizzy.transform.localScale = new Vector3(1 + .05f * Mathf.Sin(t * 5), 1 + .12f * Mathf.Sin(t * 5 + 1), 1);
        }
    }
}
