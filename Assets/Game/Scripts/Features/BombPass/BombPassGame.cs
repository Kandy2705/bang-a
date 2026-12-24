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
            _ui.PauseRequested += AskPause;
            _ui.Show();
            _ui.Build(Ctx.Players.Select((p, i) => (p.Name, p.Look, i == _me)).ToList());
            _ui.SetRoom(Ctx.RoomText);
            ShowRound();
            _ui.SetWatching(Ctx.Watching);
        }

        void ShowRound() => _ui.SetRound(Ctx.RoundText.Length > 0 ? Ctx.RoundText : $"Còn {_s.AliveCount} người");

        void OnDestroy() { _step++; if (Ctx?.Sfx != null) Ctx.Sfx.StopLoop(); }

        public override void OnMessage(NetMsg m)
        {
            switch (m.t)
            {
                case NetType.BombRound: OnRound(m.turn, m.seat, m.ms); break;
                case NetType.Throw: OnThrow(m.shooter, m.target, m.ms); break;
                case NetType.BombStage: OnStage(m.stage); break;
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
            _ui.SetPickable(null);
            _ui.DropBomb(holder, ms);
            _ui.Hint(round == 1 ? "Bom rơi trúng ai đây…" : "Bom mới tới!");
            Ctx.Sfx.Tick();
            Tweener.Delay(ms, () => { if (step == _step) Landed(holder); }, _ui);
        }

        void OnPicked(int seat)
        {
            if (!BombRules.CanThrow(_s, _me, seat)) return;
            _ui.SetPickable(null);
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
            _ui.SetPickable(null);
            Ctx.Sfx.Play(_throwSound, .8f);
            _ui.ThrowBomb(from, to, ms, () => { if (step == _step) Landed(to); });
            _ui.Hint($"{NameOf(from)} ném cho {NameOf(to)}!");
        }

        void Landed(int seat)
        {
            _s.Holder = seat; _s.Phase = BombPhase.Holding;
            _ui.Hold(seat);
            Ctx.Sfx.Play(_catchSound, .7f);
            Sizzle();
            Tell();
        }

        void Tell()
        {
            if (_s.Phase != BombPhase.Holding) return;
            if (_s.Holder != _me) { _ui.Hint($"{NameOf(_s.Holder)} đang cầm bom"); return; }
            int blocked = BombRules.BlockedTarget(_s);
            var to = BombRules.Targets(_s);
            _ui.SetPickable(to, blocked);
            string first = _s.Stage == BombStage.Danger ? "<color=#FF8A7A>Sắp nổ rồi, ném mau!</color>" : blocked >= 0 ? "<color=#FFE14D>Hai bạn vừa chuyền qua lại rồi!</color>" : "<color=#FFE14D>Bom đang ở tay bạn!</color>";
            _ui.Hint(first + "\n" + (blocked >= 0 ? $"Lần này phải ném cho {NameOf(to[0])}" : to.Count == 1 ? $"Ném cho {NameOf(to[0])}" : "Ném cho người ngồi cạnh"), true);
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
            _ui.SetPickable(null);
            Ctx.Sfx.StopLoop(); Ctx.Sfx.Play(_boomSound);
            _ui.Hint("");
            _ui.Explode(seat);
            ShowRound();
            Tweener.Delay(700, () =>
            {
                if (step != _step) return;
                _ui.Hint(seat == _me ? "Bạn bị loại rồi!\n<size=75%>Vẫn xem và nói chuyện được</size>" : $"{NameOf(seat)} bị loại!");
                if (seat == _me) { _ui.SetWatching(true); Ctx.Sfx.Fail(); }
                foreach (var v in _ui.Players) if (_s.Alive[v.Index]) v.Cheer(1.6f);
            }, _ui);
        }
    }
}
