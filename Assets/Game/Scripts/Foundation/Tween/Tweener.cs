// Hiệu ứng chuyển động đơn giản bằng coroutine (thay cho PrimeTween khi project chưa cài).
// Chạy theo Time.deltaTime nên khi tạm dừng (timeScale = 0) mọi hiệu ứng đứng yên.
using System;
using System.Collections;
using UnityEngine;

namespace Game.Foundation.Tween
{
    public class Tweener : MonoBehaviour
    {
        static Tweener _instance;
        static Tweener I
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("[Tweener]");
                    DontDestroyOnLoad(go);
                    _instance = go.AddComponent<Tweener>();
                }
                return _instance;
            }
        }

        public static float EaseOut(float k) => 1 - Mathf.Pow(1 - k, 3);
        public static float EaseInOut(float k) => k < .5f ? 4 * k * k * k : 1 - Mathf.Pow(-2 * k + 2, 3) / 2;

        /// <summary>Nội suy tuyến tính qua các mốc (0..1), giống keyframe của CSS.</summary>
        public static float Keys(float k, float[] at, float[] v)
        {
            if (k <= at[0]) return v[0];
            for (int i = 1; i < at.Length; i++)
                if (k <= at[i]) return Mathf.Lerp(v[i - 1], v[i], (k - at[i - 1]) / Mathf.Max(1e-5f, at[i] - at[i - 1]));
            return v[v.Length - 1];
        }

        /// <summary>Gọi step(k) với k từ 0 tới 1 trong ms mili-giây. owner bị huỷ thì dừng.</summary>
        public static Coroutine Run(float ms, Action<float> step, Action done = null, UnityEngine.Object owner = null, bool unscaled = false)
            => I.StartCoroutine(I.Go(ms / 1000f, step, done, owner, owner != null, unscaled));

        public static void Delay(float ms, Action fn, UnityEngine.Object owner = null) => Run(ms, _ => { }, fn, owner);

        public static void Stop(Coroutine c) { if (c != null && _instance != null) _instance.StopCoroutine(c); }

        IEnumerator Go(float dur, Action<float> step, Action done, UnityEngine.Object owner, bool hasOwner, bool unscaled)
        {
            float t = 0;
            while (true)
            {
                if (hasOwner && owner == null) yield break;
                float k = dur <= 0 ? 1 : Mathf.Clamp01(t / dur);
                step(k);
                if (k >= 1) break;
                yield return null;
                t += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            }
            if (!hasOwner || owner != null) done?.Invoke();
        }
    }
}
