using System;
using System.Collections.Generic;
using System.Linq;
using Game.Features.Gameplay;
using Game.Features.Gameplay.Core;
using Game.Foundation.Audio;
using Game.Foundation.Tween;

namespace Game.Features.BombPass
{
    /// <summary>
    /// Một ván Bom chuyền tay trên máy này: nhận từng việc trọng tài báo (vòng mới, ném, đổi mặt, nổ) rồi hiện ra.
    /// Trọng tài là server khi chơi online, hoặc BombReferee chạy ngay trên máy khi chơi thử (BombPassDemo); lớp này không cần biết.
    /// </summary>
    public class BombPassGame
    {
        readonly BombPassUI _ui;
        readonly SfxService _sfx;
        readonly BombState _s;
        readonly int _me;
        int _step;   // tăng mỗi khi có việc mới, hiệu ứng cũ hẹn sau tự bỏ qua

        /// <summary>Bạn chọn ném cho ghế này; trọng tài đồng ý thì sẽ gọi lại OnThrow.</summary>
        public event Action<int> ThrowRequested;
        /// <summary>Hết ván, đã xem nổ xong. Danh sách ghế xếp theo hạng.</summary>
        public event Action<List<int>> Finished;

        public BombPassUI UI => _ui;
        public BombState State => _s;

        public BombPassGame(BombPassUI ui, SfxService sfx, IList<(string name, CharacterData look)> players, int me, string room)
        {
            _ui = ui; _sfx = sfx; _me = me;
            _s = BombRules.Create(players.Select((p, i) => new PlayerInfo(i.ToString(), p.name)).ToList());
            _ui.Picked += OnPicked;
            _ui.Build(players.Select((p, i) => (p.name, p.look, i == me)).ToList());
            _ui.SetRoom(room);
            _ui.SetCount(_s.AliveCount, _s.Count);
        }

        public void Dispose() { _step++; _ui.Picked -= OnPicked; _sfx.StopLoop(); }

        string NameOf(int i) => $"<color=#FFE14D>{(i == _me ? "Bạn" : _s.Players[i].Name.Replace("<", "‹").Replace(">", "›"))}</color>";

        public void OnRound(int round, int holder, int ms)
        {
            int step = ++_step;
            _s.Round = round; _s.Holder = holder; _s.From = -1; _s.Stage = BombStage.Calm; _s.Phase = BombPhase.Ready;
            _ui.SetPickable(null);
            _ui.DropBomb(holder, ms);
            _ui.Hint(round == 1 ? "Bom rơi trúng ai đây…" : "Bom mới tới!");
            _sfx.Tick();
            Tweener.Delay(ms, () => { if (step == _step) Landed(holder); }, _ui);
        }

        void OnPicked(int seat)
        {
            if (!BombRules.CanThrow(_s, _me, seat)) return;
            _ui.SetPickable(null);
            int step = _step;
            ThrowRequested?.Invoke(seat);
            // trọng tài không nhận (hoặc tin bị trễ) thì cho chọn lại, đừng để người chơi kẹt với quả bom
            if (step == _step) Tweener.Delay(600, () => { if (step == _step) Tell(); }, _ui);
        }

        public void OnThrow(int from, int to, int ms)
        {
            int step = ++_step;
            _s.From = from; _s.Holder = to; _s.Phase = BombPhase.Flying;
            _ui.SetPickable(null);
            _sfx.BombThrow();
            _ui.ThrowBomb(from, to, ms, () => { if (step == _step) Landed(to); });
            _ui.Hint($"{NameOf(from)} ném cho {NameOf(to)}!");
        }

        void Landed(int seat)
        {
            _s.Holder = seat; _s.Phase = BombPhase.Holding;
            _ui.Hold(seat);
            _sfx.BombCatch();
            Sizzle();
            Tell();
        }

        void Tell()
        {
            if (_s.Phase != BombPhase.Holding) return;
            if (_s.Holder != _me) { _ui.Hint($"{NameOf(_s.Holder)} đang cầm bom"); return; }
            _ui.SetPickable(Enumerable.Range(0, _s.Count).Where(i => i != _me && _s.Alive[i]).ToList());
            _ui.Hint(_s.Stage == BombStage.Danger ? "<color=#FF8A7A>Sắp nổ rồi!</color>\nNém mau!" : "<color=#FFE14D>Bom đang ở tay bạn!</color>\nChạm một người để ném", true);
        }

        /// <summary>Tiếng ngòi cháy: càng gần nổ càng to và gấp.</summary>
        void Sizzle() => _sfx.BombFuse(_s.Stage == 0 ? .35f : _s.Stage == 1 ? .55f : .85f, _s.Stage == 0 ? 1 : _s.Stage == 1 ? 1.15f : 1.4f);

        public void OnStage(int stage)
        {
            _s.Stage = stage;
            _ui.SetStage(stage);
            Sizzle();
            Tell();
        }

        public void OnBoom(int seat, int winner)
        {
            int step = ++_step;
            _s.Alive[seat] = false; _s.OutOrder.Add(seat); _s.Winner = winner;
            _s.Phase = winner >= 0 ? BombPhase.Over : BombPhase.Boom;
            _ui.SetPickable(null);
            _sfx.StopLoop(); _sfx.BombBoom();
            _ui.Hint("");
            _ui.Explode(seat);
            _ui.SetCount(_s.AliveCount, _s.Count);
            Tweener.Delay(700, () =>
            {
                if (step != _step) return;
                _ui.Hint(seat == _me ? "Bạn bị loại rồi!\n<size=75%>Vẫn xem và nói chuyện được</size>" : $"{NameOf(seat)} bị loại!");
                if (seat == _me) { _ui.SetWatching(true); _sfx.Fail(); }
                foreach (var v in _ui.Players) if (_s.Alive[v.Index]) v.Cheer(1.6f);
            }, _ui);
            if (winner < 0) return;
            Tweener.Delay(3000, () => { if (step == _step) Finished?.Invoke(BombRules.Ranking(_s)); }, _ui);
        }
    }
}
