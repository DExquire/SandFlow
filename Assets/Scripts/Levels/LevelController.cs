using System.Collections.Generic;
using UnityEngine;
using SandFlow.Audio;
using SandFlow.Core;
using SandFlow.Fluid;
using SandFlow.Rendering;
using SandFlow.Sand;
using SandFlow.Shop;
using SandFlow.UI;

namespace SandFlow.Levels
{
    public class LevelResult
    {
        public int level;
        public int stars;
        public int coins;
        public float fill;
        public float efficiency;
        public bool newBest;
    }

    /// <summary>Builds a level into the world and runs its gameplay loop (dig, release, flow, evaluate).</summary>
    public class LevelController : MonoBehaviour
    {
        public enum Phase { None, Digging, Flowing, Done }

        public Phase State { get; private set; }
        public LevelDef Def { get; private set; }
        public int Index { get; private set; }
        public Digger Digger { get; private set; }
        public readonly List<CupRuntime> Cups = new List<CupRuntime>();
        public readonly List<PipeEmitter> Pipes = new List<PipeEmitter>();
        public bool IsDemo { get { return Def != null && Def.demo; } }
        public float FlowLevel { get; private set; }

        readonly List<BlockerRuntime> blockers = new List<BlockerRuntime>();
        readonly List<HazardDef> hazards = new List<HazardDef>();
        readonly List<Capsule> staticCaps = new List<Capsule>();
        GameManager gm;
        Transform root;
        float settle, afterEmpty;
        int frame;
        int demoMax = 1300;

        public void Init(GameManager g)
        {
            gm = g;
            Digger = new Digger();
            Digger.CreateCursor(transform);
        }

        public void LoadDemo()
        {
            Load(LevelLibrary.Demo(), -1);
        }

        public void Load(LevelDef d, int index)
        {
            Def = d;
            Index = index;
            if (root != null) Destroy(root.gameObject);
            Cups.Clear(); Pipes.Clear(); blockers.Clear(); hazards.Clear(); staticCaps.Clear();
            root = new GameObject("LevelRoot").transform;
            root.SetParent(transform, false);

            List<Shape> carve = new List<Shape>(d.carve);
            foreach (CupDef c in d.cups)
                carve.Add(Shape.R(c.x - c.width * 0.5f - 0.32f, c.y, c.width + 0.64f, c.height + 0.5f));
            foreach (EmitterDef e in d.emitters)
                carve.Add(Shape.R(e.x - 0.45f, 12.95f, 0.9f, 4f));
            foreach (HazardDef h in d.hazards)
                carve.Add(Shape.R(h.rect.x - 0.12f, h.rect.y - 0.12f, h.rect.width + 0.24f, h.rect.height + 0.24f));
            foreach (BlockerDef b in d.blockers)
                carve.Add(BlockerRuntime.CarveShape(b));
            gm.SandGrid.Build(d.sand, d.rocks, carve);

            gm.Sim.Clear();
            gm.Sim.capsules.Clear();
            gm.Fx.Clear();

            Color c0 = gm.FluidView.ColorOf(0), c1 = gm.FluidView.ColorOf(1);
            foreach (CupDef c in d.cups)
            {
                CupRuntime cup = new GameObject("Cup").AddComponent<CupRuntime>();
                cup.transform.SetParent(root, false);
                cup.Build(c, c0, c1);
                cup.AddCapsules(staticCaps);
                Cups.Add(cup);
            }
            foreach (EmitterDef e in d.emitters)
            {
                PipeEmitter p = new GameObject("Pipe").AddComponent<PipeEmitter>();
                p.transform.SetParent(root, false);
                p.Build(e, gm.FluidView.ColorOf(e.liquid), d.demo);
                Pipes.Add(p);
            }
            foreach (BlockerDef b in d.blockers)
            {
                BlockerRuntime br = new GameObject("Blocker").AddComponent<BlockerRuntime>();
                br.transform.SetParent(root, false);
                br.Build(b);
                blockers.Add(br);
            }
            foreach (HazardDef h in d.hazards)
            {
                HazardView hv = new GameObject("Hazard").AddComponent<HazardView>();
                hv.transform.SetParent(root, false);
                hv.Build(h, gm.Fx);
                hazards.Add(h);
            }

            Digger.ResetStroke();
            Digger.radius = ShopCatalog.BrushRadius(SaveSystem.Data.brush);
            Digger.precision = SaveSystem.Data.precision;
            settle = 0f; afterEmpty = 0f; frame = 0;
            FlowLevel = 0f;

            if (d.demo)
            {
                State = Phase.Flowing;
                foreach (PipeEmitter p in Pipes) p.Open();
            }
            else State = Phase.Digging;
        }

        public void RefreshColors()
        {
            if (Def == null) return;
            Color c0 = gm.FluidView.ColorOf(0), c1 = gm.FluidView.ColorOf(1);
            foreach (CupRuntime c in Cups) c.SetColors(c0, c1);
            foreach (PipeEmitter p in Pipes) p.SetColor(p.def.liquid == 1 ? c1 : c0);
        }

        public void Release()
        {
            if (State != Phase.Digging) return;
            State = Phase.Flowing;
            foreach (PipeEmitter p in Pipes) p.Open();
            AudioManager.Play(Sfx.Release);
            Haptics.Light();
        }

        void Update()
        {
            if (Def == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            frame++;

            bool canDig = !IsDemo && (State == Phase.Digging || State == Phase.Flowing) && !gm.UI.BlocksWorldInput;
            Digger.Tick(gm.Cam, gm.SandGrid, gm.Fx, canDig, UIManager.IsPointerOverUI);
            AudioManager.SetScrape(Digger.DugThisFrame > 0 ? Mathf.Clamp01(0.35f + Digger.DugThisFrame / 120f) : 0f);

            FluidSim sim = gm.Sim;
            sim.capsules.Clear();
            sim.capsules.AddRange(staticCaps);
            foreach (BlockerRuntime b in blockers)
            {
                b.Tick(dt);
                b.AddCapsules(sim.capsules);
            }
            foreach (PipeEmitter p in Pipes) p.Tick(dt, sim, IsDemo ? demoMax : FluidSim.MaxParticles);

            sim.Step(dt);
            ProcessParticles(dt);

            float flowTarget = sim.Count == 0 ? 0f : Mathf.Clamp01(sim.AverageSpeed / 2.5f) * Mathf.Clamp01(sim.Count / 250f);
            FlowLevel = Mathf.Lerp(FlowLevel, flowTarget, dt * 4f);
            AudioManager.SetFlow(IsDemo ? FlowLevel * 0.35f : FlowLevel);

            if (!IsDemo && State == Phase.Flowing) CheckEnd(dt);
        }

        void ProcessParticles(float dt)
        {
            FluidSim sim = gm.Sim;
            foreach (CupRuntime c in Cups) c.BeginCount();
            bool doWet = (frame % 3) == 0;
            bool anyKill = false;
            int n = sim.Count;
            int hz = hazards.Count, nc = Cups.Count;
            for (int i = 0; i < n; i++)
            {
                float x = sim.px[i], y = sim.py[i];
                Vector2 p = new Vector2(x, y);
                bool killed = false;
                for (int h = 0; h < hz; h++)
                {
                    HazardDef hd = hazards[h];
                    if (!hd.rect.Contains(p)) continue;
                    if (hd.kind == HazardKind.Sludge)
                    {
                        sim.dirty[i] = true;
                    }
                    else
                    {
                        sim.MarkKill(i);
                        killed = true;
                        anyKill = true;
                        if (UnityEngine.Random.value < 0.25f)
                            gm.Fx.Emit(p, new Vector2(UnityEngine.Random.Range(-0.3f, 0.3f), 1.2f), 0.8f, 0.22f,
                                hd.kind == HazardKind.Lava ? new Color(0.9f, 0.9f, 0.95f, 0.55f) : new Color(1f, 1f, 1f, 0.6f), -0.5f, 1.2f, 0.3f);
                        break;
                    }
                }
                if (killed) continue;
                for (int c = 0; c < nc; c++)
                {
                    if (Cups[c].interior.Contains(p))
                    {
                        Cups[c].Add(sim.liquid[i], sim.dirty[i]);
                        break;
                    }
                }
                if (doWet) gm.SandGrid.Wet(x, y);
            }
            if (anyKill) sim.RemoveMarked();

            foreach (CupRuntime c in Cups)
            {
                bool crossed = c.EndCount();
                if (crossed && !IsDemo)
                {
                    AudioManager.Play(Sfx.Ding, 0.9f + c.fill / 200f);
                    gm.Fx.Burst(new Vector2(c.def.x, c.def.y + c.def.height * Mathf.Clamp01(c.fill / 100f)), 6, new Color(1f, 1f, 1f, 0.9f), 1.6f, 0.12f, 0.6f, 1f);
                }
                if (!IsDemo && !c.celebrated && c.Reached)
                {
                    c.celebrated = true;
                    gm.Fx.Burst(c.TopWorld, 16, new Color(1f, 0.92f, 0.4f, 1f), 2.6f, 0.16f, 0.9f, 2f);
                    Haptics.Light();
                }
            }
        }

        void CheckEnd(float dt)
        {
            foreach (CupRuntime c in Cups)
            {
                if (c.dirtyCount > Mathf.Max(6f, c.capacity * 0.08f))
                {
                    Fail("Dirty liquid reached the glass!", "Keep the liquid away from the green sludge.");
                    return;
                }
            }
            bool emptied = true;
            foreach (PipeEmitter p in Pipes) if (!p.Empty) emptied = false;
            if (!emptied) return;
            afterEmpty += dt;
            FluidSim sim = gm.Sim;
            if (sim.Count == 0 || sim.AverageSpeed < 0.35f) settle += dt;
            else settle = 0f;
            if (settle > 2f || afterEmpty > 14f) Evaluate();
        }

        void Fail(string reason, string hint)
        {
            State = Phase.Done;
            gm.OnLevelFailed(reason, hint);
        }

        void Evaluate()
        {
            bool allOk = true;
            bool mixFail = false;
            int minStars = 3;
            float minFill = 100f;
            foreach (CupRuntime c in Cups)
            {
                float target = c.def.target;
                if (!c.MixOk) mixFail = true;
                if (!c.Reached) allOk = false;
                float t3 = Mathf.Min(target + 30f, 96f);
                float t2 = Mathf.Min(target + 15f, (target + t3) * 0.5f);
                int s = c.fill >= t3 ? 3 : (c.fill >= t2 ? 2 : 1);
                minStars = Mathf.Min(minStars, s);
                minFill = Mathf.Min(minFill, c.fill);
            }
            if (!allOk)
            {
                if (mixFail) Fail("The mix is unbalanced!", "Both colors must flow into the glass.");
                else Fail("Not enough liquid in the glass!", Def.hint);
                return;
            }
            float parScaled = Def.par * (Digger.radius / ShopCatalog.BrushRadius("brush_s"));
            float eff = Mathf.Clamp01(parScaled / Mathf.Max(1f, gm.SandGrid.DugCount));
            int stars = minStars;
            if (eff < 0.4f && stars > 1) stars--;
            LevelResult r = new LevelResult
            {
                level = Index,
                stars = stars,
                fill = minFill,
                efficiency = eff,
                coins = 15 + stars * 10 + Mathf.RoundToInt(eff * 10f)
            };
            State = Phase.Done;
            foreach (CupRuntime c in Cups)
                gm.Fx.Burst(c.TopWorld, 24, Color.HSVToRGB(UnityEngine.Random.value, 0.5f, 1f), 3.2f, 0.18f, 1.1f, 2.5f);
            gm.OnLevelComplete(r);
        }
    }
}
