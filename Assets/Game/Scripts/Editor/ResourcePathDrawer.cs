using System.IO;
using Game.Foundation.Assets;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>Ô kéo thả cho [ResourcePath]: nhận file nằm trong một thư mục tên Resources, lưu lại đường dẫn.</summary>
    [CustomPropertyDrawer(typeof(ResourcePathAttribute))]
    public class ResourcePathDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect r, SerializedProperty p, GUIContent label)
        {
            var type = ((ResourcePathAttribute)attribute).Type;
            var now = string.IsNullOrEmpty(p.stringValue) ? null : Resources.Load(p.stringValue, type);
            label = EditorGUI.BeginProperty(r, label, p);
            if (now == null && !string.IsNullOrEmpty(p.stringValue)) label.text += " (mất file)";
            EditorGUI.BeginChangeCheck();
            var picked = EditorGUI.ObjectField(r, label, now, type, false);
            if (EditorGUI.EndChangeCheck())
            {
                var path = picked == null ? "" : PathOf(picked);
                if (path == null) EditorUtility.DisplayDialog("Chưa dùng được", "File phải nằm trong một thư mục tên Resources thì game mới nạp lúc cần được.", "Đã hiểu");
                else p.stringValue = path;
            }
            EditorGUI.EndProperty();
        }

        /// <summary>Đường dẫn để Resources.Load, null nếu file không nằm trong thư mục Resources.</summary>
        public static string PathOf(Object asset)
        {
            const string dir = "/Resources/";
            var full = AssetDatabase.GetAssetPath(asset);
            int i = full.LastIndexOf(dir);
            return i < 0 ? null : Path.ChangeExtension(full.Substring(i + dir.Length), null);
        }
    }
}
