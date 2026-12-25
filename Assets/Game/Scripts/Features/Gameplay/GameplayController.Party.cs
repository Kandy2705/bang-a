using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Features.MiniGames;
using Game.Features.Online.Shared;
using Game.Features.Party;
using Game.Foundation.UI;
using UnityEngine;

namespace Game.Features.Gameplay
{
    /// <summary>
    /// Chơi theo màn: giới thiệu trò, chơi, xem ai bị loại, sang màn sau, cuối cùng là những người trụ lại.
    /// Server cầm nhịp: mỗi tin cho biết màn hình đó hiện bao lâu. Người bị loại vẫn nhận mọi tin và ngồi xem.
    /// </summary>
    public partial class GameplayController
    {
        int[] _table = new int[0];   // chỗ thứ i trong bàn của màn này là ghế nào trong phòng
        bool _begun;                 // màn chơi đã nạp xong và bắt đầu; chưa thì tin của trò để dành ở _early
        bool _away;                  // đã bấm về phòng chờ giữa ván
        Coroutine _flow;             // màn giới thiệu, kết quả hoặc người thắng đang chạy

        static float Now => Time.realtimeSinceStartup;
        string RoundText(NetMsg m) => $"Màn {m.round}/{m.rounds}";

        void Flow(IEnumerator next) { StopFlow(); _flow = StartCoroutine(next); }
        void StopFlow() { if (_flow != null) StopCoroutine(_flow); _flow = null; }

        void EndGameInput()
        {
            Time.timeScale = 1;
            _begun = false; _early.Clear();
            _ui.Close(EAssetUI.PauseUI);
            _ui.Close(EAssetUI.LeaveRoomUI);
        }

        /* ---------- vào màn ---------- */
        void OnBegin(NetMsg m)
        {
            if (_room == null) return;
            int at = Array.IndexOf(m.table, _room.you);
            if (_away && at < 0 && m.round > 1) return;   // bị loại rồi và đã về phòng chờ: không kéo vào xem nữa
            _away = false;
            _you = _room.you; _table = m.table; _online = true;
            EndGameInput();
            var info = _games.Find(m.game);
            if (info == null) { BackToLobby(); _onlineUI.Toast("Bản game này chưa có trò đó, cập nhật rồi vào lại nhé"); return; }
            Flow(PlayRound(m, info, at));
        }

        IEnumerator PlayRound(NetMsg m, MiniGameSO info, int me)
        {
            float until = Now + m.ms / 1000f;
            yield return _ui.Prepare(EAssetUI.RoundIntroUI);
            var intro = _ui.ShowView<RoundIntroUI>(EAssetUI.RoundIntroUI);
            intro.Bind(RoundText(m), info.Title, info.LoadIcon());
            _sfx.PlayMusic(); _sfx.Duck(false);
            yield return new WaitForSecondsRealtime(.3f);   // đợi màn này che kín rồi mới dọn thứ phía sau
            _ui.CloseAll(EAssetUI.RoundIntroUI);

            bool loaded = false;
            _ctx = new MiniGameContext
            {
                Info = info, Sfx = _sfx, Me = me, RoomText = $"phòng {_room?.code}", RoundText = RoundText(m), Settings = m.settings ?? new NetSettings(), Begin = m,
                Players = m.players.Select(p => new MiniGamePlayer { Name = p.name, Look = _config.Character(p.character) }).ToList(),
                Send = msg => _net?.Send(msg),
            };
            _loader.Open(_ctx, _ => loaded = true);
            _ui.Prepare(EAssetUI.ReactionUI);
            while (!loaded || Now < until)
            {
                if (intro.SetCount(Mathf.CeilToInt(until - Now))) _sfx.Tick();
                yield return null;
            }
            _flow = null;
            var game = Game;
            if (game == null) { BackToLobby(); _onlineUI.Toast("Không mở được trò này"); yield break; }
            game.PauseRequested += TogglePause;
            game.PlayerClicked += OnPlayerRow;
            game.Begin(_ctx);
            _begun = true;
            _ui.CloseAll();
            OpenReactions();
            RefreshVoiceBadges();
            while (_early.Count > 0 && Game == game) OnGameMessage(_early.Dequeue());
        }

        /* ---------- thả cảm xúc ---------- */
        void OpenReactions()
        {
            var view = _ui.ShowView<ReactionUI>(EAssetUI.ReactionUI);
            if (view == null) return;
            view.SetWatching(_ctx.Watching);
            view.Picked -= SendReact; view.Picked += SendReact;
        }

        void SendReact(int kind) => _net?.Send(new NetMsg(NetType.React) { stage = kind });

        void OnReact(NetMsg m)
        {
            if (!_online || !_begun || !(_ui.Find(EAssetUI.ReactionUI) is ReactionUI view) || !view.IsOpen) return;
            var p = Seat(m.seat);
            if (p != null) view.Fly(m.stage, m.seat == _you ? "Bạn" : Esc(p.name));
        }

        /* ---------- hết màn ---------- */
        (string name, Sprite avatar, int? score) Row(int seat, int[] scores)
        {
            var p = Seat(seat);
            int at = Array.IndexOf(_table, seat);
            string name = p == null ? "" : seat == _you ? $"<color=#1E88E5>{Esc(p.name)}</color>" : Esc(p.name);
            return (name, p == null ? null : _config.Character(p.character)?.Avatar, scores != null && at >= 0 && at < scores.Length ? scores[at] : (int?)null);
        }

        void OnRoundEnd(NetMsg m)
        {
            if (!_online || _room == null) return;
            _table = m.table;
            EndGameInput();
            Flow(ShowRoundEnd(m));
        }

        IEnumerator ShowRoundEnd(NetMsg m)
        {
            float start = Now, until = start + m.ms / 1000f;
            bool mine = m.seat == _you, told = false;
            yield return _ui.Prepare(EAssetUI.RoundResultUI);
            var view = _ui.ShowView<RoundResultUI>(EAssetUI.RoundResultUI);
            var safe = m.table.Where(s => s != m.seat).Select(s => Row(s, m.scores)).OrderByDescending(r => r.score ?? 0).ToList();
            view.Bind($"Kết quả màn {m.round}/{m.rounds}", safe, Row(m.seat, m.scores));
            _sfx.Duck(false);
            if (!mine) _sfx.Ding();
            bool cleared = false;
            while (Now < until)
            {
                int left = Mathf.Max(1, Mathf.CeilToInt(until - Now));
                view.SetNext(m.next >= 0 ? $"Màn {m.round + 1}/{m.rounds} sau {left} giây" : "");
                if (!cleared && Now - start > .5f) { cleared = true; _loader.Close(); }   // đã che kín: bỏ trò vừa chơi, trả RAM
                if (mine && !told && Now - start > 1.6f)
                {
                    told = true;
                    yield return _ui.Prepare(EAssetUI.EliminatedUI);
                    ShowEliminated(m.rank);
                }
                yield return null;
            }
        }

        void ShowEliminated(int rank)
        {
            var view = _ui.ShowView<EliminatedUI>(EAssetUI.EliminatedUI);
            view.Bind(Row(_you, null).avatar, rank, _room.players.Length);
            view.WatchRequested += () => _ui.Close(EAssetUI.EliminatedUI);
            view.LeaveRequested += ShowOnline;
            _sfx.Fail();
        }

        /* ---------- hết các màn ---------- */
        void OnPartyEnd(NetMsg m)
        {
            if (!_online || _room == null || m.table.Length == 0) return;
            _table = m.table;
            EndGameInput();
            Flow(ShowWinners(m));
        }

        IEnumerator ShowWinners(NetMsg m)
        {
            var id = m.table.Length == 1 ? EAssetUI.WinnerUI : EAssetUI.SurvivorsUI;
            var poses = m.players.Select(p => Resources.LoadAsync<CharacterPosesSO>(CharacterPosesSO.PathOf(_config.Character(p.character)))).ToList();
            yield return _ui.Prepare(id);
            foreach (var p in poses) yield return p;
            var view = _ui.ShowView<WinnersUI>(id);
            var people = new List<(string, Sprite)>();
            for (int i = 0; i < m.players.Length; i++)
            {
                var pose = poses[i].asset as CharacterPosesSO;
                people.Add((Row(m.table[i], null).name, pose != null ? pose.Yell : _config.Character(m.players[i].character)?.Avatar));
            }
            bool won = m.table.Contains(_you);
            string title = m.table.Length > 1 ? $"{m.table.Length} người trụ lại!" : won ? "Bạn đã thắng!" : $"{Esc(m.players[0].name)} đã thắng!";
            view.Bind(title, people);
            view.SetHost(IsHost);
            view.AgainRequested += () => _net?.Send(new NetMsg(NetType.Start));   // chơi lại luôn, giữ nguyên luật
            view.LobbyRequested += () => { if (IsHost) _net?.Send(new NetMsg(NetType.Again)); else BackToLobby(); };
            _sfx.Duck(true); _sfx.Win();
            yield return new WaitForSecondsRealtime(.4f);
            _ui.CloseAll(id);
            _loader.Close();
        }

        /// <summary>Chủ phòng rời đi thì người khác lên thay: nút Chơi lại sáng lên cho họ.</summary>
        void RefreshWinners()
        {
            foreach (var id in new[] { EAssetUI.WinnerUI, EAssetUI.SurvivorsUI })
                if (_ui.Find(id) is WinnersUI w && w.IsOpen) w.SetHost(IsHost);
        }

        /* ---------- màn luật chơi ---------- */
        void OpenRules()
        {
            if (_room == null) return;
            if (IsHost && _room.state == RoomState.Over) _net?.Send(new NetMsg(NetType.Again));   // ván trước xong rồi: đưa phòng về lúc chờ mới đổi luật được
            var view = _ui.ShowView<RulesUI>(EAssetUI.RulesUI);
            view.Changed -= OnSettings; view.Changed += OnSettings;
            view.CloseRequested -= CloseRules; view.CloseRequested += CloseRules;
            BindRules();
        }

        void CloseRules() => _ui.Close(EAssetUI.RulesUI);
        void BindRules() { if (_ui.Find(EAssetUI.RulesUI) is RulesUI r && r.IsOpen) r.Bind(_games, _room.settings, _room.players.Length, !IsHost || _room.state != RoomState.Lobby); }
    }
}
