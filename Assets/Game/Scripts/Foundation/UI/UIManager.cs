using System.Collections.Generic;
using System.Linq;
using Game.Foundation.Assets;
using UnityEngine;

namespace Game.Foundation.UI
{
    /// <summary>
    /// Mở màn hình theo id: tạo từ prefab trong UIAssets, đặt lên trên cùng của lớp UI.
    /// Màn nặng (UIAssets để Path) đóng xong là bị huỷ và trả RAM.
    /// </summary>
    public class UIManager
    {
        readonly UIAssetsSO _assets;
        readonly RectTransform _root;
        readonly Dictionary<EAssetUI, BaseUI> _views = new Dictionary<EAssetUI, BaseUI>();

        readonly Dictionary<EAssetUI, ResourceRequest> _ready = new Dictionary<EAssetUI, ResourceRequest>();   // màn nặng đã nạp trước, chờ mở

        public UIManager(UIAssetsSO assets, RectTransform root) { _assets = assets; _root = root; }

        /// <summary>Nạp trước một màn nặng trong nền để lúc mở không khựng: yield return Prepare(id) rồi ShowView. Màn nhẹ thì trả null.</summary>
        public ResourceRequest Prepare(EAssetUI id)
        {
            var e = _assets.Find(id);
            if (e == null || !e.OnDemand || string.IsNullOrEmpty(e.Path) || (_views.TryGetValue(id, out var v) && v != null)) return null;
            return _ready[id] = Resources.LoadAsync<GameObject>(e.Path);
        }

        public T ShowView<T>(EAssetUI id) where T : BaseUI
        {
            if (!_views.TryGetValue(id, out var view) || view == null)
            {
                var entry = _assets.Find(id);
                var prefab = entry?.Load();
                if (prefab == null) { Debug.LogError($"[UIManager] Chưa có prefab cho {id} trong UIAssets"); return null; }
                view = Object.Instantiate(prefab, _root);
                view.name = prefab.name;
                _ready.Remove(id);
                view.Id = id;
                var rt = (RectTransform)view.transform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
                _views[id] = view;
                if (entry.OnDemand) view.Closed += Discard;
            }
            view.transform.SetAsLastSibling();
            view.Show();
            return (T)view;
        }

        void Discard(BaseUI view)
        {
            _views.Remove(view.Id);
            Object.Destroy(view.gameObject);
            AssetRelease.Soon();
        }

        public void Close(EAssetUI id) { if (_views.TryGetValue(id, out var v) && v != null) v.Close(); }

        /// <summary>Màn đã tạo (kể cả đang ẩn), null nếu chưa có.</summary>
        public BaseUI Find(EAssetUI id) => _views.TryGetValue(id, out var v) && v != null ? v : null;

        public void CloseAll() { foreach (var v in _views.Values.ToList()) if (v != null && v.IsOpen) v.Close(); }
        /// <summary>Đóng hết, chừa lại một màn.</summary>
        public void CloseAll(EAssetUI except) { foreach (var v in _views.Values.ToList()) if (v != null && v.IsOpen && v.Id != except) v.Close(); }
    }
}
