using UnityEngine;

namespace SandFlow.Audio
{
    /// <summary>Procedurally synthesized sound effects.</summary>
    public static class SynthClips
    {
        public const int Rate = 44100;

        static AudioClip Make(string name, float[] data)
        {
            AudioClip c = AudioClip.Create(name, data.Length, 1, Rate, false);
            c.SetData(data, 0);
            return c;
        }

        static float[] Buf(float seconds) { return new float[Mathf.Max(1, (int)(seconds * Rate))]; }

        static void Bell(float[] b, float start, float freq, float dur, float amp)
        {
            int s0 = (int)(start * Rate);
            int n = (int)(dur * Rate);
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Exp(-t * 6f / dur) * Mathf.Min(1f, t * 400f);
                float v = Mathf.Sin(2f * Mathf.PI * freq * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * freq * 2.01f * t) * Mathf.Exp(-t * 10f)
                          + 0.15f * Mathf.Sin(2f * Mathf.PI * freq * 3.02f * t) * Mathf.Exp(-t * 18f);
                b[s0 + i] += v * env * amp;
            }
        }

        public static AudioClip Click()
        {
            float[] b = Buf(0.07f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float f = Mathf.Lerp(1100f, 600f, t / 0.07f);
                b[i] = Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 60f) * 0.5f;
            }
            return Make("click", b);
        }

        public static AudioClip Ding()
        {
            float[] b = Buf(0.6f);
            Bell(b, 0f, 1318.5f, 0.6f, 0.35f);
            return Make("ding", b);
        }

        public static AudioClip Coin()
        {
            float[] b = Buf(0.25f);
            Bell(b, 0f, 987.8f, 0.1f, 0.3f);
            Bell(b, 0.07f, 1318.5f, 0.18f, 0.3f);
            return Make("coin", b);
        }

        public static AudioClip Pop()
        {
            float[] b = Buf(0.16f);
            float phase = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float f = Mathf.Lerp(380f, 1300f, t / 0.16f);
                phase += 2f * Mathf.PI * f / Rate;
                b[i] = Mathf.Sin(phase) * Mathf.Exp(-t * 22f) * 0.45f;
            }
            return Make("pop", b);
        }

        public static AudioClip Win()
        {
            float[] b = Buf(1.6f);
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            for (int k = 0; k < notes.Length; k++) Bell(b, k * 0.12f, notes[k], 0.5f, 0.25f);
            Bell(b, 0.5f, 523.25f, 1.1f, 0.18f);
            Bell(b, 0.5f, 659.25f, 1.1f, 0.18f);
            Bell(b, 0.5f, 1046.5f, 1.1f, 0.2f);
            return Make("win", b);
        }

        public static AudioClip Lose()
        {
            float[] b = Buf(1.0f);
            Bell(b, 0f, 392f, 0.4f, 0.25f);
            Bell(b, 0.18f, 329.6f, 0.4f, 0.25f);
            Bell(b, 0.36f, 261.6f, 0.6f, 0.28f);
            return Make("lose", b);
        }

        public static AudioClip Error()
        {
            float[] b = Buf(0.18f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float sq = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 150f * t));
                b[i] = sq * 0.18f * Mathf.Exp(-t * 10f);
            }
            return Make("error", b);
        }

        public static AudioClip Whoosh()
        {
            float[] b = Buf(0.5f);
            System.Random rng = new System.Random(3);
            float lp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float k = Mathf.Lerp(0.02f, 0.25f, Mathf.Sin(Mathf.PI * t / 0.5f));
                lp += ((float)rng.NextDouble() * 2f - 1f - lp) * k;
                b[i] = lp * Mathf.Sin(Mathf.PI * t / 0.5f) * 0.6f;
            }
            return Make("whoosh", b);
        }

        /// <summary>Looping scrape noise: band-limited noise with grainy crackles.</summary>
        public static AudioClip ScrapeLoop()
        {
            float[] b = Buf(1.0f);
            System.Random rng = new System.Random(7);
            float lp = 0f, hp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float n = (float)rng.NextDouble() * 2f - 1f;
                lp += (n - lp) * 0.35f;
                float band = lp - hp;
                hp += (lp - hp) * 0.05f;
                float grain = rng.NextDouble() < 0.004 ? ((float)rng.NextDouble() * 2f - 1f) * 0.8f : 0f;
                b[i] = band * 0.5f + grain;
            }
            b = Seamless(b, 2000);
            return Make("scrape", b);
        }

        /// <summary>Looping water flow: soft rumble with random bubble blips.</summary>
        public static AudioClip FlowLoop()
        {
            float[] b = Buf(2.0f);
            System.Random rng = new System.Random(11);
            float lp = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float n = (float)rng.NextDouble() * 2f - 1f;
                lp += (n - lp) * 0.06f;
                b[i] = lp * 0.5f;
            }
            for (int k = 0; k < 34; k++)
            {
                int s0 = rng.Next(0, b.Length - 4000);
                float f0 = 300f + (float)rng.NextDouble() * 500f;
                float phase = 0f;
                int len = 1500 + rng.Next(0, 2000);
                for (int i = 0; i < len; i++)
                {
                    float t = i / (float)Rate;
                    float f = f0 * (1f + t * 18f);
                    phase += 2f * Mathf.PI * f / Rate;
                    b[s0 + i] += Mathf.Sin(phase) * Mathf.Exp(-t * 45f) * 0.22f;
                }
            }
            b = Seamless(b, 3000);
            return Make("flow", b);
        }

        static float[] Seamless(float[] b, int fade)
        {
            int n = b.Length - fade;
            float[] o = new float[n];
            for (int i = 0; i < n; i++) o[i] = b[i];
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                o[i] = b[i] * k + b[n + i] * (1f - k);
            }
            return o;
        }
    }
}
