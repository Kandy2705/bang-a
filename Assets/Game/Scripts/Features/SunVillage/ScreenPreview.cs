using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Features.SunVillage
{
    /// <summary>
    /// Khung xem thử các màn hình Sun Village trong scene SunVillage_Preview, không cần bấm Play.
    /// Màn hiện ra chỉ là bản xem (không lưu vào scene, không sửa được); muốn sửa thì mở prefab.
    /// Chọn màn ở menu Sun Village > Xem màn hình.
    /// </summary>
    [ExecuteAlways, RequireComponent(typeof(Canvas), typeof(CanvasScaler))]
    public class ScreenPreview : MonoBehaviour
    {
        [Serializable]
        public class Entry
        {
            public string Title;
            public GameObject Prefab;
            [Tooltip("Màn nằm phía sau (cho popup)")] public GameObject Under;
            [Tooltip("Vật cần bật để xem trạng thái này (đường dẫn trong prefab)")] public string[] On;
            [Tooltip("Vật cần tắt để xem trạng thái này")] public string[] Off;
        }

        public List<Entry> Screens = new List<Entry>();
        public int Index;

        int _shown = -1;
        readonly List<GameObject> _live = new List<GameObject>();

        void OnEnable() => _shown = -1;
        void OnDisable() => Clear();

        void Update()
        {
            Fit();
            if (_shown != Index || (_live.Count > 0 && _live[0] == null)) Show(Index);
        }

        public void Show(int index)
        {
            Clear();
            Index = _shown = index;
            if (index < 0 || index >= Screens.Count) return;
            var e = Screens[index];
            if (e.Under != null) Spawn(e.Under);
            var top = Spawn(e.Prefab);
            if (top == null) return;
            foreach (var p in e.On ?? Array.Empty<string>()) Set(top, p, true);
            foreach (var p in e.Off ?? Array.Empty<string>()) Set(top, p, false);
        }

        static void Set(GameObject root, string path, bool on)
        {
            var t = root.transform.Find(path);
            if (t != null) t.gameObject.SetActive(on);
            else Debug.LogWarning($"[Sun Village] {root.name} không có {path}");
        }

        GameObject Spawn(GameObject prefab)
        {
            if (prefab == null) return null;
            GameObject go;
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                go = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, transform);
                foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.DontSave | HideFlags.NotEditable;
            }
            else
#endif
                go = Instantiate(prefab, transform);
            _live.Add(go);
            return go;
        }

        void Clear()
        {
            foreach (var go in _live) if (go != null) { if (Application.isPlaying) Destroy(go); else DestroyImmediate(go); }
            _live.Clear();
        }

        /// <summary>Cùng cách co màn hình với CanvasFit của game (CanvasFit chỉ chạy lúc Play).</summary>
        public void Fit()
        {
            var size = GetComponent<Canvas>().renderingDisplaySize;
            if (size.x <= 0 || size.y <= 0) return;
            var s = GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var want = size.x < size.y ? new Vector2(1080, 1920) : new Vector2(1920, 1080);
            if (s.referenceResolution != want) s.referenceResolution = want;
        }
    }
}
