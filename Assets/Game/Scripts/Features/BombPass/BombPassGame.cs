using System;
using System.Collections.Generic;
using System.Linq;
using Game.Features.MiniGames;
using Game.Features.Online.Shared;
using Game.Features.Gameplay.Core;
using Game.Foundation.Tween;
using UnityEngine;

namespace Game.Features.BombPass
{
    /// <summary>
    /// Một màn Bom chuyền tay trên máy này: nhận từng việc trọng tài báo (vòng mới, ném, đổi mặt, nổ) rồi hiện ra.
    /// Trọng tài là server khi chơi online, hoặc BombReferee chạy ngay trên máy khi chơi thử (BombPassDemo); lớp này không cần biết.
    /// Gắn ở gốc prefab BombPassUI, sống đúng một màn.
    /// </summary>
    [RequireComponent(typeof(BombPassUI))]
    public class BombPassGame : MiniGame
    {
        [Header("Tiếng riêng của trò này")]
        [Tooltip("Ngòi cháy xì xì, phát lặp lại")] [SerializeField] AudioClip _fuseSound;
        [SerializeField] AudioClip _throwSound, _catchSound, _boomSound;

        BombPassUI _ui;
        BombState _s;
        int _me;
        int _step;   // tăng mỗi khi có việc mới, hiệu ứng cũ hẹn sau tự bỏ qua

        public BombPassUI UI => _ui;
        public BombState State => _s;
        public override bool Playing => _s != null && _s.Phase != BombPhase.Over;

        protected override void OnBegin()
        {
            _me = Ctx.Me;
            _s = BombRules.Create(Ctx.Players.Select((p, i) => new PlayerInfo(i.ToString(), p.Name)).ToList());
            _ui = GetComponent<BombPassUI>();
            _ui.Picked += OnPicked;
            _ui.SidePicked += PickSide;
            _ui.PauseRequested += AskPause;
            _ui.Bomb.SecondPassed += s => { if (s > 0 && s <= 3) Ctx.Sfx.Tick(); };
            _ui.Show();
            _ui.Build(Ctx.Players.Select((p, i) => (p.Name, p.Look, i == _me)).ToList());
            _ui.SetRoom(Ctx.RoomText);
            ShowRound();
            _ui.SetWatching(Ctx.Watching);
            ShowSides(null);
        }

        /* ---------- chuyền trái phải: phím A D trên máy tính, hai nút trên điện thoại ---------- */
        bool _touch;
        (int left, int right) _sides = (-1, -1);

        void Update()
        {
            if (_s == null || Paused) return;
            if (_touch != Controls.Touch) Tell();
            if (Controls.LeftPressed) PickSide(-1);
            else if (Controls.RightPressed) PickSide(1);
        }

        void PickSide(int side)
        {
            if (Paused || _me < 0 || _s.Phase != BombPhase.Holding || _s.Holder != _me) return;
            int seat = side < 0 ? _sides.left : _sides.right;
            if (!BombRules.CanThrow(_s, _me, seat)) return;
            _ui.Players[seat].Pop();
            OnPicked(seat);
        }

        /// <summary><paramref name="to"/>: những người đang ném tới được, null khi chưa tới lượt bạn.</summary>
        void ShowSides(List<int> to)
        {
            _touch = Controls.Touch;
            bool playing = _me >= 0 && _s.Alive[_me];
            _ui.ShowSideButtons(_touch && playing);
            _ui.ReadySideButtons(to != null && to.Contains(_sides.left), to != null && to.Contains(_sides.right));
        }

        void SetPickable(List<int> to, int blocked = -1)
        {
            if (to != null) { _sides = _ui.Sides(_me, BombRules.Neighbors(_s, _me)); _ui.MarkSides(_sides.left, _sides.right, Controls.Touch); }
            _ui.SetPickable(to, blocked);
            ShowSides(to);
        }

        void ShowRound() => _ui.SetRound(Ctx.RoundText.Length > 0 ? Ctx.RoundText : $"Còn {_s.AliveCount} người");

        void OnDestroy() { _step++; if (Ctx?.Sfx != null) Ctx.Sfx.StopLoop(); }

        public override void OnMessage(NetMsg m)
        {
            switch (m.t)
            {
                case NetType.BombRound: OnRound(m.turn, m.seat, m.ms); _ui.Bomb.SetFuse(m.left, m.left - m.ms); break;
                case NetType.Throw: OnThrow(m.shooter, m.target, m.ms); _ui.Bomb.SetFuse(m.left); break;
                case NetType.BombStage: OnStage(m.stage); _ui.Bomb.SetFuse(m.left); break;
                case NetType.Boom: OnBoom(m.seat, m.on); break;
            }
        }

        public override void Toast(string rich, float ms) => _ui.Toast(rich, ms);

        public override void SetVoices(Func<int, (string id, bool mic)> of)
        {
            foreach (var p in _ui.Players) { var v = of(p.Index); p.SetVoice(v.id, v.mic); }
        }

        string NameOf(int i) => $"<color=#FFE14D>{Ctx.NameOf(i)}</color>";

        void OnRound(int round, int holder, int ms)
        {
            int step = ++_step;
            _s.Round = round; _s.Holder = holder; _s.From = -1; _s.PairThrows = 0; _s.Stage = BombStage.Calm; _s.Phase = BombPhase.Ready;
            SetPickable(null);
            _ui.DropBomb(holder, ms);
            _ui.Hint("");
            Ctx.Sfx.Tick();
            Tweener.Delay(ms, () => { if (step == _step) Landed(holder); }, _ui);
        }

        void OnPicked(int seat)
        {
            if (!BombRules.CanThrow(_s, _me, seat)) return;
            SetPickable(null);
            int step = _step;
            Ctx.Send(new NetMsg(NetType.Throw) { target = seat });
            // trọng tài không nhận (hoặc tin bị trễ) thì cho chọn lại, đừng để người chơi kẹt với quả bom
            if (step == _step) Tweener.Delay(600, () => { if (step == _step) Tell(); }, _ui);
        }

        void OnThrow(int from, int to, int ms)
        {
            int step = ++_step;
            _s.PairThrows = to == _s.From ? _s.PairThrows + 1 : 1;
            _s.From = from; _s.Holder = to; _s.Phase = BombPhase.Flying;
            SetPickable(null);
            Ctx.Sfx.Play(_throwSound, .8f);
            _ui.ThrowBomb(from, to, ms, () => { if (step == _step) Landed(to); });
            _ui.Hint("");
        }

        void Landed(int seat)
        {
            _s.Holder = seat; _s.Phase = BombPhase.Holding;
            _ui.Hold(seat, _s.Cfg.HoldMs);
            Ctx.Sfx.Play(_catchSound, .7f);
            Sizzle();
            Tell();
        }

        void Tell()
        {
            if (_s.Phase != BombPhase.Holding) { ShowSides(null); return; }
            if (_s.Holder != _me) { _ui.Hint(""); ShowSides(null); return; }
            int blocked = BombRules.BlockedTarget(_s);
            var to = BombRules.Targets(_s);
            SetPickable(to, blocked);
            _ui.Hint(blocked >= 0 ? $"<color=#FFE14D>Phải ném cho {NameOf(to[0])}!</color>"
                : _s.Stage == BombStage.Danger ? "<color=#FF8A7A>Ném mau!</color>" : "<color=#FFE14D>Ném cho người kế bên!</color>", true);
        }

        /// <summary>Tiếng ngòi cháy: càng gần nổ càng to và gấp.</summary>
        void Sizzle() => Ctx.Sfx.Loop(_fuseSound, _s.Stage == 0 ? .35f : _s.Stage == 1 ? .55f : .85f, _s.Stage == 0 ? 1 : _s.Stage == 1 ? 1.15f : 1.4f);

        void OnStage(int stage)
        {
            _s.Stage = stage;
            _ui.SetStage(stage);
            Sizzle();
            Tell();
        }

        void OnBoom(int seat, bool over)
        {
            int step = ++_step;
            _s.Alive[seat] = false; _s.OutOrder.Add(seat);
            _s.Phase = over ? BombPhase.Over : BombPhase.Boom;
            SetPickable(null);
            Ctx.Sfx.StopLoop(); Ctx.Sfx.Play(_boomSound);
            _ui.Hint("");
            _ui.Explode(seat);
            ShowRound();
            Tweener.Delay(700, () =>
            {
                if (step != _step) return;
                _ui.Hint(seat == _me ? "Bạn bị loại!" : $"{NameOf(seat)} bị loại!");
                if (seat == _me) { _ui.SetWatching(true); Ctx.Sfx.Fail(); }
                foreach (var v in _ui.Players) if (_s.Alive[v.Index]) v.Cheer(1.6f);
            }, _ui);
        }
    }
}
