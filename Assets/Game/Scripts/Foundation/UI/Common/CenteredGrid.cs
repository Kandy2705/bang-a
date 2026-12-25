using UnityEngine;
using UnityEngine.UI;

namespace Game.Foundation.UI.Common
{
    /// <summary>
    /// Lưới tự xuống dòng theo bề ngang khung, hàng nào cũng canh giữa (GridLayoutGroup dồn hàng cuối về bên trái).
    /// Dùng cho danh sách 1 tới 8 người và lưới nhân vật.
    /// </summary>
    public class CenteredGrid : LayoutGroup
    {
        [Tooltip("Cỡ một ô")] public Vector2 Cell = new Vector2(160, 190);
        public Vector2 Spacing = new Vector2(16, 16);
        [Tooltip("Kéo ô rộng ra cho đầy hàng (danh sách tên)")] public bool Stretch;
        [Tooltip("Hàng cuối thiếu ô thì vẫn canh giữa (khi kéo ô cho đầy hàng)")] public bool CenterLast;

        int Columns
        {
            get
            {
                float w = rectTransform.rect.width - padding.horizontal;
                return Mathf.Max(1, Mathf.FloorToInt((w + Spacing.x + .01f) / (Cell.x + Spacing.x)));
            }
        }

        public override void CalculateLayoutInputHorizontal()
        {
            base.CalculateLayoutInputHorizontal();
            float w = padding.horizontal + Cell.x;
            SetLayoutInputForAxis(w, w, -1, 0);
        }

        public override void CalculateLayoutInputVertical()
        {
            int rows = Mathf.CeilToInt(rectChildren.Count / (float)Columns);
            float h = padding.vertical + rows * Cell.y + Mathf.Max(0, rows - 1) * Spacing.y;
            SetLayoutInputForAxis(h, h, -1, 1);
        }

        public override void SetLayoutHorizontal() => Arrange(0);
        public override void SetLayoutVertical() => Arrange(1);

        void Arrange(int axis)
        {
            int n = rectChildren.Count, cols = Columns;
            int rows = Mathf.CeilToInt(n / (float)cols);
            float inner = rectTransform.rect.width - padding.horizontal;
            float w = Stretch ? (inner - (cols - 1) * Spacing.x) / cols : Cell.x;
            float top = GetStartOffset(1, rows * Cell.y + Mathf.Max(0, rows - 1) * Spacing.y);
            for (int i = 0; i < n; i++)
            {
                int row = i / cols;
                if (axis == 1) { SetChildAlongAxis(rectChildren[i], 1, top + row * (Cell.y + Spacing.y), Cell.y); continue; }
                int inRow = Stretch && !CenterLast ? cols : Mathf.Min(cols, n - row * cols);
                float left = padding.left + (inner - inRow * w - (inRow - 1) * Spacing.x) / 2;
                SetChildAlongAxis(rectChildren[i], 0, left + i % cols * (w + Spacing.x), w);
            }
        }
    }
}
