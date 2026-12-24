using System;
using System.Collections.Generic;
using Game.Foundation.Assets;
using UnityEngine;

namespace Game.Foundation.UI
{
    /// <summary>
    /// Bảng tra id màn hình dùng chung → prefab. Màn chơi của từng trò không nằm ở đây mà ở MiniGameSO.
    /// Màn nhẹ thì gán thẳng Prefab (luôn ở trong RAM); màn nặng thì để trống Prefab và gán Path:
    /// chỉ nạp lúc mở, đóng lại là huỷ và trả RAM.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/UI/UI Assets", fileName = "UIAssets")]
    public class UIAssetsSO : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public EAssetUI Id;
            [Tooltip("Màn nhẹ, giữ sẵn trong RAM")] public BaseUI Prefab;
            [Tooltip("Màn nặng, chỉ nạp lúc mở")] [ResourcePath(typeof(GameObject))] public string Path;

            public bool OnDemand => Prefab == null;
            public BaseUI Load()
            {
                if (!OnDemand) return Prefab;
                var go = string.IsNullOrEmpty(Path) ? null : Resources.Load<GameObject>(Path);
                return go != null ? go.GetComponent<BaseUI>() : null;
            }
        }

        [SerializeField] List<Entry> _entries = new List<Entry>();
        public IReadOnlyList<Entry> Entries => _entries;

        public Entry Find(EAssetUI id) => _entries.Find(e => e.Id == id);

        public void Set(EAssetUI id, BaseUI prefab, string path = "")
        {
            var e = Find(id);
            if (e == null) _entries.Add(e = new Entry { Id = id });
            e.Prefab = prefab; e.Path = path;
        }
    }
}
