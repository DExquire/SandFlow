using UnityEngine;

namespace SandFlow.Levels
{
    /// <summary>Ten handcrafted levels (world 9 x 16 units, sand surface at y = 13.3, pipes at the top).</summary>
    public static class LevelLibrary
    {
        public const int Count = 10;
        const float Top = 13.3f;
        const float CupY = 2.4f;

        public static LevelDef Get(int index)
        {
            switch (Mathf.Clamp(index, 0, Count - 1))
            {
                case 0: return L1();
                case 1: return L2();
                case 2: return L3();
                case 3: return L4();
                case 4: return L5();
                case 5: return L6();
                case 6: return L7();
                case 7: return L8();
                case 8: return L9();
                default: return L10();
            }
        }

        static LevelDef Base(string name, string hint)
        {
            LevelDef d = new LevelDef { name = name, hint = hint };
            d.sand.Add(Shape.R(0f, 0f, 9f, Top));
            return d;
        }

        static LevelDef L1()
        {
            LevelDef d = Base("First Flow", "Drag to dig a tunnel from the pipe down to the glass, then tap RELEASE.");
            d.tutorial = true;
            d.emitters.Add(new EmitterDef(4.5f, 900));
            d.cups.Add(new CupDef(4.5f, CupY, 50f));
            d.par = 2400;
            return d;
        }

        static LevelDef L2()
        {
            LevelDef d = Base("Around the Rock", "Rock cannot be dug. Find a way around it.");
            d.rocks.Add(Shape.R(2.8f, 6.6f, 3.4f, 0.9f));
            d.rocks.Add(Shape.C(1.6f, 10f, 0.7f));
            d.rocks.Add(Shape.C(7.6f, 8.8f, 0.55f));
            d.emitters.Add(new EmitterDef(4.5f, 1000));
            d.cups.Add(new CupDef(6.6f, CupY, 55f));
            d.par = 3000;
            return d;
        }

        static LevelDef L3()
        {
            LevelDef d = Base("Zigzag", "Follow the gaps between the stone shelves.");
            d.rocks.Add(Shape.R(0f, 10.0f, 6.2f, 0.5f));
            d.rocks.Add(Shape.R(2.8f, 6.4f, 6.2f, 0.5f));
            d.rocks.Add(Shape.C(6.2f, 10.25f, 0.25f));
            d.rocks.Add(Shape.C(2.8f, 6.65f, 0.25f));
            d.emitters.Add(new EmitterDef(4.5f, 1200));
            d.cups.Add(new CupDef(1.8f, CupY, 55f));
            d.par = 4200;
            return d;
        }

        static LevelDef L4()
        {
            LevelDef d = Base("Hot Pit", "Lava destroys liquid. Dig around the pit, not into it!");
            d.hazards.Add(new HazardDef(HazardKind.Lava, 2.4f, 6.2f, 4.2f, 0.7f));
            d.rocks.Add(Shape.R(2.0f, 5.6f, 5.0f, 0.45f));
            d.rocks.Add(Shape.C(1.2f, 4.2f, 0.5f));
            d.emitters.Add(new EmitterDef(4.5f, 1100));
            d.cups.Add(new CupDef(4.5f, CupY, 55f));
            d.par = 4000;
            return d;
        }

        static LevelDef L5()
        {
            LevelDef d = Base("Double Trouble", "Split the stream: both glasses must be filled.");
            d.rocks.Add(Shape.P(4.5f, 9.8f, 3.2f, 7.4f, 5.8f, 7.4f));
            d.rocks.Add(Shape.R(4.2f, 2.0f, 0.6f, 3.2f));
            d.emitters.Add(new EmitterDef(4.5f, 1600));
            d.cups.Add(new CupDef(2.2f, CupY, 45f));
            d.cups.Add(new CupDef(6.8f, CupY, 45f));
            d.par = 4500;
            return d;
        }

        static LevelDef L6()
        {
            LevelDef d = Base("Sludge", "Sludge makes the liquid dirty. Keep it away from the glass!");
            d.hazards.Add(new HazardDef(HazardKind.Sludge, 2.6f, 7.6f, 3.8f, 0.9f));
            d.rocks.Add(Shape.R(6.4f, 6.2f, 2.6f, 0.45f));
            d.rocks.Add(Shape.C(1.0f, 5.2f, 0.6f));
            d.emitters.Add(new EmitterDef(4.5f, 1100));
            d.cups.Add(new CupDef(4.5f, CupY, 55f));
            d.par = 4200;
            return d;
        }

        static LevelDef L7()
        {
            LevelDef d = Base("Slider", "The bar keeps moving. Time your tunnel around it.");
            d.rocks.Add(Shape.R(0f, 8.4f, 3.6f, 0.45f));
            d.rocks.Add(Shape.R(5.4f, 8.4f, 3.6f, 0.45f));
            d.blockers.Add(new BlockerDef { center = new Vector2(4.5f, 6.0f), length = 1.6f, move = new Vector2(1.8f, 0f), moveSpeed = 0.35f });
            d.hazards.Add(new HazardDef(HazardKind.Spikes, 0.4f, 4.4f, 1.6f, 0.4f));
            d.emitters.Add(new EmitterDef(4.5f, 1200));
            d.cups.Add(new CupDef(4.5f, CupY, 60f));
            d.par = 3200;
            return d;
        }

        static LevelDef L8()
        {
            LevelDef d = Base("Windmill", "The spinning paddles fling liquid around. Guide it to the right!");
            d.blockers.Add(new BlockerDef { center = new Vector2(4.5f, 7.4f), length = 2.4f, rotSpeed = 70f, arms = 2 });
            d.rocks.Add(Shape.R(0f, 4.8f, 3.6f, 0.45f));
            d.rocks.Add(Shape.R(5.4f, 4.8f, 3.6f, 0.45f));
            d.hazards.Add(new HazardDef(HazardKind.Lava, 0.8f, 2.6f, 1.6f, 0.5f));
            d.emitters.Add(new EmitterDef(4.5f, 1300));
            d.cups.Add(new CupDef(6.8f, CupY, 60f));
            d.par = 4200;
            return d;
        }

        static LevelDef L9()
        {
            LevelDef d = Base("Mix Master", "Both colors must reach the glass to make the mix.");
            d.rocks.Add(Shape.R(4.1f, 6.5f, 0.8f, 6.8f));
            d.rocks.Add(Shape.C(4.5f, 6.5f, 0.4f));
            d.emitters.Add(new EmitterDef(2.2f, 700, 0));
            d.emitters.Add(new EmitterDef(6.8f, 700, 1));
            d.cups.Add(new CupDef(4.5f, CupY, 55f, CupDef.MixLiquid));
            d.par = 4800;
            return d;
        }

        static LevelDef L10()
        {
            LevelDef d = Base("Grand Finale", "Each glass wants the color on the OPPOSITE side. Cross the streams!");
            d.rocks.Add(Shape.R(0f, 10.6f, 3.0f, 0.4f));
            d.rocks.Add(Shape.R(6.0f, 10.6f, 3.0f, 0.4f));
            d.blockers.Add(new BlockerDef { center = new Vector2(4.5f, 8.0f), length = 1.8f, rotSpeed = -90f, arms = 2 });
            d.hazards.Add(new HazardDef(HazardKind.Lava, 3.6f, 3.0f, 1.8f, 0.6f));
            d.emitters.Add(new EmitterDef(2.2f, 800, 0));
            d.emitters.Add(new EmitterDef(6.8f, 800, 1));
            d.cups.Add(new CupDef(2.0f, CupY, 50f, 1));
            d.cups.Add(new CupDef(7.0f, CupY, 50f, 0));
            d.par = 6000;
            return d;
        }

        /// <summary>Looping showcase level behind the main menu.</summary>
        public static LevelDef Demo()
        {
            LevelDef d = Base("Demo", "");
            d.demo = true;
            d.carve.Add(Shape.R(3.9f, 10.5f, 1.2f, 3.0f));
            d.carve.Add(Shape.R(3.9f, 10.5f, 3.2f, 0.9f));
            d.carve.Add(Shape.R(6.2f, 6.8f, 0.9f, 4.6f));
            d.carve.Add(Shape.R(3.9f, 6.8f, 3.2f, 0.9f));
            d.carve.Add(Shape.R(3.9f, 4.6f, 1.2f, 3.1f));
            d.carve.Add(Shape.R(0.3f, -0.5f, 8.4f, 5.3f));
            d.rocks.Add(Shape.R(3.55f, 0f, 1.9f, 1.4f));
            d.rocks.Add(Shape.C(2.0f, 9.0f, 0.6f));
            d.emitters.Add(new EmitterDef(4.5f, 99999) { rate = 170f });
            d.cups.Add(new CupDef(4.5f, 1.4f, 50f));
            return d;
        }
    }
}
