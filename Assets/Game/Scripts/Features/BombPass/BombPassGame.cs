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
        [SerializeField] AudioClip _throwSound, _catchSound, _boomSound, _shieldSound, _bounceSound, _stunSound;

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
            _ui.ShieldPressed += OpenShield;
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
            if (Controls.SpacePressed) OpenShield();
            bool incoming = _me >= 0 && _s.Holder == _me && _s.Phase == BombPhase.Flying;
            _ui.ReadyShield(_me, CanShield, incoming, _touch);
        }

        /* ---------- khiên: phím Space trên máy tính, nút khiên trên điện thoại ---------- */
        int _shieldTry;

        bool CanShield => !Paused && BombRules.CanShield(_s, _me);

        void OpenShield()
        {
            if (!CanShield) return;
            bool incoming = _s.Holder == _me;
            // hiện khiên ngay, không đợi trọng tài trả lời; trọng tài sẽ báo bom dội về hoặc choáng
            RaiseShield(_me, _s.Cfg.ShieldMs);
            int mine = ++_shieldTry;
            Ctx.Send(new NetMsg(NetType.Shield) { on = incoming });
            Tweener.Delay(_s.Cfg.ShieldMs + 1200, () =>
            {
                if (mine != _shieldTry || !_s.Shield[_me]) return;   // tin bị rơi: tự hạ khiên, đừng để kẹt
                _s.Shield[_me] = false; _ui.Players[_me].CloseShield(); Tell();
            }, _ui);
        }

        void RaiseShield(int seat, int ms)
        {
            if (_s.Shield[seat] || !_s.Alive[seat]) return;
            _s.Shield[seat] = true;
            _ui.Players[seat].OpenShield(ms);
            Ctx.Sfx.Play(_shieldSound, seat == _me ? .8f : .45f);
        }

        void OnStun(int seat, int ms)
        {
            if (!_s.Alive[seat]) return;
            _s.Shield[seat] = false; _s.Stun[seat] = true;
            int round = _s.Round;
            _ui.Players[seat].Stun(ms);
            Ctx.Sfx.Play(_stunSound, seat == _me ? .8f : .45f);
            if (seat == _me) Tell();
            Tweener.Delay(ms, () => { if (round != _s.Round || !_s.Alive[seat]) return; _s.Stun[seat] = false; if (seat == _me) Tell(); }, _ui);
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
            _ui.ShowTouchButtons(_touch && playing);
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
                case NetType.Throw: OnThrow(m.shooter, m.target, m.ms, m.on); _ui.Bomb.SetFuse(m.left); break;
                case NetType.Shield: RaiseShield(m.seat, m.ms); break;
                case NetType.Stun: OnStun(m.seat, m.ms); break;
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
            BombRules.DropShields(_s);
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

        /// <param name="bounced">Bom dội ra từ khiên của <paramref name="from"/>.</param>
        void OnThrow(int from, int to, int ms, bool bounced)
        {
            int step = ++_step;
            _s.PairThrows = to == _s.From ? _s.PairThrows + 1 : 1;
            _s.From = from; _s.Holder = to; _s.Phase = BombPhase.Flying;
            SetPickable(null);
            if (bounced) { _s.Shield[from] = false; _ui.Players[from].Deflect(); }
            Ctx.Sfx.Play(bounced ? _bounceSound : _throwSound, .8f);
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
            // đang choáng, hoặc khiên đang mở và chờ trọng tài báo bom dội về: chưa ném được
            if (_s.Holder == _me && (_s.Stun[_me] || _s.Shield[_me])) { SetPickable(null); _ui.Hint(""); return; }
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
            BombRules.DropShields(_s);
            foreach (var v in _ui.Players) v.CloseShield();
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
