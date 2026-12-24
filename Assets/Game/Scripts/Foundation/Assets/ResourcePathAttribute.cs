using System;
using UnityEngine;

namespace Game.Foundation.Assets
{
    /// <summary>
    /// Chuỗi giữ ĐƯỜNG DẪN tới một file trong thư mục Resources, không giữ chính file đó, nên file chỉ vào RAM khi được gọi.
    /// Trong Inspector hiện thành ô kéo thả như bình thường (Editor/ResourcePathDrawer).
    /// </summary>
    public class ResourcePathAttribute : PropertyAttribute
    {
        public readonly Type Type;
        public ResourcePathAttribute(Type type) => Type = type;
    }
}
