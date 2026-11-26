using System;
using UnityEngine;
using UnityEngine.UI;
using SandFlow.Core;
using SandFlow.Rendering;

namespace SandFlow.UI
{
    /// <summary>Falling confetti rectangles over the whole screen.</summary>
    public class Confetti : MonoBehaviour
    {
        struct Piece
        {
            public RectTransform rt;
            public Vector2 vel;
            public float spin, sway, phase;
        }

        Piece[] pieces;
        float life;
        float height;

        public static void Spawn(RectTransform parent, int count)
        {
            RectTransform root = UIFactory.Stretch(UIFactory.Rect("Confetti", parent));
            root.gameObject.AddComponent<Confetti>().Build(count);
        }

        void Build(int count)
        {
            RectTransform root = (RectTransform)transform;
            height = Mathf.Max(800f, root.rect.height);
            float width = Mathf.Max(600f, root.rect.width);
            Color[] palette = { UIStyle.Pink, UIStyle.Blue, UIStyle.Green, UIStyle.Orange, UIStyle.Purple, UIStyle.Gold };
            pieces = new Piece[count];
            for (int i = 0; i < count; i++)
            {
                Image img = UIFactory.Image(root, "Bit", ProcTex.RoundedSmall, palette[i % palette.Length], false, 4f);
                float w = UnityEngine.Random.Range(18f, 34f), h = UnityEngine.Random.Range(10f, 18f);
                UIFactory.Place(img.rectTransform, new Vector2(0.5f, 1f), new Vector2(UnityEngine.Random.Range(-width * 0.5f, width * 0.5f), UnityEngine.Random.Range(20f, 500f)), new Vector2(w, h));
                pieces[i] = new Piece
                {
                    rt = img.rectTransform,
                    vel = new Vector2(UnityEngine.Random.Range(-120f, 120f), -UnityEngine.Random.Range(380f, 820f)),
                    spin = UnityEngine.Random.Range(-540f, 540f),
                    sway = UnityEngine.Random.Range(40f, 140f),
                    phase = UnityEngine.Random.Range(0f, 6.28f)
                };
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            life += dt;
            for (int i = 0; i < pieces.Length; i++)
            {
                Piece p = pieces[i];
                Vector2 pos = p.rt.anchoredPosition;
                pos += new Vector2(p.vel.x + Mathf.Sin(life * 3f + p.phase) * p.sway, p.vel.y) * dt;
                p.rt.anchoredPosition = pos;
                p.rt.Rotate(0f, 0f, p.spin * dt);
                float sx = Mathf.Abs(Mathf.Sin(life * 5f + p.phase));
                p.rt.localScale = new Vector3(0.3f + 0.7f * sx, 1f, 1f);
            }
            if (life > 4.5f) Destroy(gameObject);
        }
    }

    public static class UIFx
    {
        /// <summary>Little stars bursting out of a point (screen-space position of a RectTransform).</summary>
        public static void StarBurst(RectTransform layer, Vector3 worldPos, Color color, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Image img = UIFactory.Image(layer, "Spark", ProcTex.Star, color);
                RectTransform rt = img.rectTransform;
                rt.sizeDelta = Vector2.one * UnityEngine.Random.Range(26f, 50f);
                rt.position = worldPos;
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                Vector3 dir = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f);
                float dist = UnityEngine.Random.Range(120f, 260f) * layer.lossyScale.x;
                float spin = UnityEngine.Random.Range(-360f, 360f);
                Vector3 start = worldPos;
                Tween.Run(UnityEngine.Random.Range(0.5f, 0.8f), t =>
                {
                    float e = Tween.OutCubic(t);
                    rt.position = start + dir * dist * e;
                    rt.localRotation = Quaternion.Euler(0f, 0f, spin * t);
                    float s = 1f - t;
                    rt.localScale = new Vector3(s, s, 1f);
                }, () => UnityEngine.Object.Destroy(rt.gameObject));
            }
        }

        /// <summary>Coins flying along a curve from one screen point to another.</summary>
        public static void CoinFly(RectTransform layer, Vector3 from, Vector3 to, int count, Action<int> onArrive)
        {
            float scale = layer.lossyScale.x;
            for (int i = 0; i < count; i++)
            {
                int idx = i;
                Image img = UIFactory.Image(layer, "FlyCoin", ProcTex.Coin, Color.white);
                RectTransform rt = img.rectTransform;
                rt.sizeDelta = new Vector2(80f, 80f);
                rt.position = from;
                rt.localScale = Vector3.zero;
                Vector3 scatter = from + (Vector3)(UnityEngine.Random.insideUnitCircle * 140f * scale);
                Vector3 ctrl = Vector3.Lerp(scatter, to, 0.5f) + new Vector3(UnityEngine.Random.Range(-200f, 200f), 220f, 0f) * scale;
                Tween.Run(0.75f, t =>
                {
                    float a = Mathf.Clamp01(t / 0.25f);
                    float b = Tween.InOut(Mathf.Clamp01((t - 0.25f) / 0.75f));
                    Vector3 p0 = Vector3.Lerp(from, scatter, Tween.OutCubic(a));
                    Vector3 p = Vector3.Lerp(Vector3.Lerp(p0, ctrl, b), Vector3.Lerp(ctrl, to, b), b);
                    rt.position = p;
                    float s = Mathf.Lerp(1f, 0.7f, b) * Tween.OutBack(a);
                    rt.localScale = new Vector3(s, s, 1f);
                }, () =>
                {
                    UnityEngine.Object.Destroy(rt.gameObject);
                    if (onArrive != null) onArrive(idx);
                }, i * 0.07f);
            }
        }

        public static void Shake(RectTransform rt)
        {
            Vector2 basePos = rt.anchoredPosition;
            Tween.Kill(rt);
            Tween.Run(0.4f, t =>
            {
                float off = Mathf.Sin(t * Mathf.PI * 8f) * 22f * (1f - t);
                rt.anchoredPosition = basePos + new Vector2(off, 0f);
            }, () => rt.anchoredPosition = basePos, 0f, rt);
        }

        public static void Pop(RectTransform rt, float amount = 0.15f)
        {
            Tween.Run(0.3f, t =>
            {
                float k = 1f + Mathf.Sin(t * Mathf.PI) * amount;
                rt.localScale = new Vector3(k, k, 1f);
            });
        }
    }
}
