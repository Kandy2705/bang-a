using System;
using System.Collections;
using System.Linq;
using Game.Features.Gameplay.UI;
using Game.Foundation.UI;
using UnityEngine;

namespace Game.Features.MiniGames
{
    /// <summary>Hết ván: hiện màn người thắng dùng chung, che kín rồi thì bỏ màn chơi để trả RAM.</summary>
    public static class MiniGameEnding
    {
        public static IEnumerator Show(UIManager ui, MiniGameLoader loader, MiniGameContext ctx, MiniGameResult r, Action again, Action menu)
        {
            var game = loader.Current;
            yield return ui.Prepare(EAssetUI.ResultUI);
            if (loader.Current != game) yield break;   // đã rời ván trong lúc nạp
            ctx.Sfx.Duck(true); ctx.Sfx.Win();
            var result = ui.ShowView<ResultUI>(EAssetUI.ResultUI);
            Bind(result, ctx, r);
            result.AgainRequested += again;
            result.MenuRequested += menu;
            yield return new WaitForSecondsRealtime(.4f);   // màn thắng hiện dần trong 0.22 giây
            if (loader.Current == game) loader.Close();
        }

        static void Bind(ResultUI ui, MiniGameContext ctx, MiniGameResult r)
        {
            int w = r.Ranking[0];
            var rows = r.Ranking.Select(i =>
            {
                var p = ctx.Players[i];
                string mine = i == ctx.Me && p.Name != "Bạn" ? " <alpha=#88>(bạn)" : "";
                return (MiniGameContext.Esc(p.Name) + mine, p.Look != null ? p.Look.Avatar : null, r.Scores != null ? r.Scores[i] : 0);
            }).ToList();
            var body = r.WinnerBody != null ? r.WinnerBody : ctx.Players[w].Look?.Yell;
            ui.Bind($"{ctx.NameOf(w)} đã thắng!", body, rows, string.Format(ctx.Info.WinSubtitle, ctx.Settings.winScore), r.Scores != null);
            ui.Confetti(ctx.Players.Where(p => p.Look != null).Select(p => p.Look.Shirt).ToArray());
        }
    }
}
