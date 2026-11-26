using System.Collections.Generic;
using UnityEngine;

namespace SandFlow.Rendering
{
    public class BgTheme
    {
        public string id, name;
        public Color top, bottom, accentA, accentB;
        public bool stars;
    }

    /// <summary>Soft gradient sky with drifting parallax cloud layers and a vignette.</summary>
    public class Background : MonoBehaviour
    {
        public static readonly BgTheme[] Themes =
        {
            new BgTheme { id = "bg_sky", name = "Sky", top = new Color(0.55f, 0.80f, 1f), bottom = new Color(1f, 0.93f, 0.86f), accentA = new Color(1f, 1f, 1f), accentB = new Color(0.85f, 0.93f, 1f) },
            new BgTheme { id = "bg_sunset", name = "Sunset", top = new Color(0.98f, 0.55f, 0.58f), bottom = new Color(1f, 0.86f, 0.58f), accentA = new Color(1f, 0.78f, 0.66f), accentB = new Color(1f, 0.92f, 0.78f) },
            new BgTheme { id = "bg_mint", name = "Mint", top = new Color(0.52f, 0.88f, 0.80f), bottom = new Color(0.96f, 0.98f, 0.86f), accentA = new Color(0.9f, 1f, 0.95f), accentB = new Color(0.75f, 0.95f, 0.88f) },
            new BgTheme { id = "bg_night", name = "Night", top = new Color(0.10f, 0.12f, 0.30f), bottom = new Color(0.38f, 0.26f, 0.52f), accentA = new Color(0.52f, 0.46f, 0.82f), accentB = new Color(0.36f, 0.34f, 0.66f), stars = true },
        };

        public static BgTheme Get(string id)
        {
            foreach (BgTheme t in Themes) if (t.id == id) return t;
            return Themes[0];
        }

        class Deco
        {
            public Transform tr;
            public SpriteRenderer[] parts;
            public float speed, phase, baseY, baseAlpha;
            public bool twinkle;
        }

        SpriteRenderer gradient, vignette;
        readonly List<Deco> decos = new List<Deco>();
        Transform decoRoot;
        public BgTheme Current { get; private set; }

        public void Init()
        {
            gradient = RenderUtil.SpriteObject("Gradient", transform, null, Color.white, RenderUtil.OrderBackground);
            gradient.transform.position = new Vector3(4.5f, 8f, 0f);
            vignette = RenderUtil.SpriteObject("Vignette", transform, ProcTex.Vignette, Color.white, RenderUtil.OrderVignette);
            vignette.transform.position = new Vector3(4.5f, 8f, 0f);
            RenderUtil.FitSprite(vignette, new Vector2(9.4f, 16.4f));
            // letterbox bars outside the 9x16 play area (visible on screens that are not 9:16)
            Color bar = new Color(0.12f, 0.10f, 0.18f, 1f);
            Vector4[] bars = { new Vector4(-25f, 8f, 50f, 120f), new Vector4(34f, 8f, 50f, 120f), new Vector4(4.5f, -25f, 120f, 50f), new Vector4(4.5f, 41f, 120f, 50f) };
            foreach (Vector4 b in bars)
            {
                SpriteRenderer sr = RenderUtil.SpriteObject("Letterbox", transform, ProcTex.WhitePixel, bar, RenderUtil.OrderLetterbox);
                sr.transform.position = new Vector3(b.x, b.y, 0f);
                RenderUtil.FitSprite(sr, new Vector2(b.z, b.w));
            }
            decoRoot = new GameObject("Parallax").transform;
            decoRoot.SetParent(transform, false);
        }

        public void ApplyTheme(string id)
        {
            BgTheme th = Get(id);
            Current = th;
            if (gradient.sprite != null) Destroy(gradient.sprite.texture);
            gradient.sprite = ProcTex.Gradient(th.bottom, th.top);
            RenderUtil.FitSprite(gradient, new Vector2(9.6f, 16.6f));

            foreach (Deco d in decos) Destroy(d.tr.gameObject);
            decos.Clear();
            System.Random rng = new System.Random(id.GetHashCode());

            if (th.stars)
            {
                for (int i = 0; i < 46; i++)
                {
                    Deco d = MakeDeco(rng, 1, th.accentA, true);
                    float s = 0.06f + (float)rng.NextDouble() * 0.12f;
                    d.tr.localScale = new Vector3(s, s, 1f);
                    d.parts[0].color = new Color(1f, 1f, 0.92f, d.baseAlpha);
                    d.speed = 0.01f;
                }
                SpriteRenderer moon = RenderUtil.SpriteObject("Moon", decoRoot, ProcTex.CircleSprite, new Color(1f, 0.97f, 0.85f, 0.9f), RenderUtil.OrderParallax + 2);
                moon.transform.position = new Vector3(7.2f, 14.2f, 0f);
                moon.transform.localScale = new Vector3(1.2f, 1.2f, 1f);
                SpriteRenderer halo = RenderUtil.SpriteObject("Halo", moon.transform, ProcTex.SoftCircle, new Color(1f, 0.95f, 0.8f, 0.35f), RenderUtil.OrderParallax + 1);
                halo.transform.localScale = new Vector3(3f, 3f, 1f);
                decos.Add(new Deco { tr = moon.transform, parts = new[] { moon }, speed = 0f, baseY = 14.2f, baseAlpha = 0.9f });
            }

            for (int layer = 0; layer < 3; layer++)
            {
                int n = 4 - layer;
                for (int i = 0; i < n; i++)
                {
                    Color c = (i % 2 == 0) ? th.accentA : th.accentB;
                    Deco d = MakeDeco(rng, 3, c, false);
                    float size = 1.2f + layer * 0.7f + (float)rng.NextDouble() * 0.6f;
                    d.tr.localScale = new Vector3(size, size * 0.55f, 1f);
                    d.speed = 0.04f + layer * 0.07f;
                    d.baseAlpha = (th.stars ? 0.18f : 0.32f) + layer * 0.1f;
                    for (int k = 0; k < d.parts.Length; k++)
                    {
                        d.parts[k].sortingOrder = RenderUtil.OrderParallax + layer * 3 + 3;
                        d.parts[k].transform.localPosition = new Vector3((k - 1) * 0.55f, (k == 1 ? 0.25f : 0f), 0f);
                        d.parts[k].transform.localScale = new Vector3(k == 1 ? 1.1f : 0.85f, k == 1 ? 1.1f : 0.85f, 1f);
                        Color pc = c; pc.a = d.baseAlpha; d.parts[k].color = pc;
                    }
                }
            }
        }

        Deco MakeDeco(System.Random rng, int parts, Color c, bool twinkle)
        {
            GameObject go = new GameObject("Deco");
            go.transform.SetParent(decoRoot, false);
            float x = (float)rng.NextDouble() * 10f - 0.5f;
            float y = 2f + (float)rng.NextDouble() * 14f;
            go.transform.position = new Vector3(x, y, 0f);
            Deco d = new Deco { tr = go.transform, parts = new SpriteRenderer[parts], baseY = y, phase = (float)rng.NextDouble() * 10f, twinkle = twinkle, baseAlpha = 0.4f + (float)rng.NextDouble() * 0.6f };
            for (int i = 0; i < parts; i++)
                d.parts[i] = RenderUtil.SpriteObject("Part", go.transform, ProcTex.SoftCircle, c, RenderUtil.OrderParallax);
            decos.Add(d);
            return d;
        }

        void Update()
        {
            float t = Time.time;
            float dt = Time.deltaTime;
            foreach (Deco d in decos)
            {
                Vector3 p = d.tr.position;
                p.x += d.speed * dt;
                if (p.x > 11f) p.x = -2f;
                p.y = d.baseY + Mathf.Sin(t * 0.3f + d.phase) * 0.12f;
                d.tr.position = p;
                if (d.twinkle)
                {
                    Color c = d.parts[0].color;
                    c.a = d.baseAlpha * (0.55f + 0.45f * Mathf.Sin(t * 2.2f + d.phase * 3f));
                    d.parts[0].color = c;
                }
            }
        }
    }
}
