using System.Collections.Generic;
using UnityEngine;

namespace SandFlow.Rendering
{
    /// <summary>All textures and sprites of the game, painted procedurally with signed distance functions.</summary>
    public static class ProcTex
    {
        public delegate Color PixelFn(float x, float y);

        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        // ---------- SDF helpers (pixel units) ----------
        public static float Cov(float d) { return Mathf.Clamp01(0.5f - d); }
        public static float Circle(Vector2 p, Vector2 c, float r) { return (p - c).magnitude - r; }

        public static float Box(Vector2 p, Vector2 c, Vector2 half, float r)
        {
            Vector2 q = p - c;
            Vector2 d = new Vector2(Mathf.Abs(q.x), Mathf.Abs(q.y)) - half + new Vector2(r, r);
            return Vector2.Max(d, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - r;
        }

        public static float Seg(Vector2 p, Vector2 a, Vector2 b, float r)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-6f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude - r;
        }

        public static float Poly(Vector2 p, Vector2[] v)
        {
            float d = Vector2.Dot(p - v[0], p - v[0]);
            float s = 1f;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
            {
                Vector2 e = v[j] - v[i];
                Vector2 w = p - v[i];
                Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Mathf.Max(1e-6f, Vector2.Dot(e, e)));
                d = Mathf.Min(d, Vector2.Dot(b, b));
                bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
            }
            return s * Mathf.Sqrt(d);
        }

        public static float SMin(float a, float b, float k)
        {
            float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
            return Mathf.Lerp(b, a, h) - k * h * (1f - h);
        }

        static Vector2 Rot(Vector2 p, float deg)
        {
            float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(p.x * c - p.y * s, p.x * s + p.y * c);
        }

        // ---------- texture creation ----------
        public static Texture2D NewTex(int w, int h)
        {
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            return t;
        }

        public static Texture2D Paint(int w, int h, PixelFn fn)
        {
            Texture2D t = NewTex(w, h);
            Color32[] px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = fn(x + 0.5f, y + 0.5f);
            t.SetPixels32(px);
            t.Apply(false, false);
            return t;
        }

        public static Sprite MakeSprite(Texture2D t, float ppu, Vector4 border)
        {
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect, border);
        }

        static Sprite Cached(string key, System.Func<Sprite> make)
        {
            Sprite s;
            if (cache.TryGetValue(key, out s) && s != null) return s;
            s = make();
            cache[key] = s;
            return s;
        }

        static Color White(float a) { return new Color(1f, 1f, 1f, a); }

        // ---------- basic shapes ----------
        public static Sprite Rounded
        {
            get
            {
                return Cached("rounded", () =>
                {
                    Texture2D t = Paint(128, 128, (x, y) => White(Cov(Box(new Vector2(x, y), new Vector2(64, 64), new Vector2(62, 62), 50))));
                    return MakeSprite(t, 100, new Vector4(56, 56, 56, 56));
                });
            }
        }

        public static Sprite RoundedSmall
        {
            get
            {
                return Cached("roundedSmall", () =>
                {
                    Texture2D t = Paint(64, 64, (x, y) => White(Cov(Box(new Vector2(x, y), new Vector2(32, 32), new Vector2(31, 31), 14))));
                    return MakeSprite(t, 100, new Vector4(16, 16, 16, 16));
                });
            }
        }

        /// <summary>Same texture as RoundedSmall but with a high pixels-per-unit, for thin world-space bars.</summary>
        public static Sprite WorldPill
        {
            get { return Cached("worldPill", () => MakeSprite(RoundedSmall.texture, 150, new Vector4(16, 16, 16, 16))); }
        }

        public static Sprite WhitePixel
        {
            get { return Cached("white", () => MakeSprite(Paint(4, 4, (x, y) => Color.white), 4, Vector4.zero)); }
        }

        public static Sprite CircleSprite
        {
            get { return Cached("circle", () => MakeSprite(Paint(256, 256, (x, y) => White(Cov(Circle(new Vector2(x, y), new Vector2(128, 128), 126)))), 256, Vector4.zero)); }
        }

        public static Sprite SoftCircle
        {
            get
            {
                return Cached("soft", () => MakeSprite(Paint(128, 128, (x, y) =>
                {
                    float r = Mathf.Clamp01(new Vector2(x - 64, y - 64).magnitude / 63f);
                    float a = 1f - r;
                    return White(a * a * (3f - 2f * a));
                }), 128, Vector4.zero));
            }
        }

        public static Sprite Ring
        {
            get { return Cached("ring", () => MakeSprite(Paint(128, 128, (x, y) => White(Cov(Mathf.Abs(Circle(new Vector2(x, y), new Vector2(64, 64), 56)) - 5f))), 128, Vector4.zero)); }
        }

        public static Sprite Star
        {
            get
            {
                return Cached("star", () =>
                {
                    Vector2 c = new Vector2(128, 124);
                    Vector2[] pts = new Vector2[10];
                    for (int i = 0; i < 10; i++)
                    {
                        float a = (90f + i * 36f) * Mathf.Deg2Rad;
                        float r = (i % 2 == 0) ? 108f : 46f;
                        pts[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    }
                    Texture2D t = Paint(256, 256, (x, y) =>
                    {
                        float d = Poly(new Vector2(x, y), pts) - 10f;
                        float shade = Mathf.Lerp(0.82f, 1f, y / 256f);
                        if (d > -12f) shade *= 0.78f;
                        return new Color(shade, shade, shade, Cov(d));
                    });
                    return MakeSprite(t, 256, Vector4.zero);
                });
            }
        }

        public static Sprite Coin
        {
            get
            {
                return Cached("coin", () =>
                {
                    Vector2 c = new Vector2(64, 64);
                    Texture2D t = Paint(128, 128, (x, y) =>
                    {
                        Vector2 p = new Vector2(x, y);
                        float d = Circle(p, c, 60);
                        Color rim = new Color(0.86f, 0.52f, 0.10f);
                        Color face = new Color(1f, 0.80f, 0.22f);
                        Color col = d > -9f ? rim : face;
                        float ring = Mathf.Abs(Circle(p, c, 38)) - 3f;
                        if (ring < 0) col = Color.Lerp(col, new Color(0.95f, 0.62f, 0.12f), Cov(ring));
                        float star = Seg(p, c + new Vector2(0, -18), c + new Vector2(0, 18), 7f);
                        if (star < 0.5f) col = Color.Lerp(col, new Color(1f, 0.93f, 0.55f), Cov(star));
                        float hl = Circle(p, c + new Vector2(-18, 22), 16);
                        col = Color.Lerp(col, Color.white, Cov(hl) * 0.35f);
                        col.a = Cov(d);
                        return col;
                    });
                    return MakeSprite(t, 128, Vector4.zero);
                });
            }
        }

        public static Sprite Blob
        {
            get
            {
                return Cached("blob", () => MakeSprite(Paint(128, 128, (x, y) =>
                {
                    Vector2 p = new Vector2(x, y);
                    float d = SMin(Circle(p, new Vector2(64, 58), 46), Circle(p, new Vector2(64, 96), 14), 22f);
                    float shade = Mathf.Lerp(0.62f, 1f, Mathf.Clamp01((y - 10f) / 100f + (128f - x) / 400f));
                    if (d > -6f) shade *= 0.85f;
                    return new Color(shade, shade, shade, Cov(d));
                }), 128, Vector4.zero));
            }
        }

        public static Sprite BlobShine
        {
            get
            {
                return Cached("blobShine", () => MakeSprite(Paint(128, 128, (x, y) =>
                {
                    Vector2 p = new Vector2(x, y);
                    float a = Cov(Circle(p, new Vector2(46, 76), 11)) * 0.9f + Cov(Circle(p, new Vector2(38, 56), 5)) * 0.7f;
                    return White(Mathf.Clamp01(a));
                }), 128, Vector4.zero));
            }
        }

        public static Sprite RainbowBlob
        {
            get
            {
                return Cached("rainbowBlob", () => MakeSprite(Paint(128, 128, (x, y) =>
                {
                    Vector2 p = new Vector2(x, y);
                    float d = SMin(Circle(p, new Vector2(64, 58), 46), Circle(p, new Vector2(64, 96), 14), 22f);
                    Color c = Color.HSVToRGB(Mathf.Repeat((x + y) / 200f, 1f), 0.6f, 1f);
                    c.a = Cov(d);
                    return c;
                }), 128, Vector4.zero));
            }
        }

        // ---------- icons (white, tintable) ----------
        public static Sprite Icon(string name)
        {
            return Cached("icon_" + name, () =>
            {
                Vector2 c = new Vector2(64, 64);
                Texture2D t = Paint(128, 128, (x, y) =>
                {
                    Vector2 p = new Vector2(x, y);
                    return White(Cov(IconSdf(name, p, c)));
                });
                return MakeSprite(t, 128, Vector4.zero);
            });
        }

        static float IconSdf(string name, Vector2 p, Vector2 c)
        {
            switch (name)
            {
                case "gear":
                {
                    float d = Circle(p, c, 36);
                    for (int k = 0; k < 8; k++)
                    {
                        Vector2 q = Rot(p - c, -k * 45f);
                        d = Mathf.Min(d, Box(q, new Vector2(0, 42), new Vector2(10, 12), 3));
                    }
                    return Mathf.Max(d, -Circle(p, c, 15));
                }
                case "cart":
                {
                    float d = Poly(p, new[] { new Vector2(34, 90), new Vector2(112, 90), new Vector2(100, 52), new Vector2(42, 52) }) - 3f;
                    d = Mathf.Min(d, Seg(p, new Vector2(10, 102), new Vector2(26, 102), 6));
                    d = Mathf.Min(d, Seg(p, new Vector2(26, 102), new Vector2(42, 46), 6));
                    d = Mathf.Min(d, Seg(p, new Vector2(42, 46), new Vector2(102, 46), 5));
                    d = Mathf.Min(d, Circle(p, new Vector2(50, 26), 10));
                    d = Mathf.Min(d, Circle(p, new Vector2(94, 26), 10));
                    return d;
                }
                case "lock":
                {
                    float body = Box(p, new Vector2(64, 48), new Vector2(38, 30), 9);
                    float shackle = Mathf.Abs(Circle(p, new Vector2(64, 80), 24)) - 7f;
                    shackle = Mathf.Max(shackle, 66f - p.y);
                    float d = Mathf.Min(body, shackle);
                    float hole = Mathf.Min(Circle(p, new Vector2(64, 54), 8), Box(p, new Vector2(64, 42), new Vector2(3.5f, 10), 2));
                    return Mathf.Max(d, -hole);
                }
                case "play":
                    return Poly(p, new[] { new Vector2(48, 34), new Vector2(48, 94), new Vector2(98, 64) }) - 8f;
                case "pause":
                    return Mathf.Min(Box(p, new Vector2(46, 64), new Vector2(12, 36), 6), Box(p, new Vector2(82, 64), new Vector2(12, 36), 6));
                case "restart":
                {
                    float d = 1e5f;
                    Vector2 prev = Vector2.zero;
                    for (int i = 0; i <= 24; i++)
                    {
                        float a = (120f + i * (290f / 24f)) * Mathf.Deg2Rad;
                        Vector2 q = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 34f;
                        if (i > 0) d = Mathf.Min(d, Seg(p, prev, q, 8f));
                        prev = q;
                    }
                    float ea = 120f * Mathf.Deg2Rad;
                    Vector2 e = c + new Vector2(Mathf.Cos(ea), Mathf.Sin(ea)) * 34f;
                    Vector2 tan = new Vector2(Mathf.Sin(ea), -Mathf.Cos(ea));
                    Vector2 nrm = new Vector2(Mathf.Cos(ea), Mathf.Sin(ea));
                    float head = Poly(p, new[] { e + nrm * 20f, e - nrm * 20f, e - tan * 24f }) - 2f;
                    return Mathf.Min(d, head);
                }
                case "home":
                {
                    float roof = Poly(p, new[] { new Vector2(18, 64), new Vector2(64, 108), new Vector2(110, 64) }) - 4f;
                    float body = Box(p, new Vector2(64, 42), new Vector2(32, 28), 6);
                    float door = Box(p, new Vector2(64, 30), new Vector2(10, 17), 4);
                    return Mathf.Max(Mathf.Min(roof, body), -door);
                }
                case "check":
                    return Mathf.Min(Seg(p, new Vector2(30, 66), new Vector2(54, 42), 11), Seg(p, new Vector2(54, 42), new Vector2(98, 90), 11));
                case "close":
                    return Mathf.Min(Seg(p, new Vector2(36, 36), new Vector2(92, 92), 11), Seg(p, new Vector2(36, 92), new Vector2(92, 36), 11));
                case "drop":
                    return SMin(Circle(p, new Vector2(64, 50), 32), Poly(p, new[] { new Vector2(64, 116), new Vector2(36, 62), new Vector2(92, 62) }), 8f);
                case "back":
                {
                    float d = Seg(p, new Vector2(38, 64), new Vector2(96, 64), 10);
                    d = Mathf.Min(d, Seg(p, new Vector2(38, 64), new Vector2(66, 92), 10));
                    return Mathf.Min(d, Seg(p, new Vector2(38, 64), new Vector2(66, 36), 10));
                }
                case "brush":
                    return Mathf.Min(Circle(p, new Vector2(64, 46), 28), Seg(p, new Vector2(64, 70), new Vector2(64, 112), 9));
                case "finger":
                {
                    float d = Seg(p, new Vector2(64, 50), new Vector2(64, 108), 14);
                    d = Mathf.Min(d, Box(p, new Vector2(70, 36), new Vector2(28, 26), 12));
                    return Mathf.Min(d, Mathf.Abs(Circle(p, new Vector2(64, 108), 22)) - 4f);
                }
                case "picture":
                {
                    float frame = Mathf.Abs(Box(p, c, new Vector2(48, 38), 8)) - 6f;
                    float mount = Poly(p, new[] { new Vector2(24, 34), new Vector2(54, 74), new Vector2(76, 50), new Vector2(90, 62), new Vector2(104, 34) });
                    return Mathf.Min(frame, Mathf.Min(mount, Circle(p, new Vector2(88, 84), 9)));
                }
                default:
                    return Circle(p, c, 40);
            }
        }

        /// <summary>Pointing hand for the tutorial (pre-colored, not tinted).</summary>
        public static Sprite Hand
        {
            get
            {
                return Cached("hand", () => MakeSprite(Paint(128, 160, (x, y) =>
                {
                    Vector2 p = new Vector2(x, y);
                    float d = Seg(p, new Vector2(60, 70), new Vector2(60, 140), 14);
                    d = SMin(d, Box(p, new Vector2(70, 50), new Vector2(34, 34), 16), 8f);
                    d = SMin(d, Seg(p, new Vector2(38, 62), new Vector2(22, 88), 10), 6f);
                    float fill = Cov(d + 6f);
                    float all = Cov(d);
                    Color skin = new Color(1f, 0.92f, 0.84f);
                    Color line = new Color(0.25f, 0.22f, 0.35f);
                    Color col = Color.Lerp(line, skin, fill);
                    col.a = all;
                    return col;
                }), 128, Vector4.zero));
            }
        }

        // ---------- world props ----------
        public static Sprite CupBack
        {
            get
            {
                return Cached("cupBack", () => MakeSprite(Paint(128, 160, (x, y) =>
                {
                    float d = Box(new Vector2(x, y), new Vector2(64, 92), new Vector2(60, 90), 20);
                    if (d > 0.5f) return White(0);
                    float e = Mathf.Abs(x - 64f) / 60f;
                    float a = 0.14f + 0.18f * Mathf.Pow(e, 4f);
                    Color col = new Color(0.86f, 0.95f, 1f, a);
                    if (d > -6f) col = new Color(0.92f, 0.98f, 1f, 0.6f);
                    col.a *= Cov(d);
                    return col;
                }), 128, Vector4.zero));
            }
        }

        public static Sprite CupFront
        {
            get
            {
                return Cached("cupFront", () => MakeSprite(Paint(128, 160, (x, y) =>
                {
                    float d = Box(new Vector2(x, y), new Vector2(64, 92), new Vector2(60, 90), 20);
                    if (d > 0.5f) return White(0);
                    float a = 0f;
                    float fade = Mathf.Clamp01((y - 14f) / 30f) * Mathf.Clamp01((156f - y) / 10f);
                    if (x > 14 && x < 24) a = Mathf.Max(a, 0.5f * fade);
                    if (x > 29 && x < 33) a = Mathf.Max(a, 0.28f * fade);
                    if (x > 102 && x < 108) a = Mathf.Max(a, 0.22f * fade);
                    if (y > 152) a = Mathf.Max(a, 0.75f);
                    if (y < 12) a = Mathf.Max(a, 0.38f);
                    if (d > -5f) a = Mathf.Max(a, 0.7f);
                    return White(a * Cov(d));
                }), 128, Vector4.zero));
            }
        }

        public static Sprite Metal
        {
            get
            {
                return Cached("metal", () => MakeSprite(Paint(64, 64, (x, y) =>
                {
                    float d = Box(new Vector2(x, y), new Vector2(32, 32), new Vector2(31, 31), 12);
                    float t = x / 64f;
                    float v = 0.55f + 0.45f * Mathf.Exp(-Mathf.Pow((t - 0.32f) / 0.14f, 2f)) + 0.12f * Mathf.Exp(-Mathf.Pow((t - 0.78f) / 0.08f, 2f));
                    v *= Mathf.Lerp(0.8f, 1f, Mathf.Clamp01(1f - Mathf.Abs(t - 0.4f)));
                    Color col = new Color(0.62f * v + 0.1f, 0.68f * v + 0.1f, 0.78f * v + 0.12f, 1f);
                    if (d > -3f) col *= 0.7f;
                    col.a = Cov(d);
                    return col;
                }), 100, new Vector4(16, 16, 16, 16)));
            }
        }

        public static Sprite Valve
        {
            get
            {
                return Cached("valve", () => MakeSprite(Paint(128, 128, (x, y) =>
                {
                    Vector2 p = new Vector2(x, y), c = new Vector2(64, 64);
                    float d = Mathf.Abs(Circle(p, c, 50)) - 9f;
                    d = Mathf.Min(d, Seg(p, c + new Vector2(-48, 0), c + new Vector2(48, 0), 6));
                    d = Mathf.Min(d, Seg(p, c + new Vector2(0, -48), c + new Vector2(0, 48), 6));
                    d = Mathf.Min(d, Circle(p, c, 14));
                    float shade = Mathf.Lerp(0.75f, 1f, y / 128f);
                    return new Color(shade, shade, shade, Cov(d));
                }), 128, Vector4.zero));
            }
        }

        public static Sprite Spike
        {
            get
            {
                return Cached("spike", () => MakeSprite(Paint(64, 64, (x, y) =>
                {
                    float d = Poly(new Vector2(x, y), new[] { new Vector2(6, 2), new Vector2(58, 2), new Vector2(32, 60) }) - 1f;
                    float shade = x < 32 ? 0.95f : 0.7f;
                    if (d > -4f) shade = 0.45f;
                    return new Color(shade, shade * 1.02f, shade * 1.08f, Cov(d));
                }), 64, Vector4.zero));
            }
        }

        public static Sprite Vignette
        {
            get
            {
                return Cached("vignette", () => MakeSprite(Paint(128, 128, (x, y) =>
                {
                    float r = new Vector2((x - 64f) / 64f, (y - 64f) / 64f).magnitude;
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 1.45f, r)) * 0.5f;
                    return new Color(0.1f, 0.05f, 0.15f, a);
                }), 128, Vector4.zero));
            }
        }

        public static Sprite Gradient(Color bottom, Color top)
        {
            Texture2D t = Paint(4, 256, (x, y) =>
            {
                float k = y / 256f;
                return Color.Lerp(bottom, top, k * k * (3f - 2f * k));
            });
            return MakeSprite(t, 100, Vector4.zero);
        }
    }
}
