using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Foundation.UI
{
    /// <summary>Bảng tra id màn hình → prefab (giống UIAssets.asset của Solitaire).</summary>
    [CreateAssetMenu(menuName = "Game/UI/UI Assets", fileName = "UIAssets")]
    public class UIAssetsSO : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public EAssetUI Id;
            public BaseUI Prefab;
            [Tooltip("Giữ lại sau khi đóng để mở lại nhanh")] public bool Cached = true;
        }

        [SerializeField] List<Entry> _entries = new List<Entry>();
        public IReadOnlyList<Entry> Entries => _entries;

        public Entry Find(EAssetUI id) => _entries.Find(e => e.Id == id);

        public void Set(EAssetUI id, BaseUI prefab, bool cached = true)
        {
            var e = Find(id);
            if (e == null) _entries.Add(e = new Entry { Id = id });
            e.Prefab = prefab; e.Cached = cached;
        }
    }
}
