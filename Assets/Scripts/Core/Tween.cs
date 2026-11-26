using System;
using System.Collections.Generic;
using UnityEngine;

namespace SandFlow.Core
{
    /// <summary>Tiny unscaled-time tween runner used by all UI animations.</summary>
    public class Tween : MonoBehaviour
    {
        class Job
        {
            public float time, duration, delay;
            public Action<float> step;
            public Action done;
            public object owner;
            public bool finished;
        }

        static Tween instance;
        readonly List<Job> jobs = new List<Job>();

        static Tween Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("Tweens");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<Tween>();
                }
                return instance;
            }
        }

        public static void Run(float duration, Action<float> step, Action done = null, float delay = 0f, object owner = null)
        {
            Job j = new Job { duration = Mathf.Max(0.0001f, duration), step = step, done = done, delay = delay, owner = owner };
            Instance.jobs.Add(j);
        }

        public static void Delay(float delay, Action done)
        {
            Run(0.0001f, null, done, delay);
        }

        public static void Kill(object owner)
        {
            if (instance == null || owner == null) return;
            foreach (Job j in instance.jobs)
                if (j.owner == owner) j.finished = true;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            int count = jobs.Count;
            for (int i = 0; i < count; i++)
            {
                Job j = jobs[i];
                if (j.finished) continue;
                if (j.delay > 0f) { j.delay -= dt; continue; }
                j.time += dt;
                float t = Mathf.Clamp01(j.time / j.duration);
                try
                {
                    if (j.step != null) j.step(t);
                    if (t >= 1f)
                    {
                        j.finished = true;
                        if (j.done != null) j.done();
                    }
                }
                catch (Exception)
                {
                    j.finished = true; // target destroyed mid-tween
                }
            }
            jobs.RemoveAll(x => x.finished);
        }

        public static float OutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        public static float OutCubic(float t) { float u = 1f - t; return 1f - u * u * u; }
        public static float InCubic(float t) { return t * t * t; }
        public static float InOut(float t) { return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f; }

        public static float OutElastic(float t)
        {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            const float c4 = (2f * Mathf.PI) / 3f;
            return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;
        }
    }
}
