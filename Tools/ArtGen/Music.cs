// Nhạc nền vui, nhịp vừa (116 BPM), vòng lặp 16 ô nhịp liền mạch: trống, bass, hợp âm gảy nhẹ và giai điệu.
// Mọi nốt ghi vào bộ đệm vòng nên đuôi nốt cuối tràn về đầu, lặp không bị hụt.
using System;
using UnityEngine;

namespace ArtGen
{
    public static class Music
    {
        const int SR = 44100;
        const float Bpm = 116f;
        static float Beat => 60f / Bpm;

        static float Midi(int n) => 440f * Mathf.Pow(2, (n - 69) / 12f);

        public static float[] MakeLoop()
        {
            int bars = 16;
            int len = (int)Math.Round(bars * 4 * Beat * SR);
            var d = new float[len];
            var rnd = new System.Random(11);

            // C - Am - F - G, ô nhịp cuối mỗi câu đổi thành G7 cho muốn quay lại
            int[][] chords = { new[] { 60, 64, 67 }, new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 55, 59, 62 } };
            int[] roots = { 48, 45, 41, 43 };

            for (int bar = 0; bar < bars; bar++)
            {
                int c = bar % 4;
                float t0 = bar * 4 * Beat;
                bool fill = bar % 8 == 7;

                // trống
                for (int b = 0; b < 4; b++)
                {
                    float t = t0 + b * Beat;
                    if (b == 0 || b == 2 || (fill && b == 3)) Kick(d, t);
                    if (b == 1 || b == 3) Snare(d, t, rnd, .16f);
                    Hat(d, t + Beat / 2, rnd, .05f);
                    Hat(d, t, rnd, .03f);
                }
                if (fill) { Snare(d, t0 + 3.5f * Beat, rnd, .1f); Snare(d, t0 + 3.75f * Beat, rnd, .12f); }

                // bass nảy: gốc - quãng 8 - quãng 5 - quãng 8
                int[] bassPat = { 0, 12, 7, 12 };
                for (int b = 0; b < 4; b++)
                {
                    int note = roots[c] + bassPat[b];
                    Note(d, t0 + b * Beat, Beat * .9f, Midi(note), .2f, Bass, .01f, 2.5f);
                }

                // hợp âm gảy ở phách lẻ (kiểu ska nhẹ)
                for (int b = 0; b < 4; b++)
                    foreach (int n in chords[c])
                        Note(d, t0 + b * Beat + Beat / 2, Beat * .35f, Midi(n + 12), .045f, Pulse, .005f, 7f);
            }

            // giai điệu: câu A (4 ô) và câu B (4 ô), lặp A-B-A-B'
            int[][] phraseA =
            {
                new[] { 76, -1, 79, 76, 74, -1, 72, -1 },
                new[] { 72, -1, 76, -1, 74, 72, 69, -1 },
                new[] { 69, 72, 74, -1, 76, -1, 74, 72 },
                new[] { 74, -1, -1, 71, 74, -1, 79, -1 },
            };
            int[][] phraseB =
            {
                new[] { 79, 79, 81, 79, 76, -1, 72, -1 },
                new[] { 76, -1, 72, 69, 72, -1, -1, -1 },
                new[] { 77, -1, 76, 74, 72, -1, 74, 76 },
                new[] { 74, -1, 71, -1, 67, -1, 71, 74 },
            };
            int[][] phraseB2 =
            {
                phraseB[0], phraseB[1], phraseB[2],
                new[] { 74, 76, 74, 71, 72, -1, -1, -1 },
            };
            int[][][] song = { phraseA, phraseB, phraseA, phraseB2 };
            for (int p = 0; p < 4; p++)
                for (int bar = 0; bar < 4; bar++)
                {
                    var line = song[p][bar];
                    float t0 = (p * 4 + bar) * 4 * Beat;
                    for (int k = 0; k < 8; k++)
                    {
                        if (line[k] < 0) continue;
                        int span = 1;
                        while (k + span < 8 && line[k + span] < 0 && span < 2) span++;
                        Note(d, t0 + k * Beat / 2, span * Beat / 2 * .92f, Midi(line[k]), .12f, Lead, .008f, 3.5f);
                    }
                }

            float peak = 0;
            foreach (var v in d) peak = Mathf.Max(peak, Mathf.Abs(v));
            for (int i = 0; i < d.Length; i++) d[i] = d[i] / peak * .55f;
            return d;
        }

        /* ---------- nhạc cụ ---------- */
        static float Bass(float ph) => (1 - 4 * Mathf.Abs(ph - .5f)) * .8f + Mathf.Sin(ph * 4 * Mathf.PI) * .2f;
        static float Pulse(float ph) => ph < .3f ? .6f : -.4f;
        static float Lead(float ph) => Mathf.Sin(ph * 2 * Mathf.PI) * .75f + Mathf.Sin(ph * 4 * Mathf.PI) * .2f + Mathf.Sin(ph * 6 * Mathf.PI) * .05f;

        static void Note(float[] d, float start, float len, float freq, float vol, Func<float, float> wave, float attack, float decay)
        {
            int i0 = (int)(start * SR), n = (int)((len + .08f) * SR);
            float ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                ph += freq / SR; ph -= Mathf.Floor(ph);
                float env = t < attack ? t / attack : Mathf.Exp(-decay * (t - attack));
                if (t > len) env *= Mathf.Max(0, 1 - (t - len) / .08f);
                d[(i0 + i) % d.Length] += wave(ph) * vol * env;
            }
        }

        static void Kick(float[] d, float start)
        {
            int i0 = (int)(start * SR), n = (int)(.25f * SR);
            float ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                ph += Mathf.Lerp(140, 45, Mathf.Min(1, t / .12f)) / SR;
                d[(i0 + i) % d.Length] += Mathf.Sin(ph * 2 * Mathf.PI) * .42f * Mathf.Exp(-t * 16);
            }
        }

        static void Snare(float[] d, float start, System.Random r, float vol)
        {
            int i0 = (int)(start * SR), n = (int)(.18f * SR);
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float noise = (float)(r.NextDouble() * 2 - 1);
                lp += (noise - lp) * .5f;
                float body = Mathf.Sin(t * 2 * Mathf.PI * 190) * Mathf.Exp(-t * 30) * .5f;
                d[(i0 + i) % d.Length] += (lp + body) * vol * Mathf.Exp(-t * 22);
            }
        }

        static void Hat(float[] d, float start, System.Random r, float vol)
        {
            int i0 = (int)(start * SR), n = (int)(.05f * SR);
            float prev = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float noise = (float)(r.NextDouble() * 2 - 1);
                float hp = noise - prev; prev = noise;
                d[(i0 + i) % d.Length] += hp * vol * Mathf.Exp(-t * 70);
            }
        }
    }
}
