// Âm thanh tạm của Bằng Á, tạo bằng code (giống bản web) rồi ghi ra file WAV.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ArtGen
{
    public static class Sounds
    {
        const int SR = 44100;

        public static IEnumerable<(string path, float[] data)> All()
        {
            var r = new System.Random(7);
            for (int i = 1; i <= 4; i++) yield return ($"Audio/SFX/sfx_bang_{i:00}.wav", MakeBang(r));
            for (int i = 1; i <= 2; i++) yield return ($"Audio/SFX/sfx_bang_pop_{i:00}.wav", MakePop(r));
            yield return ("Audio/SFX/sfx_bang_water_01.wav", MakeWater(r));
            yield return ("Audio/SFX/sfx_bang_pang_01.wav", MakePang(r));
            for (int i = 1; i <= 10; i++) yield return ($"Audio/SFX/sfx_aa_{i:00}.wav", MakeAa(r));
            yield return ("Audio/Music/bgm_main_loop.wav", Music.MakeLoop());
            yield return ("Audio/SFX/sfx_fail.wav", MakeFail());
            yield return ("Audio/SFX/sfx_ding.wav", MakeDing());
            yield return ("Audio/SFX/sfx_win.wav", MakeWin());
            yield return ("Audio/SFX/sfx_tick.wav", MakeTick());
        }

        public static byte[] Wav(float[] d)
        {
            var ms = new MemoryStream();
            var w = new BinaryWriter(ms);
            w.Write("RIFF".ToCharArray()); w.Write(36 + d.Length * 2); w.Write("WAVE".ToCharArray());
            w.Write("fmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(SR); w.Write(SR * 2); w.Write((short)2); w.Write((short)16);
            w.Write("data".ToCharArray()); w.Write(d.Length * 2);
            foreach (var v in d) w.Write((short)Math.Round(Math.Clamp(v, -1f, 1f) * 32000));
            return ms.ToArray();
        }

        static float[] Clip(string name, float[] d) => d;

        static float Env(float t, float attack, float len) => t < attack ? t / attack : Mathf.Exp(-5f * (t - attack) / Mathf.Max(.001f, len - attack));

        static float[] MakeBang(System.Random r)
        {
            float len = .35f; int n = (int)(SR * len);
            var d = new float[n];
            float lp = 0, f0 = 3000 + (float)r.NextDouble() * 2500, ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float cut = Mathf.Lerp(f0, 300, Mathf.Pow(t / len, .4f));
                float a = 1 - Mathf.Exp(-2 * Mathf.PI * cut / SR);
                lp += a * ((float)r.NextDouble() * 2 - 1 - lp);
                float fr = Mathf.Lerp(160, 40, t / .25f);
                ph += 2 * Mathf.PI * fr / SR;
                float thump = t < .3f ? Mathf.Sin(ph) * .8f * Mathf.Exp(-t * 14) : 0;
                d[i] = (lp * .9f * Mathf.Exp(-t * 13) + thump) * .8f;
            }
            return Clip("bang", d);
        }

        static float[] MakePop(System.Random r)
        {
            float len = .18f; int n = (int)(SR * len);
            var d = new float[n];
            float f0 = 700 + (float)r.NextDouble() * 500, ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                ph += 2 * Mathf.PI * Mathf.Lerp(f0, f0 * .25f, Mathf.Clamp01(t / .12f)) / SR;
                float sq = Mathf.Sin(ph) > 0 ? 1 : -1;
                float noise = t < .08f ? ((float)r.NextDouble() * 2 - 1) * .5f * Mathf.Exp(-t * 40) : 0;
                d[i] = sq * .3f * Mathf.Exp(-t * 25) + noise;
            }
            return Clip("pop", d);
        }

        /// <summary>Súng nước: tiếng xịt ngắn rồi lách tách giọt nước.</summary>
        static float[] MakeWater(System.Random r)
        {
            float len = .6f; int n = (int)(SR * len);
            var d = new float[n];
            var bp = new Band(2200, 1.2f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float noise = (float)r.NextDouble() * 2 - 1;
                d[i] = bp.Run(noise) * (t < .22f ? Mathf.Min(1, t / .01f) * Mathf.Exp(-t * 6) : 0) * 1.6f;
            }
            for (int k = 0; k < 6; k++)
            {
                float st = .2f + k * .06f + (float)r.NextDouble() * .03f, f0 = 900 + (float)r.NextDouble() * 900, ph = 0;
                int i0 = (int)(st * SR);
                for (int i = 0; i < SR * .05f && i0 + i < n; i++)
                {
                    float t = i / (float)SR;
                    ph += 2 * Mathf.PI * (f0 + 9000 * t) / SR;
                    d[i0 + i] += Mathf.Sin(ph) * .25f * Mathf.Exp(-t * 70);
                }
            }
            return Clip("water", d);
        }

        /// <summary>Tiếng người giả "pằng!": bật hơi p, nguyên âm a ngắn, đuôi ng ngân mũi.</summary>
        static float[] MakePang(System.Random r)
        {
            float bas = 210 + (float)r.NextDouble() * 60, len = .5f; int n = (int)(SR * len);
            var d = new float[n];
            var f1 = new Band(800, 5); var f2 = new Band(1200, 6); var f3 = new Band(2500, 8);
            var n1 = new Band(300, 4); var n2 = new Band(2200, 6);
            float ph = 0, peak = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float f = bas * (t < .06f ? Mathf.Lerp(1.25f, 1.15f, t / .06f) : Mathf.Lerp(1.15f, .8f, (t - .06f) / (len - .06f)));
                ph += f / SR; ph -= Mathf.Floor(ph);
                float saw = ph * 2 - 1;
                float vowel = f1.Run(saw) + f2.Run(saw) + f3.Run(saw);
                float nasal = n1.Run(saw) * 1.6f + n2.Run(saw) * .3f;
                float mix = Mathf.Clamp01((t - .14f) / .08f);
                float burst = t < .015f ? ((float)r.NextDouble() * 2 - 1) * (1 - t / .015f) * 1.5f : 0;
                float env = t < .02f ? t / .02f : (t < .35f ? 1 : Mathf.Lerp(1, 0, (t - .35f) / .15f));
                d[i] = (vowel * (1 - mix) + nasal * mix) * env + burst;
                peak = Mathf.Max(peak, Mathf.Abs(d[i]));
            }
            for (int i = 0; i < n; i++) d[i] = d[i] / Mathf.Max(peak, .001f) * .75f;
            return Clip("pang", d);
        }

        // Bộ lọc băng thông (RBJ) để giả tiếng người "Á".
        class Band
        {
            float b0, b2, a1, a2, x1, x2, y1, y2;
            public Band(float f, float q)
            {
                float w = 2 * Mathf.PI * f / SR, al = Mathf.Sin(w) / (2 * q), a0 = 1 + al;
                b0 = al / a0; b2 = -al / a0; a1 = -2 * Mathf.Cos(w) / a0; a2 = (1 - al) / a0;
            }
            public float Run(float x)
            {
                float y = b0 * x + b2 * x2 - a1 * y1 - a2 * y2;
                x2 = x1; x1 = x; y2 = y1; y1 = y;
                return y;
            }
        }

        static float[] MakeAa(System.Random r)
        {
            float bas = 330 + (float)r.NextDouble() * 260, len = .55f + (float)r.NextDouble() * .25f, vib = 7 + (float)r.NextDouble() * 4;
            int n = (int)(SR * len);
            var d = new float[n];
            var f1 = new Band(850, 5); var f2 = new Band(1250, 6); var f3 = new Band(2600, 8);
            float ph = 0, peak = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float f = t < .08f ? Mathf.Lerp(bas * .8f, bas * 1.35f, t / .08f) : Mathf.Lerp(bas * 1.35f, bas * .75f, (t - .08f) / (len - .08f));
                f += Mathf.Sin(2 * Mathf.PI * vib * t) * bas * .05f;
                ph += f / SR; ph -= Mathf.Floor(ph);
                float saw = ph * 2 - 1;
                float y = f1.Run(saw) + f2.Run(saw) + f3.Run(saw);
                float env = t < .03f ? t / .03f : (t < len * .7f ? 1 : Mathf.Lerp(1, 0, (t - len * .7f) / (len * .3f)));
                d[i] = y * env;
                peak = Mathf.Max(peak, Mathf.Abs(d[i]));
            }
            for (int i = 0; i < n; i++) d[i] = d[i] / Mathf.Max(peak, .001f) * .7f;
            return Clip("aa", d);
        }

        static void Tone(float[] d, float start, float len, Func<float, float> freq, float vol, Func<float, float> wave)
        {
            int i0 = (int)(start * SR), n = (int)(len * SR);
            float ph = 0;
            for (int i = 0; i < n && i0 + i < d.Length; i++)
            {
                float t = i / (float)SR;
                ph += freq(t) / SR; ph -= Mathf.Floor(ph);
                d[i0 + i] += wave(ph) * vol * Env(t, .015f, len);
            }
        }
        static float Tri(float ph) => 1 - 4 * Mathf.Abs(ph - .5f);
        static float Sine(float ph) => Mathf.Sin(ph * 2 * Mathf.PI);

        static float[] MakeFail()
        {
            var d = new float[(int)(SR * 1.35f)];
            float[] fq = { 392, 370, 349, 330 };
            for (int i = 0; i < 4; i++)
            {
                float f = fq[i]; bool lastNote = i == 3;
                Tone(d, i * .22f, lastNote ? .6f : .2f, t => lastNote ? f * Mathf.Lerp(1, .94f, t / .5f) : f, .25f, Tri);
            }
            return Clip("fail", d);
        }

        static float[] MakeDing()
        {
            var d = new float[(int)(SR * .5f)];
            Tone(d, 0, .35f, t => 988, .3f, Sine);
            Tone(d, .08f, .35f, t => 1319, .3f, Sine);
            return Clip("ding", d);
        }

        /// <summary>Kèn chúc mừng ngắn: lên giọng, hợp âm cuối ngân và rung.</summary>
        static float[] MakeWin()
        {
            var d = new float[(int)(SR * 2.4f)];
            float[,] notes = { { 523, 0, .13f }, { 523, .15f, .1f }, { 523, .27f, .1f }, { 659, .4f, .3f }, { 587, .72f, .13f }, { 659, .86f, .13f }, { 784, 1.0f, 1.2f } };
            for (int i = 0; i < notes.GetLength(0); i++)
            {
                float f = notes[i, 0]; bool last = i == notes.GetLength(0) - 1;
                Tone(d, notes[i, 1], notes[i, 2], t => last ? f * (1 + .012f * Mathf.Sin(t * 2 * Mathf.PI * 6)) : f, .22f, Tri);
                Tone(d, notes[i, 1], notes[i, 2], t => f * 2, .06f, Sine);
            }
            foreach (float f in new[] { 523f, 659f }) Tone(d, 1.0f, 1.2f, t => f, .14f, Tri);
            Tone(d, 1.0f, 1.3f, t => 262, .2f, Tri);
            return Clip("win", d);
        }

        static float[] MakeTick()
        {
            var d = new float[(int)(SR * .07f)];
            Tone(d, 0, .06f, t => 1500, .2f, Sine);
            return Clip("tick", d);
        }
    }
}
