using System.Collections;
using System.Linq;
using Game.Features.Gameplay;
using Game.Features.Gameplay.Core;
using Game.Features.MiniGames;
using Game.Features.Online.Shared;
using Game.Features.Party;
using Game.Foundation.Audio;
using Game.Foundation.UI;
using Game.Foundation.UI.Common;
using UnityEngine;

namespace Game.Features.Peek
{
    /// <summary>
    /// Chơi thử Thò thụt với bot, không cần server: mở scene Peek_Demo rồi bấm Play
    /// (hoặc menu Sun Village > Chơi thử Thò thụt). Đổi số người, độ khó bot ở Inspector.
    /// </summary>
    public class PeekDemo : MonoBehaviour
    {
        [SerializeField] MiniGameSO _info;
        [SerializeField] UIAssetsSO _uiAssets;
        [SerializeField] AudioConfigSO _audioConfig;
        [SerializeField] GameplayConfigSO _gameplayConfig;
        [SerializeField] RectTransform _uiRoot;
        [SerializeField] SfxService _sfx;
        [Range(2, 8)] public int Players = 6;
        [Tooltip("0 Chậm, 1 Vừa, 2 Nhanh")] [Range(0, 2)] public int BotLevel = 1;
        [Tooltip("Bật thì bot chơi luôn phần của bạn, để ngồi xem")] public bool Watch;
        [Tooltip("0 là ngẫu nhiên")] public int Seed;

        UIManager _ui;
        MiniGameLoader _loader;
        PeekReferee _referee;
        /// <summary>Null trong lúc màn chơi đang được nạp.</summary>
        public PeekGame Game => _loader?.Current as PeekGame;
        public PeekReferee Referee => _referee;
        public int Me { get; private set; }
        public bool Finished { get; private set; }
        float _clock;

        void Start()
        {
            Application.targetFrameRate = 60;
            CanvasFit.Ensure(_uiRoot);
            _sfx.Construct(_audioConfig);
            _ui = new UIManager(_uiAssets, _uiRoot);
            _loader = new MiniGameLoader(this, _uiRoot);
            Restart();
        }

        public void Restart()
        {
            _ui.CloseAll();
            Finished = false; _clock = 0; _referee = null;
            var rnd = Seed == 0 ? new System.Random() : new System.Random(Seed);
            int n = Players;
            var cast = _gameplayConfig.PickCast(rnd.Next(_gameplayConfig.Characters.Count), n - 1, rnd).OrderBy(_ => rnd.Next()).ToList();
            Me = rnd.Next(n);
            var players = cast.Select((c, i) => new MiniGamePlayer { Name = i == Me ? "Bạn" : c.Name, Look = c }).ToList();
            var referee = new PeekReferee(players.Select((p, i) => new PlayerInfo(i.ToString(), p.Name)).ToList(), new PeekConfig(), i => i != Me || Watch, BotLevel, rnd.NextDouble);
            var ctx = new MiniGameContext
            {
                Info = _info, Sfx = _sfx, Me = Watch ? -1 : Me, RoomText = "chơi thử với bot", Players = players,
                Begin = new NetMsg(NetType.Begin),
                Send = m => { if (m.t == NetType.PeekPress) _referee?.Press(Me, m.turn, (PeekAct)m.stage, m.ms, (long)_clock); },
            };
            _sfx.PlayMusic(); _sfx.Duck(false);
            _loader.Open(ctx, game => { if (game != null) Run(game, ctx, referee); });
        }

        /// <summary>Trọng tài chạy tại chỗ, báo cho màn chơi bằng đúng những tin mà server sẽ gửi.</summary>
        void Run(MiniGame game, MiniGameContext ctx, PeekReferee referee)
        {
            game.Begin(ctx);
            var s = referee.State;
            referee.Cued += c => game.OnMessage(new NetMsg(NetType.PeekCue) { turn = c.Index, stage = (int)c.Act, target = (int)c.Feint, left = c.FeintMs, shooter = (int)c.Say, ms = c.SayMs, windowMs = c.WindowMs });
            referee.Pressed += (seat, act) => game.OnMessage(new NetMsg(NetType.PeekPress) { seat = seat, turn = s.Cue.Index, stage = (int)act });
            referee.Closed += wrong => game.OnMessage(new NetMsg(NetType.PeekClose) { turn = s.Cues - 1, scores = s.Lives.ToArray() });
            referee.Finished += seat =>
            {
                game.OnMessage(new NetMsg(NetType.PeekEnd) { seat = seat });
                StartCoroutine(ShowWinner(ctx, Enumerable.Range(0, s.Count).OrderByDescending(i => s.Lives[i]).ThenBy(i => s.Slow[i]).First()));
            };
            _clock = 0;
            referee.Start(0);
            _referee = referee;
        }

        IEnumerator ShowWinner(MiniGameContext ctx, int winner)
        {
            var game = _loader.Current;
            yield return new WaitForSeconds(3);
            yield return _ui.Prepare(EAssetUI.WinnerUI);
            if (_loader.Current != game || game == null) yield break;
            Finished = true;
            var view = _ui.ShowView<WinnersUI>(EAssetUI.WinnerUI);
            view.Bind($"{ctx.NameOf(winner)} giỏi nhất!", new[] { (ctx.NameOf(winner), ctx.Players[winner].Look.Yell) });
            view.AgainRequested += Restart; view.LobbyRequested += Restart;
            _sfx.Duck(true); _sfx.Win();
            yield return new WaitForSecondsRealtime(.4f);
            if (_loader.Current == game) _loader.Close();
        }

        void Update()
        {
            _clock += Time.unscaledDeltaTime * 1000;
            _referee?.Tick((long)_clock);
        }

        void OnDestroy() => _loader?.Close(false);
    }
}
