// Bằng Á: vẽ hình bằng code thành Texture2D (khử răng cưa), để không cần file ảnh.
// Toạ độ vẽ giống SVG: có viewBox, trục y hướng xuống.
using System.Collections.Generic;
using UnityEngine;

namespace ArtGen
{
    public class Painter
    {
        readonly int W, H;
        readonly float vx, vy, s; // viewBox gốc và tỉ lệ px / đơn vị
        readonly Color[] px;

        public Painter(int w, int h, float viewX, float viewY, float viewW)
        {
            W = w; H = h; vx = viewX; vy = viewY; s = w / viewW;
            px = new Color[w * h];
        }

        public int Width => W;
        public int Height => H;

        public static Color Hex(string hex, float a = 1f)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            c.a = a;
            return c;
        }

        Vector2 P(Vector2 p) => new Vector2((p.x - vx) * s, (p.y - vy) * s);

        void Blend(int x, int y, Color c, float cov)
        {
            if (cov <= 0f) return;
            int i = (H - 1 - y) * W + x; // Texture2D gốc ở dưới
            var d = px[i];
            float a = c.a * Mathf.Clamp01(cov);
            float outA = a + d.a * (1 - a);
            if (outA <= 0f) return;
            px[i] = new Color(
                (c.r * a + d.r * d.a * (1 - a)) / outA,
                (c.g * a + d.g * d.a * (1 - a)) / outA,
                (c.b * a + d.b * d.a * (1 - a)) / outA,
                outA);
        }

        delegate float Sdf(Vector2 p); // khoảng cách có dấu tính bằng px, âm là ở trong

        void Shape(Rect bounds, Sdf sdf, Color? fill, Color? stroke, float strokeW, System.Func<Vector2, Color> shader = null)
        {
            float sw = strokeW * s;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(bounds.xMin - sw - 2));
            int x1 = Mathf.Min(W - 1, Mathf.CeilToInt(bounds.xMax + sw + 2));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(bounds.yMin - sw - 2));
            int y1 = Mathf.Min(H - 1, Mathf.CeilToInt(bounds.yMax + sw + 2));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var p = new Vector2(x + .5f, y + .5f);
                    float d = sdf(p);
                    if (fill.HasValue || shader != null)
                    {
                        var c = shader != null ? shader(p) : fill.Value;
                        Blend(x, y, c, .5f - d);
                    }
                    if (stroke.HasValue && sw > 0) Blend(x, y, stroke.Value, .5f - (Mathf.Abs(d) - sw / 2));
                }
        }

        public void Circle(float cx, float cy, float r, Color? fill, Color? stroke = null, float sw = 0)
        {
            var c = P(new Vector2(cx, cy)); float R = r * s;
            Shape(new Rect(c.x - R, c.y - R, 2 * R, 2 * R), p => (p - c).magnitude - R, fill, stroke, sw);
        }

        /// <summary>Hình tròn tô màu theo shader (toạ độ chuẩn hoá -1..1).</summary>
        public void CircleShaded(float cx, float cy, float r, System.Func<Vector2, Color> shader, Color? stroke = null, float sw = 0)
        {
            var c = P(new Vector2(cx, cy)); float R = r * s;
            Shape(new Rect(c.x - R, c.y - R, 2 * R, 2 * R), p => (p - c).magnitude - R, null, stroke, sw, p => shader((p - c) / R));
        }

        public void Ellipse(float cx, float cy, float rx, float ry, Color? fill, Color? stroke = null, float sw = 0, float rotDeg = 0)
        {
            var c = P(new Vector2(cx, cy)); float RX = rx * s, RY = ry * s;
            float a = -rotDeg * Mathf.Deg2Rad, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            float R = Mathf.Max(RX, RY);
            Shape(new Rect(c.x - R, c.y - R, 2 * R, 2 * R), p =>
            {
                var q = p - c;
                q = new Vector2(q.x * ca - q.y * sa, q.x * sa + q.y * ca);
                float k = new Vector2(q.x / RX, q.y / RY).magnitude;
                return (k - 1) * Mathf.Min(RX, RY);
            }, fill, stroke, sw);
        }

        public void Line(float x1, float y1, float x2, float y2, Color c, float w)
        {
            var a = P(new Vector2(x1, y1)); var b = P(new Vector2(x2, y2)); float hw = w * s / 2;
            var r = Rect.MinMaxRect(Mathf.Min(a.x, b.x) - hw, Mathf.Min(a.y, b.y) - hw, Mathf.Max(a.x, b.x) + hw, Mathf.Max(a.y, b.y) + hw);
            Shape(r, p => SegDist(p, a, b) - hw, c, null, 0);
        }

        public void Polyline(IList<Vector2> pts, Color c, float w)
        {
            for (int i = 0; i + 1 < pts.Count; i++) Line(pts[i].x, pts[i].y, pts[i + 1].x, pts[i + 1].y, c, w);
        }

        public void Polygon(IList<Vector2> pts, Color? fill, Color? stroke = null, float sw = 0)
        {
            var q = new Vector2[pts.Count];
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            for (int i = 0; i < q.Length; i++)
            {
                q[i] = P(pts[i]);
                minX = Mathf.Min(minX, q[i].x); maxX = Mathf.Max(maxX, q[i].x);
                minY = Mathf.Min(minY, q[i].y); maxY = Mathf.Max(maxY, q[i].y);
            }
            Shape(Rect.MinMaxRect(minX, minY, maxX, maxY), p =>
            {
                float best = float.MaxValue; bool inside = false;
                for (int i = 0, j = q.Length - 1; i < q.Length; j = i++)
                {
                    best = Mathf.Min(best, SegDist(p, q[i], q[j]));
                    if ((q[i].y > p.y) != (q[j].y > p.y) && p.x < (q[j].x - q[i].x) * (p.y - q[i].y) / (q[j].y - q[i].y) + q[i].x) inside = !inside;
                }
                return inside ? -best : best;
            }, fill, stroke, sw);
        }

        public void RoundRect(float x, float y, float w, float h, float r, Color? fill, Color? stroke = null, float sw = 0)
        {
            var c = P(new Vector2(x + w / 2, y + h / 2)); float hx = w * s / 2, hy = h * s / 2, R = r * s;
            Shape(new Rect(c.x - hx, c.y - hy, 2 * hx, 2 * hy), p =>
            {
                var q = new Vector2(Mathf.Abs(p.x - c.x) - hx + R, Mathf.Abs(p.y - c.y) - hy + R);
                return Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - R;
            }, fill, stroke, sw);
        }

        static float SegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a; float l = ab.sqrMagnitude;
            float t = l > 0 ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / l) : 0;
            return (p - (a + ab * t)).magnitude;
        }

        /// <summary>Lấy mẫu đường cong bậc hai giống lệnh Q của SVG.</summary>
        public static List<Vector2> Quad(Vector2 a, Vector2 ctrl, Vector2 b, int n = 12, List<Vector2> into = null)
        {
            var l = into ?? new List<Vector2>();
            for (int i = (into != null && into.Count > 0) ? 1 : 0; i <= n; i++)
            {
                float t = i / (float)n, u = 1 - t;
                l.Add(u * u * a + 2 * u * t * ctrl + t * t * b);
            }
            return l;
        }

        /// <summary>Ngôi sao n cánh giống starPath trong mockup.</summary>
        public static List<Vector2> Star(int n, float r1, float r2, float jitter, float ry = .72f)
        {
            var l = new List<Vector2>();
            for (int i = 0; i < n * 2; i++)
            {
                float a = Mathf.PI * i / n - Mathf.PI / 2;
                float r = (i % 2 == 1 ? r2 : r1) * (1 + (jitter != 0 ? Mathf.Sin(i * 7.3f) * jitter : 0));
                l.Add(new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * ry));
            }
            return l;
        }

        /// <summary>Ghi ra PNG (RGBA 8 bit).</summary>
        public byte[] ToPng()
        {
            var raw = new byte[H * (W * 4 + 1)];
            int o = 0;
            for (int row = 0; row < H; row++)
            {
                raw[o++] = 0;
                int y = H - 1 - row; // px lưu từ dưới lên
                for (int x = 0; x < W; x++)
                {
                    var c = px[y * W + x];
                    raw[o++] = B(c.r); raw[o++] = B(c.g); raw[o++] = B(c.b); raw[o++] = B(c.a);
                }
            }
            return Png.Encode(W, H, raw);
        }
        static byte B(float v) => (byte)System.Math.Round(Mathf.Clamp01(v) * 255);
    }
}
