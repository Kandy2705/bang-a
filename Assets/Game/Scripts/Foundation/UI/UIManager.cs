using System.Collections.Generic;
using UnityEngine;

namespace Game.Foundation.UI
{
    /// <summary>Mở màn hình theo id: tạo từ prefab trong UIAssets, đặt lên trên cùng của lớp UI.</summary>
    public class UIManager
    {
        readonly UIAssetsSO _assets;
        readonly RectTransform _root;
        readonly Dictionary<EAssetUI, BaseUI> _cache = new Dictionary<EAssetUI, BaseUI>();

        public UIManager(UIAssetsSO assets, RectTransform root) { _assets = assets; _root = root; }

        public T ShowView<T>(EAssetUI id) where T : BaseUI
        {
            if (!_cache.TryGetValue(id, out var view) || view == null)
            {
                var entry = _assets.Find(id);
                if (entry == null || entry.Prefab == null) { Debug.LogError($"[UIManager] Chưa có prefab cho {id} trong UIAssets"); return null; }
                view = Object.Instantiate(entry.Prefab, _root);
                view.name = entry.Prefab.name;
                view.Id = id;
                var rt = (RectTransform)view.transform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
                if (entry.Cached) _cache[id] = view;
                else view.Closed += v => Object.Destroy(v.gameObject);
            }
            view.transform.SetAsLastSibling();
            view.Show();
            return (T)view;
        }

        public T Get<T>(EAssetUI id) where T : BaseUI => _cache.TryGetValue(id, out var v) ? v as T : null;

        public void Close(EAssetUI id) { if (_cache.TryGetValue(id, out var v) && v != null) v.Close(); }

        public void CloseAll() { foreach (var v in _cache.Values) if (v != null && v.IsOpen) v.Close(); }
    }
}
