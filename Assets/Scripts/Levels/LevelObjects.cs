using System.Collections.Generic;
using UnityEngine;
using SandFlow.Fluid;
using SandFlow.Rendering;

namespace SandFlow.Levels
{
    /// <summary>Glass cup: visuals, wall colliders and per-frame particle counting.</summary>
    public class CupRuntime : MonoBehaviour
    {
        public const float WallR = 0.045f;
        public CupDef def;
        public Rect interior;
        public int capacity;
        public int count0, count1, dirtyCount, valid;
        public float fill;
        public bool celebrated;
        int lastDecile;
        SpriteRenderer[] reqDots = new SpriteRenderer[0];

        public void Build(CupDef d, Color col0, Color col1)
        {
            def = d;
            float w = d.width, h = d.height;
            interior = new Rect(d.x - w * 0.5f, d.y - 0.05f, w, h + 0.05f);
            capacity = Mathf.Max(20, Mathf.RoundToInt(w * h * FluidSim.ParticlesPerArea * 0.92f));
            transform.position = Vector3.zero;

            Vector2 size = new Vector2(w + WallR * 4f + 0.05f, h + WallR * 2f + 0.12f);
            Vector3 center = new Vector3(d.x, d.y - WallR * 2f + size.y * 0.5f, 0f);

            SpriteRenderer shadow = RenderUtil.SpriteObject("CupShadow", transform, ProcTex.SoftCircle, new Color(0.1f, 0.05f, 0.1f, 0.3f), RenderUtil.OrderCupBack - 1);
            shadow.transform.position = new Vector3(d.x + 0.08f, d.y - 0.08f, 0f);
            shadow.transform.localScale = new Vector3(w * 1.5f, 0.35f, 1f);

            SpriteRenderer back = RenderUtil.SpriteObject("CupBack", transform, ProcTex.CupBack, Color.white, RenderUtil.OrderCupBack);
            back.transform.position = center;
            RenderUtil.FitSprite(back, size);

            SpriteRenderer front = RenderUtil.SpriteObject("CupFront", transform, ProcTex.CupFront, Color.white, RenderUtil.OrderCupFront);
            front.transform.position = center;
            RenderUtil.FitSprite(front, size);

            SpriteRenderer line = RenderUtil.SlicedObject("TargetLine", transform, ProcTex.WorldPill, new Color(1f, 1f, 1f, 0.75f), RenderUtil.OrderCupFront + 1, new Vector2(w * 0.86f, 0.05f));
            line.transform.position = new Vector3(d.x, d.y + h * Mathf.Clamp01(d.target / 100f), 0f);
            SpriteRenderer lineShadow = RenderUtil.SlicedObject("TargetLineShadow", transform, ProcTex.WorldPill, new Color(0.1f, 0.1f, 0.2f, 0.35f), RenderUtil.OrderCupFront, new Vector2(w * 0.86f, 0.05f));
            lineShadow.transform.position = line.transform.position + new Vector3(0.02f, -0.03f, 0f);

            if (d.liquid != CupDef.AnyLiquid)
            {
                bool mix = d.liquid == CupDef.MixLiquid;
                reqDots = new SpriteRenderer[mix ? 2 : 1];
                for (int i = 0; i < reqDots.Length; i++)
                {
                    SpriteRenderer dot = RenderUtil.SpriteObject("ReqDot", transform, ProcTex.Blob, Color.white, RenderUtil.OrderCupFront + 2);
                    float off = mix ? (i == 0 ? -0.2f : 0.2f) : 0f;
                    dot.transform.position = new Vector3(d.x + off, d.y - 0.42f, 0f);
                    dot.transform.localScale = new Vector3(0.36f, 0.36f, 1f);
                    reqDots[i] = dot;
                    SpriteRenderer shine = RenderUtil.SpriteObject("Shine", dot.transform, ProcTex.BlobShine, Color.white, RenderUtil.OrderCupFront + 3);
                    shine.transform.localPosition = Vector3.zero;
                }
            }
            SetColors(col0, col1);
        }

        public void SetColors(Color col0, Color col1)
        {
            if (reqDots.Length == 0) return;
            if (def.liquid == CupDef.MixLiquid)
            {
                reqDots[0].color = col0;
                reqDots[1].color = col1;
            }
            else reqDots[0].color = def.liquid == 1 ? col1 : col0;
        }

        public void AddCapsules(List<Capsule> list)
        {
            float l = def.x - def.width * 0.5f - WallR, r = def.x + def.width * 0.5f + WallR;
            float b = def.y - WallR, t = def.y + def.height;
            list.Add(new Capsule(new Vector2(l, b), new Vector2(l, t), WallR));
            list.Add(new Capsule(new Vector2(r, b), new Vector2(r, t), WallR));
            list.Add(new Capsule(new Vector2(l, b), new Vector2(r, b), WallR));
        }

        public void BeginCount() { count0 = count1 = dirtyCount = 0; }

        public void Add(int liquid, bool dirty)
        {
            if (dirty) { dirtyCount++; return; }
            if (liquid == 1) count1++; else count0++;
        }

        /// <summary>Finishes counting; returns true when the fill crossed a new 10% step.</summary>
        public bool EndCount()
        {
            if (def.liquid == CupDef.AnyLiquid || def.liquid == CupDef.MixLiquid) valid = count0 + count1;
            else valid = def.liquid == 1 ? count1 : count0;
            fill = Mathf.Min(100f, valid * 100f / capacity);
            int dec = Mathf.FloorToInt(fill / 10f);
            bool crossed = dec > lastDecile;
            if (dec > lastDecile) lastDecile = dec;
            return crossed;
        }

        public bool MixOk
        {
            get
            {
                if (def.liquid != CupDef.MixLiquid) return true;
                int total = count0 + count1;
                return total > 0 && Mathf.Min(count0, count1) >= total * 0.25f;
            }
        }

        public bool Reached { get { return fill >= def.target && MixOk; } }
        public Vector3 TopWorld { get { return new Vector3(def.x, def.y + def.height + 0.35f, 0f); } }
    }

    /// <summary>Pipe with a tank and valve at the top of the level; emits particles once opened.</summary>
    public class PipeEmitter : MonoBehaviour
    {
        public EmitterDef def;
        public int remaining;
        public bool open;
        bool infinite;
        float acc;
        int seq;
        SpriteRenderer fill;
        Transform valve;
        float valveSpin;
        const float TankY = 14.62f, TankW = 1.3f, TankH = 0.82f;
        const float WinW = 1.04f, WinH = 0.52f;

        public bool Infinite { get { return infinite; } }
        public bool Empty { get { return !infinite && remaining <= 0; } }
        public float Fraction { get { return infinite ? 1f : remaining / (float)Mathf.Max(1, def.amount); } }

        public void Build(EmitterDef d, Color color, bool isInfinite)
        {
            def = d;
            infinite = isInfinite;
            remaining = d.amount;
            float x = d.x;
            int o = RenderUtil.OrderPipe;

            SpriteRenderer pipeShadow = RenderUtil.SlicedObject("PipeShadow", transform, ProcTex.WorldPill, new Color(0.1f, 0.05f, 0.15f, 0.25f), o - 1, new Vector2(TankW + 0.1f, TankH + 0.1f));
            pipeShadow.transform.position = new Vector3(x + 0.08f, TankY - 0.1f, 0f);
            SpriteRenderer pipe = RenderUtil.SlicedObject("Pipe", transform, ProcTex.Metal, Color.white, o, new Vector2(0.5f, 0.6f));
            pipe.transform.position = new Vector3(x, d.mouthY + 0.28f, 0f);
            SpriteRenderer mouth = RenderUtil.SlicedObject("Mouth", transform, ProcTex.Metal, new Color(0.9f, 0.92f, 1f), o + 1, new Vector2(0.7f, 0.18f));
            mouth.transform.position = new Vector3(x, d.mouthY + 0.05f, 0f);
            SpriteRenderer tank = RenderUtil.SlicedObject("Tank", transform, ProcTex.Metal, Color.white, o + 1, new Vector2(TankW, TankH));
            tank.transform.position = new Vector3(x, TankY, 0f);
            SpriteRenderer win = RenderUtil.SlicedObject("Window", transform, ProcTex.WorldPill, new Color(0.12f, 0.16f, 0.28f, 0.85f), o + 2, new Vector2(WinW, WinH));
            win.transform.position = new Vector3(x, TankY, 0f);
            fill = RenderUtil.SlicedObject("Fill", transform, ProcTex.WorldPill, color, o + 3, new Vector2(WinW - 0.08f, WinH - 0.08f));
            SpriteRenderer shine = RenderUtil.SlicedObject("Shine", transform, ProcTex.WorldPill, new Color(1f, 1f, 1f, 0.35f), o + 4, new Vector2(0.08f, WinH - 0.16f));
            shine.transform.position = new Vector3(x - WinW * 0.5f + 0.12f, TankY + 0.02f, 0f);

            SpriteRenderer v = RenderUtil.SpriteObject("Valve", transform, ProcTex.Valve, new Color(1f, 0.42f, 0.42f), o + 5);
            v.transform.position = new Vector3(x + 0.48f, d.mouthY + 0.32f, 0f);
            v.transform.localScale = new Vector3(0.42f, 0.42f, 1f);
            valve = v.transform;
            UpdateFill();
        }

        public void SetColor(Color c) { if (fill != null) fill.color = c; }

        public void Open() { open = true; valveSpin = 720f; }

        void UpdateFill()
        {
            float f = Mathf.Clamp01(Fraction);
            float hMax = WinH - 0.08f;
            float h = Mathf.Max(0.0f, hMax * f);
            fill.enabled = h > 0.02f;
            fill.size = new Vector2(WinW - 0.08f, Mathf.Max(0.06f, h));
            fill.transform.position = new Vector3(def.x, TankY - hMax * 0.5f + h * 0.5f, 0f);
        }

        public void Tick(float dt, FluidSim sim, int maxAlive)
        {
            if (valveSpin > 0f)
            {
                float s = Mathf.Min(valveSpin, 900f * dt);
                valveSpin -= s;
                valve.Rotate(0f, 0f, -s);
            }
            if (!open || Empty) return;
            acc += def.rate * dt;
            while (acc >= 1f && (infinite || remaining > 0))
            {
                acc -= 1f;
                if (sim.Count >= maxAlive) { acc = 0f; break; }
                seq++;
                float jitter = Mathf.Repeat(seq * 0.618034f, 1f) - 0.5f;
                float x = def.x + jitter * 0.5f;
                float y = def.mouthY - 0.08f - UnityEngine.Random.value * 0.05f;
                if (sim.Spawn(x, y, UnityEngine.Random.Range(-0.15f, 0.15f), -3.5f, def.liquid) && !infinite) remaining--;
            }
            UpdateFill();
        }
    }

    /// <summary>Moving or rotating bar(s) that the liquid collides with.</summary>
    public class BlockerRuntime : MonoBehaviour
    {
        public const float Thickness = 0.22f;
        BlockerDef def;
        float angle, time;
        Vector2 pos;
        Transform pivot;

        public void Build(BlockerDef d)
        {
            def = d;
            angle = d.angle;
            pos = d.center;
            pivot = new GameObject("Pivot").transform;
            pivot.SetParent(transform, false);
            for (int k = 0; k < Mathf.Max(1, d.arms); k++)
            {
                float a = k * 180f / Mathf.Max(1, d.arms);
                SpriteRenderer sh = RenderUtil.SlicedObject("ArmShadow", pivot, ProcTex.WorldPill, new Color(0.1f, 0.05f, 0.1f, 0.3f), RenderUtil.OrderBlocker - 1, new Vector2(d.length + 0.04f, Thickness + 0.04f));
                sh.transform.localRotation = Quaternion.Euler(0f, 0f, a);
                sh.transform.localPosition = new Vector3(0.05f, -0.06f, 0f);
                SpriteRenderer arm = RenderUtil.SlicedObject("Arm", pivot, ProcTex.WorldPill, new Color(1f, 0.58f, 0.48f), RenderUtil.OrderBlocker, new Vector2(d.length, Thickness));
                arm.transform.localRotation = Quaternion.Euler(0f, 0f, a);
                SpriteRenderer hl = RenderUtil.SlicedObject("ArmHighlight", arm.transform, ProcTex.WorldPill, new Color(1f, 1f, 1f, 0.35f), RenderUtil.OrderBlocker + 1, new Vector2(d.length - 0.12f, 0.05f));
                hl.transform.localPosition = new Vector3(0f, 0.045f, 0f);
            }
            SpriteRenderer hub = RenderUtil.SpriteObject("Hub", pivot, ProcTex.CircleSprite, new Color(0.45f, 0.42f, 0.6f), RenderUtil.OrderBlocker + 2);
            hub.transform.localScale = new Vector3(0.24f, 0.24f, 1f);
            Apply();
        }

        public void Tick(float dt)
        {
            time += dt;
            angle += def.rotSpeed * dt;
            pos = def.center + def.move * Mathf.Sin(time * def.moveSpeed * Mathf.PI * 2f);
            Apply();
        }

        void Apply()
        {
            pivot.position = new Vector3(pos.x, pos.y, 0f);
            pivot.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        public void AddCapsules(List<Capsule> list)
        {
            int arms = Mathf.Max(1, def.arms);
            for (int k = 0; k < arms; k++)
            {
                float a = (angle + k * 180f / arms) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (def.length * 0.5f - Thickness * 0.5f);
                list.Add(new Capsule(pos - dir, pos + dir, Thickness * 0.5f));
            }
        }

        public static Shape CarveShape(BlockerDef d)
        {
            if (d.rotSpeed != 0f || d.arms > 1)
                return Shape.C(d.center.x, d.center.y, d.length * 0.5f + 0.3f);
            float hx = Mathf.Abs(d.move.x) + d.length * 0.5f + 0.3f;
            float hy = Mathf.Abs(d.move.y) + 0.45f;
            return Shape.R(d.center.x - hx, d.center.y - hy, hx * 2f, hy * 2f);
        }
    }

    /// <summary>Visuals for lava pits, spikes and sludge zones (logic lives in LevelController).</summary>
    public class HazardView : MonoBehaviour
    {
        public HazardDef def;
        SpriteRenderer body, glow;
        float t;
        FxSystem fx;

        public void Build(HazardDef d, FxSystem fxSystem)
        {
            def = d;
            fx = fxSystem;
            Rect r = d.rect;
            Vector3 c = new Vector3(r.center.x, r.center.y, 0f);
            int o = RenderUtil.OrderHazard;
            switch (d.kind)
            {
                case HazardKind.Lava:
                    glow = RenderUtil.SpriteObject("Glow", transform, ProcTex.SoftCircle, new Color(1f, 0.45f, 0.1f, 0.45f), o - 1);
                    glow.transform.position = c;
                    glow.transform.localScale = new Vector3(r.width * 1.5f, r.height * 3.2f, 1f);
                    body = RenderUtil.SlicedObject("Lava", transform, ProcTex.WorldPill, new Color(1f, 0.38f, 0.12f), o, r.size);
                    body.transform.position = c;
                    SpriteRenderer top = RenderUtil.SlicedObject("LavaTop", transform, ProcTex.WorldPill, new Color(1f, 0.85f, 0.3f, 0.9f), o + 1, new Vector2(r.width - 0.1f, 0.09f));
                    top.transform.position = new Vector3(c.x, r.yMax - 0.08f, 0f);
                    break;
                case HazardKind.Spikes:
                {
                    SpriteRenderer bed = RenderUtil.SlicedObject("SpikeBed", transform, ProcTex.WorldPill, new Color(0.35f, 0.33f, 0.45f), o, new Vector2(r.width, 0.12f));
                    bed.transform.position = new Vector3(c.x, r.yMin + 0.06f, 0f);
                    int n = Mathf.Max(2, Mathf.RoundToInt(r.width / 0.28f));
                    float sw = r.width / n;
                    for (int i = 0; i < n; i++)
                    {
                        SpriteRenderer s = RenderUtil.SpriteObject("Spike", transform, ProcTex.Spike, Color.white, o + 1);
                        s.transform.position = new Vector3(r.xMin + sw * (i + 0.5f), r.yMin + r.height * 0.5f + 0.04f, 0f);
                        s.transform.localScale = new Vector3(sw * 1.05f, r.height, 1f);
                    }
                    break;
                }
                default:
                    glow = RenderUtil.SpriteObject("Murk", transform, ProcTex.SoftCircle, new Color(0.35f, 0.42f, 0.18f, 0.45f), o - 1);
                    glow.transform.position = c;
                    glow.transform.localScale = new Vector3(r.width * 1.4f, r.height * 2.4f, 1f);
                    body = RenderUtil.SlicedObject("Sludge", transform, ProcTex.WorldPill, new Color(0.42f, 0.46f, 0.20f, 0.78f), o, r.size);
                    body.transform.position = c;
                    break;
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            t += dt;
            Rect r = def.rect;
            if (def.kind == HazardKind.Lava)
            {
                float p = 0.5f + 0.5f * Mathf.Sin(t * 2.4f);
                body.color = Color.Lerp(new Color(1f, 0.32f, 0.1f), new Color(1f, 0.52f, 0.15f), p);
                glow.color = new Color(1f, 0.45f, 0.1f, 0.3f + 0.2f * p);
                if (fx != null && UnityEngine.Random.value < dt * 6f)
                    fx.Emit(new Vector2(UnityEngine.Random.Range(r.xMin + 0.1f, r.xMax - 0.1f), r.yMax - 0.05f), new Vector2(0f, 0.5f), 0.6f, 0.14f, new Color(1f, 0.8f, 0.3f, 0.9f), -0.4f, 1f, 0.1f);
            }
            else if (def.kind == HazardKind.Sludge)
            {
                if (fx != null && UnityEngine.Random.value < dt * 4f)
                    fx.Emit(new Vector2(UnityEngine.Random.Range(r.xMin + 0.1f, r.xMax - 0.1f), UnityEngine.Random.Range(r.yMin, r.yMax)), new Vector2(0f, 0.25f), 0.9f, 0.12f, new Color(0.6f, 0.68f, 0.3f, 0.8f), -0.2f, 1f, 0.08f);
            }
        }
    }
}
