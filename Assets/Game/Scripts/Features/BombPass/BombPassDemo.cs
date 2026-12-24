using System.Collections.Generic;
using System.Linq;
using Game.Features.Gameplay;
using Game.Features.Gameplay.Core;
using Game.Features.Gameplay.UI;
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
        BombReferee _referee;
        public BombPassGame Game { get; private set; }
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
            Restart();
        }

        public void Restart()
        {
            _ui.CloseAll();
            Game?.Dispose();
            Finished = false; _clock = 0;
            var rnd = Seed == 0 ? new System.Random() : new System.Random(Seed);
            var cast = _gameplayConfig.PickCast(rnd.Next(_gameplayConfig.Characters.Count), Players - 1, rnd).OrderBy(_ => rnd.Next()).ToList();
            Me = rnd.Next(Players);
            var people = cast.Select((c, i) => (i == Me ? "Bạn" : c.Name, c)).ToList();

            var ui = _ui.ShowView<BombPassUI>(EAssetUI.BombPassUI);
            Game = new BombPassGame(ui, _sfx, people, Me, "chơi thử với bot");
            var game = Game;
            _referee = new BombReferee(people.Select((p, i) => new PlayerInfo(i.ToString(), p.Item1)).ToList(), new BombConfig(), i => i != Me || Watch, BotLevel, rnd.NextDouble);
            var referee = _referee;
            referee.RoundStarted += game.OnRound;
            referee.Thrown += game.OnThrow;
            referee.StageChanged += game.OnStage;
            referee.Exploded += seat => game.OnBoom(seat, referee.State.Winner);
            game.ThrowRequested += seat => referee.Throw(Me, seat, (long)_clock);
            game.Finished += order =>
            {
                Finished = true;
                _sfx.Win();
                var result = _ui.ShowView<ResultUI>(EAssetUI.ResultUI);
                BombPassResult.Bind(result, people, order, Me);
                result.AgainRequested -= Restart; result.AgainRequested += Restart;
                result.MenuRequested -= Restart; result.MenuRequested += Restart;
            };
            _sfx.PlayMusic();
            referee.Start(0);
        }

        void Update()
        {
            _clock += Time.deltaTime * 1000;
            _referee?.Tick((long)_clock);
        }
    }

    /// <summary>Đổ kết quả Bom chuyền tay vào màn thắng dùng chung với Bằng Á (bảng xếp hạng không có điểm).</summary>
    public static class BombPassResult
    {
        public static void Bind(ResultUI ui, IList<(string name, CharacterData look)> people, List<int> order, int me)
        {
            int w = order[0];
            var rows = order.Select(i => (people[i].name + (i == me && people[i].name != "Bạn" ? " <alpha=#88>(bạn)" : ""),
                people[i].look.Avatar != null ? people[i].look.Avatar : people[i].look.Normal, 0)).ToList();
            string name = people[w].name.Replace("<", "‹").Replace(">", "›");
            ui.Bind(w == me ? "Bạn đã thắng!" : $"{name} đã thắng!", people[w].look, rows, "Trụ lại cuối cùng!", showScores: false, body: people[w].look.Yell);   // tư thế thắng của Bằng Á cầm súng, trò này giơ tay thôi
            ui.Confetti(people.Select(p => p.look.Shirt).ToArray());
        }
    }
}
