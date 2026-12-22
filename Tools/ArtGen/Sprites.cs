// Công thức vẽ từng hình tạm của Bằng Á (theo mockup hiệu ứng). Mỗi hình ghi ra một file PNG
// đặt cạnh màn hình dùng nó, giống cách chia thư mục của Solitaire Classic.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArtGen
{
    public static class Sprites
    {
        static readonly Color Ink = Painter.Hex("#241d38");
        static Vector2 V(float x, float y) => new Vector2(x, y);
        static readonly Color ShadowC = new Color(0, .02f, .1f, .45f);

        const string GP = "Gameplay/Arts/Atlas/Gameplay/";
        const string BD = "Gameplay/Arts/Atlas/Board/";
        const string CM = "UI/Common/Arts/Common/";
        const string PL = "UI/PlayUI/Arts/Atlas/PlayUI/";
        const string RS = "UI/ResultUI/Arts/Atlas/ResultUI/";

        public static IEnumerable<(string path, Func<Painter> draw)> All()
        {
            /* ---------- nhân vật (hình tròn tạm) ---------- */
            // thân và mặt nhân vật nằm ở Atlas/Characters, vẽ bằng Tools/CharGen theo nét mockup
            yield return (GP + "char_hand.png", () => { var p = new Painter(64, 64, -16, -16, 32); p.Circle(0, 0, 12, Color.white, Ink, 3.5f); p.Circle(-4, -5, 2.5f, new Color(1, 1, 1, .7f)); return p; });
            yield return (GP + "char_shadow.png", () => { var p = new Painter(128, 32, -36, -9, 72); p.Ellipse(0, 0, 34, 8, ShadowC); return p; });
            yield return (GP + "ico_crown.png", () =>
            {
                var p = new Painter(128, 96, -2, -2, 44);
                p.Polygon(new[] { V(4, 24), V(2, 6), V(12, 14), V(20, 2), V(28, 14), V(38, 6), V(36, 24) }, Painter.Hex("#FFD23F"), Ink, 3);
                return p;
            });
            yield return (GP + "gun_toy.png", () =>
            {
                var p = new Painter(192, 112, -2, -2, 64);
                p.RoundRect(14, 16, 12, 16, 4, Painter.Hex("#FF9F43"), Ink, 3);
                p.RoundRect(4, 4, 44, 16, 7, Painter.Hex("#7FD6FF"), Ink, 3);
                p.RoundRect(44, 6, 12, 12, 3, Painter.Hex("#FF5A6A"), Ink, 3);
                // tay cầm súng là hình riêng (GunHand) tô theo màu nhân vật
                p.Circle(12, 10, 2.5f, Color.white);
                return p;
            });
            yield return (GP + "ring_me_dashed.png", () => Dashed(new Color(1, 1, 1, .55f), 3, 14));
            yield return (GP + "ring_target.png", () => Dashed(Color.white, 4, 0));
            yield return (GP + "timer_ring.png", () => { var p = new Painter(256, 256, -50, -50, 100); p.Circle(0, 0, 42, null, Color.white, 11); return p; });
            yield return (GP + "timer_disc.png", () => { var p = new Painter(128, 128, -1, -1, 2); p.Circle(0, 0, .98f, Color.white); return p; });

            /* ---------- hiệu ứng ---------- */
            yield return (GP + "fx_aura_glow.png", () =>
            {
                // đậm ở tâm, nhạt dần ra ngoài
                var p = new Painter(128, 128, -1, -1, 2);
                float[] ts = { 0, .31f, .6f, .83f, 1f }, al = { 1, .85f, .45f, .15f, 0 };
                p.CircleShaded(0, 0, 1, q =>
                {
                    float t = Mathf.Clamp01(q.magnitude);
                    for (int i = 1; i < ts.Length; i++) if (t <= ts[i]) return new Color(1, 1, 1, Mathf.Lerp(al[i - 1], al[i], (t - ts[i - 1]) / (ts[i] - ts[i - 1])));
                    return new Color(1, 1, 1, 0);
                });
                return p;
            });
            yield return (GP + "fx_bang_burst.png", () =>
            {
                var p = new Painter(512, 384, -100, -75, 200);
                for (int i = 0; i < 10; i++)
                {
                    float a = i / 10f * Mathf.PI * 2 + .3f;
                    p.Line(Mathf.Cos(a) * 92, Mathf.Sin(a) * 68, Mathf.Cos(a) * 112, Mathf.Sin(a) * 82, new Color(1, 1, 1, .9f), 4);
                }
                p.Polygon(Painter.Star(14, 92, 62, .12f), Painter.Hex("#FF4757"), Ink, 6);
                var inner = Painter.Star(14, 76, 52, .1f);
                float r = 6 * Mathf.Deg2Rad;
                for (int i = 0; i < inner.Count; i++) inner[i] = new Vector2(inner[i].x * Mathf.Cos(r) - inner[i].y * Mathf.Sin(r), inner[i].x * Mathf.Sin(r) + inner[i].y * Mathf.Cos(r));
                p.Polygon(inner, Painter.Hex("#FFE14D"), Ink, 4);
                return p;
            });
            yield return (GP + "fx_pop_star.png", () => { var p = new Painter(128, 128, -50, -50, 100); p.Polygon(Painter.Star(8, 46, 20, 0, 1), Color.white, Ink, 5); return p; });
            yield return (GP + "fx_shout_lines.png", () =>
            {
                var p = new Painter(128, 128, -50, -50, 100);
                float[,] l = { { -44, -14, -34, -10 }, { -46, 4, -35, 4 }, { -42, 20, -33, 15 }, { 44, -14, 34, -10 }, { 46, 4, 35, 4 }, { 42, 20, 33, 15 } };
                for (int i = 0; i < 6; i++) p.Line(l[i, 0], l[i, 1], l[i, 2], l[i, 3], Ink, 5);
                return p;
            });
            yield return (GP + "fx_streak.png", () => { var p = new Painter(64, 16, 0, 0, 64); p.RoundRect(1, 2, 62, 12, 6, Color.white); return p; });

            /* ---------- sàn ---------- */
            yield return (BD + "bg_floor_tile.png", () =>
            {
                var p = new Painter(64, 64, 0, 0, 64);
                p.Polygon(new[] { V(0, 0), V(64, 0), V(64, 64), V(0, 64) }, Painter.Hex("#14295f"));
                p.Polygon(new[] { V(32, 0), V(64, 32), V(32, 64), V(0, 32) }, Painter.Hex("#172e69"));
                return p;
            });
            yield return (BD + "bg_carpet.png", () =>
            {
                var p = new Painter(256, 256, -1, -1, 2);
                Color a = Painter.Hex("#3a6ad0"), b = Painter.Hex("#26489f");
                p.CircleShaded(0, 0, .99f, q => Color.Lerp(a, b, Mathf.Clamp01((q - V(0, -.1f)).magnitude)));
                return p;
            });
            yield return (BD + "bg_carpet_shadow.png", () => { var p = new Painter(128, 128, -1, -1, 2); p.Circle(0, 0, .98f, ShadowC); return p; });
            yield return (BD + "bg_carpet_scallop.png", () => { var p = new Painter(64, 64, -12, -12, 24); p.Circle(0, 0, 9.5f, Painter.Hex("#FFC2D6"), Ink, 1.6f); return p; });
            yield return (BD + "bg_center_disc.png", () =>
            {
                var p = new Painter(256, 256, -50, -50, 100);
                p.Circle(0, 0, 47, Painter.Hex("#2f5bbd"));
                for (int i = 0; i < 40; i++) { float a = i / 40f * Mathf.PI * 2; p.Circle(Mathf.Cos(a) * 47, Mathf.Sin(a) * 47, 1.2f, Painter.Hex("#FFE7A0")); }
                p.Circle(0, 0, 38, null, Painter.Hex("#8FB8FF", .5f), 1);
                return p;
            });
            yield return (BD + "bg_vignette.png", () =>
            {
                var p = new Painter(128, 128, -1, -1, 2);
                var c = Painter.Hex("#050c24");
                p.CircleShaded(0, 0, 1.5f, q => new Color(c.r, c.g, c.b, .65f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.75f, 1.41f, q.magnitude * 1.5f))));
                return p;
            });
            yield return (BD + "deco_dot.png", () => { var p = new Painter(32, 32, -1, -1, 2); p.Circle(0, 0, .95f, Color.white); return p; });
            yield return (BD + "deco_twinkle.png", () =>
            {
                var p = new Painter(64, 64, -10, -10, 20);
                var pts = Painter.Quad(V(0, -8), V(0, 0), V(8, 0), 8);
                Painter.Quad(V(8, 0), V(0, 0), V(0, 8), 8, pts); Painter.Quad(V(0, 8), V(0, 0), V(-8, 0), 8, pts); Painter.Quad(V(-8, 0), V(0, 0), V(0, -8), 8, pts);
                p.Polygon(pts, Painter.Hex("#CFE3FF"));
                return p;
            });
            yield return (BD + "deco_plant.png", () =>
            {
                var p = new Painter(320, 320, -80, -80, 160);
                p.Ellipse(0, 50, 50, 14, ShadowC);
                p.Circle(0, 0, 42, Painter.Hex("#F2A07B"), Ink, 3.5f);
                p.Circle(0, 0, 30, Painter.Hex("#6B4A3A"));
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 72f, r = a * Mathf.Deg2Rad;
                    p.Ellipse(Mathf.Sin(r) * 42, -Mathf.Cos(r) * 42, 17, 34, Painter.Hex("#7ED6A0"), Ink, 3, a);
                    p.Line(Mathf.Sin(r) * 18, -Mathf.Cos(r) * 18, Mathf.Sin(r) * 66, -Mathf.Cos(r) * 66, Painter.Hex("#4FAE78"), 2);
                }
                p.Circle(0, 0, 12, Painter.Hex("#A6EBC0"), Ink, 2.5f);
                return p;
            });
            yield return (BD + "deco_cushion_pink.png", () => Cushion("#FFB3C7"));
            yield return (BD + "deco_cushion_green.png", () => Cushion("#B5F2B0"));
            yield return (BD + "deco_lamp.png", () =>
            {
                var p = new Painter(256, 256, -160, -160, 320);
                p.CircleShaded(0, 0, 160, q => new Color(1, .91f, .66f, .55f * (1 - Mathf.Clamp01(q.magnitude))));
                p.Circle(0, 0, 45, Painter.Hex("#FFF3B0"), Ink, 3.5f);
                p.Circle(0, 0, 22, Painter.Hex("#FFE14D"), Ink, 2.5f);
                return p;
            });

            /* ---------- UI dùng chung ---------- */
            yield return (CM + "btn_panel_9slice.png", () => { var p = new Painter(96, 96, 0, 0, 96); p.RoundRect(2.5f, 2.5f, 91, 91, 22, Color.white, Ink, 5); return p; });
            yield return (CM + "cont_panel_soft_9slice.png", () => { var p = new Painter(96, 96, 0, 0, 96); p.RoundRect(2, 2, 92, 92, 22, Color.white); return p; });
            yield return (CM + "cont_pill_9slice.png", () => { var p = new Painter(64, 64, 0, 0, 64); p.RoundRect(2, 2, 60, 60, 30, Color.white, Ink, 4); return p; });
            yield return (CM + "cont_pill_soft_9slice.png", () => { var p = new Painter(64, 64, 0, 0, 64); p.RoundRect(1, 1, 62, 62, 31, Color.white); return p; });
            yield return (CM + "ico_disc_ink.png", () => { var p = new Painter(128, 128, -50, -50, 100); p.Circle(0, 0, 44, Color.white, Ink, 8); return p; });
            yield return (CM + "ico_check.png", () => { var p = new Painter(64, 64, 0, 0, 32); p.Polyline(new[] { V(8, 17), V(14, 23), V(25, 9) }, Ink, 4.5f); return p; });
            yield return (CM + "ico_disc.png", () => { var p = new Painter(64, 64, -1, -1, 2); p.Circle(0, 0, .96f, Color.white); return p; });

            /* ---------- màn hình chơi ---------- */
            yield return (PL + "btn_aa.png", () => { var p = new Painter(256, 256, -50, -50, 100); p.Circle(0, 0, 45, Painter.Hex("#FF8FAB"), Ink, 5); p.Polyline(Painter.Quad(V(-30, -18), V(-24, -32), V(-10, -37), 8), new Color(1, 1, 1, .55f), 4); return p; });
            yield return (PL + "btn_pause.png", () =>
            {
                var p = new Painter(128, 128, -50, -50, 100);
                p.Circle(0, 0, 44, Color.white, Ink, 7);
                p.RoundRect(-13, -15, 9, 30, 3, Ink); p.RoundRect(4, -15, 9, 30, 3, Ink);
                return p;
            });

            /* ---------- màn hình kết thúc ---------- */
            yield return (RS + "fx_confetti.png", () => { var p = new Painter(32, 40, 0, 0, 32); p.RoundRect(2, 2, 28, 36, 5, Color.white, Ink, 3); return p; });
        }

        static Painter Dashed(Color c, float w, int dashes)
        {
            var p = new Painter(160, 160, -50, -50, 100);
            if (dashes == 0) p.Circle(0, 0, 46, null, c, w);
            else for (int k = 0; k < dashes; k++)
                {
                    float a0 = k / (float)dashes * Mathf.PI * 2, a1 = a0 + Mathf.PI * 2 / dashes * .55f;
                    var pts = new List<Vector2>();
                    for (int j = 0; j <= 6; j++) { float a = Mathf.Lerp(a0, a1, j / 6f); pts.Add(new Vector2(Mathf.Cos(a) * 46, Mathf.Sin(a) * 46)); }
                    p.Polyline(pts, c, w);
                }
            return p;
        }

        static Painter Cushion(string color)
        {
            var p = new Painter(128, 128, -60, -60, 120);
            p.RoundRect(-44, -40, 100, 100, 30, ShadowC);
            p.RoundRect(-50, -50, 100, 100, 30, Painter.Hex(color), Ink, 3.5f);
            p.RoundRect(-32, -32, 64, 64, 20, null, new Color(1, 1, 1, .6f), 2.5f);
            p.Circle(0, 0, 7, Ink);
            return p;
        }
    }
}
