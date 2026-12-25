using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Features.Gameplay.Core;
using Game.Features.MiniGames;
using Game.Features.Online.Shared;
using Game.Foundation.Tween;
using UnityEngine;

namespace Game.Features.TugOfWar
{
    /// <summary>
    /// Một màn Kéo co trên máy này. Nhịp trống chạy theo đồng hồ của máy và lần bấm được chấm ngay tại chỗ rồi mới báo trọng tài
    /// "nhịp mấy, lệch bao nhiêu", nên mạng chậm không làm lệch nhịp. Dây đi đâu, ai thắng thì chờ trọng tài (server, hoặc TugDemo).
    /// Gắn ở gốc prefab TugOfWarUI, sống đúng một màn.
    /// </summary>
    [RequireComponent(typeof(TugUI))]
    public class TugGame : MiniGame
    {
        [Header("Tiếng riêng của trò này")]
        [SerializeField] AudioClip _drumSound;
        [SerializeField] AudioClip _pullSound, _missSound, _endSound;

        readonly TugConfig _cfg = new TugConfig();
        TugUI _ui;
        TugPosesSO[] _poses;
        int[] _team = new int[0];
        TugGrade[][] _grades;
        double _clock;       // ms từ lúc bắt đầu màn
        bool _running, _over;
        int _drummed = -1;   // nhịp cuối đã gõ trống
        int _pressed = -1;   // nhịp cuối bạn đã bấm
        int[] _points = new int[0];   // điểm từng người, 10 là một nhịp thật chuẩn
        int _hits;           // số lần bạn bấm trúng

        public TugUI UI => _ui;
        public double Clock => _clock;
        public override bool Playing => !_over;

        public override IEnumerator Preload(MiniGameContext ctx)
        {
            foreach (var l in ctx.Players.Select(p => p.Look).Where(l => l != null).Distinct().Select(l => Resources.LoadAsync<TugPosesSO>(TugPosesSO.PathOf(l))).ToList()) yield return l;
        }

        protected override void OnBegin()
        {
            int n = Ctx.Players.Count;
            _team = Ctx.Begin.scores != null && Ctx.Begin.scores.Length == n ? Ctx.Begin.scores : Enumerable.Range(0, n).Select(i => i % 2).ToArray();
            _grades = Enumerable.Range(0, _cfg.MaxBeats).Select(_ => new TugGrade[n]).ToArray();
            _points = new int[n];
            _ui = GetComponent<TugUI>();
            _ui.PauseRequested += AskPause;
            _ui.PullPressed += Press;
            _ui.Show();
            // đã nạp ở Preload nên lấy ra là có ngay
            _ui.Build(Ctx.Players.Select((p, i) => (p.Name, p.Look, p.Look != null ? Resources.Load<TugPosesSO>(TugPosesSO.PathOf(p.Look)) : null, _team[i], i == Ctx.Me)).ToList());
            _ui.SetRoom(Ctx.RoomText);
            _ui.SetRound(Ctx.RoundText.Length > 0 ? Ctx.RoundText : $"{n} người");
            _ui.SetWatching(Ctx.Watching);
        }

        void Update()
        {
            if (_ui == null || _over) return;
            bool playing = !Ctx.Watching;
            _ui.ShowControls(playing && Controls.Touch, playing && !Controls.Touch && _hits < 3);
            if (!_running || Paused) return;
            _clock += Time.unscaledDeltaTime * 1000;
            while (_drummed + 1 < _cfg.MaxBeats && TugRules.BeatAt(_cfg, _drummed + 1) <= _clock)
            {
                _drummed++;
                if (_clock - TugRules.BeatAt(_cfg, _drummed) < 150) { Ctx.Sfx.Play(_drumSound, .7f); _ui.Beat(); }   // máy vừa khựng thì bỏ qua nhịp cũ, đừng gõ dồn
            }
            if (Controls.SpacePressed) Press();
            _ui.ShowNotes(_cfg, (float)_clock, _pressed);
        }

        void Press()
        {
            if (!_running || _over || Paused || Ctx.Watching) return;
            int beat = TugRules.NearestBeat(_cfg, (int)_clock);
            if (beat <= _pressed) return;   // quá sớm, hoặc nhịp này bấm rồi
            _pressed = beat;
            int off = (int)_clock - TugRules.BeatAt(_cfg, beat);
            var g = TugRules.Grade(_cfg, off);
            Ctx.Send(new NetMsg(NetType.TugHit) { turn = beat, ms = off });
            if (g != TugGrade.Miss) _hits++;
            _ui.ShowGrade(g);
            Ctx.Sfx.Play(g == TugGrade.Miss ? _missSound : _pullSound, g == TugGrade.Perfect ? .9f : .6f);
            Judged(Ctx.Me, beat, g);
        }

        void Judged(int seat, int beat, TugGrade g)
        {
            if (seat < 0 || seat >= _team.Length || beat < 0 || beat >= _cfg.MaxBeats || _grades[beat][seat] != TugGrade.None) return;
            _grades[beat][seat] = g;
            _ui.Players[seat].Pull(g);
            if (g != TugGrade.Miss)
            {
                _points[seat] += (int)Math.Round((g == TugGrade.Perfect ? _cfg.PerfectPull : _cfg.GoodPull) * 10);
                _ui.Players[seat].SetScore(_points[seat]);
            }
            var mates = Enumerable.Range(0, _team.Length).Where(i => _team[i] == _team[seat]).Select(i => _grades[beat][i]).ToList();
            if (mates.All(x => x == TugGrade.Good || x == TugGrade.Perfect) && mates.Contains(TugGrade.Perfect)) _ui.Cheer(_team[seat]);
        }

        /// <summary>
        /// Đánh dấu người đang ít điểm nhất mỗi đội. Bằng điểm thì trọng tài còn xét độ lệch nhịp mà máy này không biết,
        /// nên đánh dấu hết những người bằng nhau; cả đội bằng nhau, hoặc đội một người, thì không đánh dấu ai.
        /// </summary>
        void MarkLowest()
        {
            for (int team = 0; team < 2; team++)
            {
                var seats = Enumerable.Range(0, _team.Length).Where(i => _team[i] == team).ToList();
                if (seats.Count == 0) continue;
                int low = seats.Min(i => _points[i]);
                bool all = seats.All(i => _points[i] == low);
                foreach (int i in seats) _ui.Players[i].SetLow(!all && _points[i] == low);
            }
        }

        public override void OnMessage(NetMsg m)
        {
            switch (m.t)
            {
                case NetType.TugStart: _running = true; _clock = m.ms; break;
                case NetType.TugHit: Judged(m.seat, m.turn, (TugGrade)m.stage); break;
                case NetType.TugBeat:
                    // máy này bị khựng, hoặc nạp màn lâu nên bắt đầu trễ: chạy theo lại đồng hồ của trọng tài
                    if (m.ms - _clock > 100 || m.ms - _clock < -400) _clock = m.ms;
                    _ui.SetRope(m.left / 1000.0);
                    if (m.turn >= 2) MarkLowest();   // vài nhịp đầu chưa nói lên gì
                    break;
                case NetType.TugEnd: OnEnd(m.shooter, m.seat); break;
            }
        }

        void OnEnd(int team, int seat)
        {
            if (_over) return;
            _over = true; _running = false;
            _ui.Finish(team);
            Ctx.Sfx.Play(_endSound);
            Tweener.Delay(700, () =>
            {
                _ui.Players[seat].SetOut();
                _ui.Hint(seat == Ctx.Me ? "Bạn bị loại!" : $"<color=#FFE14D>{Ctx.NameOf(seat)}</color> bị loại!");
                if (seat == Ctx.Me) { _ui.SetWatching(true); Ctx.Sfx.Fail(); }
            }, _ui);
        }

        public override void Toast(string rich, float ms) => _ui.Toast(rich, ms);

        public override void SetVoices(Func<int, (string id, bool mic)> of)
        {
            foreach (var p in _ui.Players) { var v = of(p.Index); p.SetVoice(v.id, v.mic); }
        }
    }
}
