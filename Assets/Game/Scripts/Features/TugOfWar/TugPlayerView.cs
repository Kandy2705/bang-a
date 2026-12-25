using Game.Features.Gameplay;
using Game.Features.Gameplay.Core;
using Game.Features.Online.Voice;
using Game.Foundation.Tween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.TugOfWar
{
    /// <summary>
    /// Một người kéo dây (prefab TugPlayer). Gốc nằm đúng chỗ tay nắm dây, thân ngả tới ngả lui quanh chỗ đó.
    /// Dây luồn giữa hai lớp: thân ở dưới, cẳng tay ở trên (lúc chơi cẳng tay được chuyển sang lớp riêng). Đội bên phải lật ngang.
    /// </summary>
    public class TugPlayerView : MonoBehaviour
    {
        public const float DesignSize = 300;

        [SerializeField] Image _ring;
        [SerializeField] Image _body;
        [SerializeField] Image _hand;
        [SerializeField] RectTransform _tag;
        [SerializeField] Image _tagBg;
        [SerializeField] TMP_Text _name;
        [SerializeField] RectTransform _dizzy;
        [SerializeField] GameObject _outMark;
        [Tooltip("Mũi tên trên đầu bạn")] [SerializeField] RectTransform _arrow;
        [Tooltip("Vòng dưới chân: đội trái, đội phải")] [SerializeField] Sprite[] _rings;
        [Tooltip("Điểm của người khác, trong bảng tên")] [SerializeField] TMP_Text _score;
        [Tooltip("Điểm của bạn, to, trên mũi tên")] [SerializeField] TMP_Text _myScore;
        [SerializeField] Color _meTagColor = new Color(.13f, .6f, .98f);
        [Tooltip("Bảng tên của người đang ít điểm nhất đội")] [SerializeField] Color _lowTagColor = new Color(.88f, .2f, .18f);
        [SerializeField] Color _scoreColor = new Color(1, .88f, .3f), _lowScoreColor = new Color(1, .42f, .36f);
        [SerializeField] float _lean = 7, _pullLean = 13;
        [SerializeField] Color _outColor = new Color(.6f, .58f, .67f, 1);

        public int Index { get; private set; }
        public int Team { get; private set; }
        public bool Out { get; private set; }

        RectTransform _rt;
        public RectTransform Rect => _rt != null ? _rt : _rt = (RectTransform)transform;

        CharacterData _look;
        TugPosesSO _pose;
        Vector2 _arrowAt, _tagAt;
        Color _tagColor;
        bool _me;
        float _dir = 1, _pull, _slip, _cheerUntil;
        Coroutine _anim;

        /// <param name="row">Bảng tên ở hàng nào: người ngồi sát nhau thì so le cho khỏi đè.</param>
        public void Setup(int index, string playerName, CharacterData look, TugPosesSO pose, int team, bool me, int row, RectTransform handLayer)
        {
            Index = index; Team = team; _me = me; _look = look; _pose = pose;
            _dir = team == 0 ? 1 : -1;
            var pivot = pose != null ? pose.Pivot : new Vector2(.6f, .32f);
            foreach (var i in new[] { _body, _hand }) { i.rectTransform.pivot = pivot; i.rectTransform.anchoredPosition = Vector2.zero; }
            _body.sprite = pose != null ? pose.Body : look?.Normal;
            _hand.sprite = pose != null ? pose.Hand : null;
            _hand.enabled = _hand.sprite != null;
            _hand.transform.SetParent(handLayer, false);
            _hand.name = "Hand " + index;
            _tag.SetParent(handLayer, false);   // để vòng chân của người bên cạnh không che mất tên
            _tag.name = "NameTag " + index;

            float x = -_dir * (pivot.x - .5f) * DesignSize, foot = -(pivot.y - .07f) * DesignSize;
            _ring.rectTransform.anchoredPosition = new Vector2(x, foot);
            _ring.sprite = _rings[team];
            _tagAt = new Vector2(x, -134 - row * 54);   // cùng một độ cao cho mọi con, để hai hàng không đè lên nhau
            _dizzy.anchoredPosition = new Vector2(x, foot + 250);
            _arrow.anchoredPosition = _arrowAt = new Vector2(x, foot + 312);
            _arrow.gameObject.SetActive(me);
            if (me) _tagBg.color = _meTagColor;
            _tagColor = _tagBg.color;
            _score.gameObject.SetActive(!me); _myScore.gameObject.SetActive(me);
            _myScore.rectTransform.anchoredPosition = _arrowAt + new Vector2(0, 68);
            if (me) _name.rectTransform.offsetMax = new Vector2(-_name.rectTransform.offsetMin.x, _name.rectTransform.offsetMax.y);   // bảng tên của bạn không có điểm nên tên nằm giữa
            SetScore(0); SetLow(false);
            _name.text = playerName;
            _dizzy.gameObject.SetActive(false); _outMark.SetActive(false);
            Pose();
        }

        public void SetVoice(string id, bool mic) => VoiceBadge.For(_tag, Vector2.zero, 52).Bind(id, mic);

        /// <summary>Vừa bấm nhịp: trúng thì ngả người ra kéo, trượt thì chúi tới.</summary>
        public void Pull(TugGrade grade)
        {
            if (Out) return;
            Tweener.Stop(_anim);
            float pull = grade == TugGrade.Perfect ? 1 : grade == TugGrade.Good ? .65f : 0, slip = grade == TugGrade.Miss ? 1 : 0;
            _anim = Tweener.Run(330, k => { float a = Tweener.Keys(k, new[] { 0, .25f, 1 }, new[] { 0f, 1, 0 }); _pull = pull * a; _slip = slip * a; }, null, this);
        }

        TMP_Text ScoreText => _me ? _myScore : _score;

        public void SetScore(int points)
        {
            var t = ScoreText;
            t.text = points.ToString();
            if (points > 0) Tweener.Run(200, k => t.rectTransform.localScale = Vector3.one * (1 + .25f * Mathf.Sin(k * Mathf.PI)), null, t);
        }

        /// <summary>Đang ít điểm nhất đội: thua là bị loại.</summary>
        public void SetLow(bool on)
        {
            _tagBg.color = on ? _lowTagColor : _tagColor;
            ScoreText.color = on && _me ? _lowScoreColor : _scoreColor;   // trong bảng tên đỏ thì số vẫn vàng cho dễ đọc
        }

        public void Cheer(float seconds) => _cheerUntil = Time.time + seconds;

        /// <summary>Bị loại: buông dây, choáng.</summary>
        public void SetOut()
        {
            Out = true;
            _body.sprite = _look?.Normal; _body.color = _outColor;
            _dizzy.gameObject.SetActive(true); _outMark.SetActive(true); _arrow.gameObject.SetActive(false);
        }

        void LateUpdate() => Pose();

        void Pose()
        {
            float t = Time.time;
            bool cheer = !Out && t < _cheerUntil, holding = !Out && !cheer;
            if (!Out) _body.sprite = cheer && _look != null ? _look.Yell : _pose != null ? _pose.Body : _look?.Normal;
            _hand.enabled = holding && _hand.sprite != null;

            float sway = holding ? 1.2f * Mathf.Sin(t * 5 + Index) : 0;
            float angle = Out ? 0 : cheer ? 0 : _lean + sway + _pullLean * _pull - 16 * _slip;
            float hop = cheer ? 18 * Mathf.Abs(Mathf.Sin(t * 8 + Index)) : 0;
            var b = _body.rectTransform;
            b.localRotation = Quaternion.Euler(0, 0, angle * _dir);
            b.localScale = new Vector3(_dir * (1 + .04f * _pull), 1 + .04f * _pull, 1);
            b.anchoredPosition = new Vector2(-_dir * 14 * _pull, hop);

            var h = _hand.rectTransform;
            h.SetPositionAndRotation(b.position, b.rotation);
            h.localScale = b.localScale * Rect.localScale.x;
            _tag.position = Rect.TransformPoint(_tagAt);
            _tag.localScale = Rect.localScale;
            if (_arrow.gameObject.activeSelf) _arrow.anchoredPosition = _arrowAt + new Vector2(0, 12 * Mathf.Abs(Mathf.Sin(t * 5)));
            if (Out) _dizzy.localScale = new Vector3(1 + .05f * Mathf.Sin(t * 5), 1 + .12f * Mathf.Sin(t * 5 + 1), 1);
        }
    }
}
