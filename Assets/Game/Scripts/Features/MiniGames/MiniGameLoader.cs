using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Features.Gameplay;
using Game.Foundation.Assets;
using UnityEngine;

namespace Game.Features.MiniGames
{
    /// <summary>
    /// Giữ nhiều nhất một màn chơi. Open: nạp nhân vật của những người trong ván và prefab của trò rồi tạo ra.
    /// Close: huỷ màn chơi, bỏ hình nhân vật, trả RAM.
    /// </summary>
    public class MiniGameLoader
    {
        readonly MonoBehaviour _host;
        readonly RectTransform _root;
        List<CharacterData> _cast = new List<CharacterData>();
        IEnumerator _load;   // giữ ở đây để thứ đang nạp dở không bị dọn nhầm
        int _ticket;   // tăng mỗi lần mở/đóng, lượt nạp cũ thấy khác thì tự thôi

        public MiniGame Current { get; private set; }
        public bool Loading { get; private set; }

        public MiniGameLoader(MonoBehaviour host, RectTransform root) { _host = host; _root = root; }

        /// <summary>Nạp trong nền rồi gọi <paramref name="ready"/> khi màn chơi đã tạo xong (chưa Begin). Nạp hỏng thì đưa null.</summary>
        public void Open(MiniGameContext ctx, Action<MiniGame> ready)
        {
            if (Current != null || Loading) Close();
            Loading = true;
            _host.StartCoroutine(_load = Load(++_ticket, ctx, ready));
        }

        IEnumerator Load(int ticket, MiniGameContext ctx, Action<MiniGame> ready)
        {
            _cast = ctx.Players.Select(p => p.Look).Where(l => l != null).Distinct().ToList();
            var screen = Resources.LoadAsync<GameObject>(ctx.Info.ScreenPath);
            var poses = _cast.Select(c => (look: c, load: Resources.LoadAsync<CharacterPosesSO>(CharacterPosesSO.PathOf(c)))).ToList();
            foreach (var p in poses)
            {
                yield return p.load;
                if (ticket != _ticket) yield break;
                p.look.Poses = p.load.asset as CharacterPosesSO;
            }
            yield return screen;
            if (ticket != _ticket) yield break;

            var prefab = screen.asset as GameObject;
            if (prefab == null || prefab.GetComponent<MiniGame>() == null)
            {
                Debug.LogError($"[MiniGame] Trò \"{ctx.Info.Title}\" chưa có màn chơi ở Resources/{ctx.Info.ScreenPath}");
                Close();
                ready(null);
                yield break;
            }
            var preload = prefab.GetComponent<MiniGame>().Preload(ctx);
            while (preload.MoveNext())
            {
                yield return preload.Current;
                if (ticket != _ticket) yield break;
            }

            var go = UnityEngine.Object.Instantiate(prefab, _root);
            go.name = prefab.name;
            go.transform.SetAsFirstSibling();   // dưới hộp tạm dừng và màn người thắng
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            Loading = false; _load = null;
            Current = go.GetComponent<MiniGame>();
            ready(Current);
        }

        /// <param name="release">False khi cả game đang tắt, khỏi dọn.</param>
        public void Close(bool release = true)
        {
            bool had = Current != null || Loading;
            _ticket++;
            Loading = false; _load = null;
            foreach (var c in _cast) c.Unload();
            _cast.Clear();
            if (Current != null) UnityEngine.Object.Destroy(Current.gameObject);
            Current = null;
            if (had && release) AssetRelease.Soon();
        }
    }
}
