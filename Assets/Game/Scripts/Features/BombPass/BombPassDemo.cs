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

namespace Game.Features.BombPass
{
    /// <summary>
    /// Chơi thử Bom chuyền tay với bot, không cần server: mở scene BombPass_Demo rồi bấm Play
    /// (hoặc menu Sun Village > Chơi thử Bom chuyền tay). Đổi số người, độ khó bot ở Inspector.
    /// </summary>
    public class BombPassDemo : MonoBehaviour
    {
        [SerializeField] MiniGameSO _info;
        [SerializeField] UIAssetsSO _uiAssets;
        [SerializeField] AudioConfigSO _audioConfig;
        [SerializeField] GameplayConfigSO _gameplayConfig;
        [SerializeField] RectTransform _uiRoot;
        [SerializeField] SfxService _sfx;
        [Range(2, 8)] public int Players = 8;
        [Tooltip("0 Chậm, 1 Vừa, 2 Nhanh")] [Range(0, 2)] public int BotLevel = 1;
        [Tooltip("Bật thì bot chơi luôn phần của bạn, để ngồi xem")] public bool Watch;
        [Tooltip("0 là ngẫu nhiên")] public int Seed;

        UIManager _ui;
        MiniGameLoader _loader;
        BombReferee _referee;
        /// <summary>Null trong lúc màn chơi đang được nạp.</summary>
        public BombPassGame Game => _loader?.Current as BombPassGame;
        public BombReferee Referee => _referee;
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
            var cast = _gameplayConfig.PickCast(rnd.Next(_gameplayConfig.Characters.Count), Players - 1, rnd).OrderBy(_ => rnd.Next()).ToList();
            Me = rnd.Next(Players);
            var ctx = new MiniGameContext
            {
                Info = _info, Sfx = _sfx, Me = Me, RoomText = "chơi thử với bot",
                Players = cast.Select((c, i) => new MiniGamePlayer { Name = i == Me ? "Bạn" : c.Name, Look = c }).ToList(),
                Send = m =>
                {
                    if (m.t == NetType.Throw) _referee?.Throw(Me, m.target, (long)_clock);
                    else if (m.t == NetType.Shield) _referee?.Shield(Me, m.on, (long)_clock);
                },
            };
            _sfx.PlayMusic(); _sfx.Duck(false);
            _loader.Open(ctx, game => { if (game != null) Run(game, ctx, rnd); });
        }

        /// <summary>Trọng tài chạy tại chỗ, báo cho màn chơi bằng đúng những tin mà server sẽ gửi.</summary>
        void Run(MiniGame game, MiniGameContext ctx, System.Random rnd)
        {
            game.Begin(ctx);
            var referee = _referee = new BombReferee(ctx.Players.Select((p, i) => new PlayerInfo(i.ToString(), p.Name)).ToList(), new BombConfig(), i => i != Me || Watch, BotLevel, rnd.NextDouble);
            referee.RoundStarted += (round, seat, ms) => game.OnMessage(new NetMsg(NetType.BombRound) { turn = round, seat = seat, ms = ms, left = referee.FuseLeftMs });
            referee.Thrown += (from, to, ms) => game.OnMessage(new NetMsg(NetType.Throw) { shooter = from, target = to, ms = ms, left = referee.FuseLeftMs, on = referee.Bounced });
            referee.ShieldOpened += (seat, ms) => game.OnMessage(new NetMsg(NetType.Shield) { seat = seat, ms = ms });
            referee.Stunned += (seat, ms) => game.OnMessage(new NetMsg(NetType.Stun) { seat = seat, ms = ms });
            referee.StageChanged += stage => game.OnMessage(new NetMsg(NetType.BombStage) { stage = stage, left = referee.FuseLeftMs });
            referee.Exploded += seat => game.OnMessage(new NetMsg(NetType.Boom) { seat = seat, on = referee.State.Phase == BombPhase.Over });
            referee.Exploded += _ => { if (referee.State.Phase == BombPhase.Over) StartCoroutine(ShowWinner(ctx, referee.State.Winner)); };
            referee.Start(0);
        }

        IEnumerator ShowWinner(MiniGameContext ctx, int winner)
        {
            var game = _loader.Current;
            yield return new WaitForSeconds(3);
            yield return _ui.Prepare(EAssetUI.WinnerUI);
            if (_loader.Current != game || game == null) yield break;
            Finished = true;
            var view = _ui.ShowView<WinnersUI>(EAssetUI.WinnerUI);
            view.Bind($"{ctx.NameOf(winner)} đã thắng!", new[] { (ctx.NameOf(winner), ctx.Players[winner].Look.Yell) });
            view.AgainRequested += Restart; view.LobbyRequested += Restart;
            _sfx.Duck(true); _sfx.Win();
            yield return new WaitForSecondsRealtime(.4f);
            if (_loader.Current == game) _loader.Close();
        }

        void Update()
        {
            _clock += Time.deltaTime * 1000;
            _referee?.Tick((long)_clock);
        }

        void OnDestroy() => _loader?.Close(false);
    }
}
