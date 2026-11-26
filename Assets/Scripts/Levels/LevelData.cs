using System.Collections.Generic;
using UnityEngine;

namespace SandFlow.Levels
{
    public enum ShapeKind { Rect, Circle, Poly }

    /// <summary>Simple 2D shape in world units (world is 9 x 16, origin bottom-left).</summary>
    public class Shape
    {
        public ShapeKind kind;
        public Rect rect;
        public Vector2 center;
        public float radius;
        public Vector2[] points;

        public static Shape R(float x, float y, float w, float h) { return new Shape { kind = ShapeKind.Rect, rect = new Rect(x, y, w, h) }; }
        public static Shape C(float x, float y, float r) { return new Shape { kind = ShapeKind.Circle, center = new Vector2(x, y), radius = r }; }

        public static Shape P(params float[] xy)
        {
            Vector2[] pts = new Vector2[xy.Length / 2];
            for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
            return new Shape { kind = ShapeKind.Poly, points = pts };
        }

        public bool Contains(Vector2 p)
        {
            switch (kind)
            {
                case ShapeKind.Rect: return rect.Contains(p);
                case ShapeKind.Circle: return (p - center).sqrMagnitude <= radius * radius;
                default:
                {
                    bool inside = false;
                    for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
                    {
                        Vector2 a = points[i], b = points[j];
                        if (((a.y > p.y) != (b.y > p.y)) && (p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x))
                            inside = !inside;
                    }
                    return inside;
                }
            }
        }
    }

    public class EmitterDef
    {
        public float x;
        public float mouthY = 13.85f;
        public int amount;
        public int liquid;
        public float rate = 240f;
        public EmitterDef(float x, int amount, int liquid = 0) { this.x = x; this.amount = amount; this.liquid = liquid; }
    }

    public class CupDef
    {
        public const int AnyLiquid = -1;
        public const int MixLiquid = 2;
        public float x, y;
        public float width = 1.5f, height = 1.5f;
        public float target = 50f;
        public int liquid = AnyLiquid;
        public CupDef(float x, float y, float target, int liquid = AnyLiquid) { this.x = x; this.y = y; this.target = target; this.liquid = liquid; }
    }

    public enum HazardKind { Lava, Spikes, Sludge }

    public class HazardDef
    {
        public HazardKind kind;
        public Rect rect;
        public HazardDef(HazardKind kind, float x, float y, float w, float h) { this.kind = kind; rect = new Rect(x, y, w, h); }
    }

    public class BlockerDef
    {
        public Vector2 center;
        public float length = 1.8f;
        public float angle;
        public float rotSpeed;       // degrees per second
        public int arms = 1;
        public Vector2 move;         // ping-pong amplitude
        public float moveSpeed;      // cycles per second
    }

    public class LevelDef
    {
        public string name;
        public string hint;
        public readonly List<Shape> sand = new List<Shape>();
        public readonly List<Shape> rocks = new List<Shape>();
        public readonly List<Shape> carve = new List<Shape>();
        public readonly List<EmitterDef> emitters = new List<EmitterDef>();
        public readonly List<CupDef> cups = new List<CupDef>();
        public readonly List<HazardDef> hazards = new List<HazardDef>();
        public readonly List<BlockerDef> blockers = new List<BlockerDef>();
        public int par = 2600;      // expected dug cells for a tidy solution
        public bool tutorial;
        public bool demo;
    }
}
