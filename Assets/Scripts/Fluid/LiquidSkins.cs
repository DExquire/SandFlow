using UnityEngine;

namespace SandFlow.Fluid
{
    public class LiquidSkin
    {
        public string id, name;
        public Color main, second, dirty;
        public Color rim = Color.white, foam = Color.white;
        public float sigma = 0.05f, beta = 0f;
        public float opacity = 0.7f, refraction = 0.03f, emission = 0f, glow = 0.15f, spec = 1f, caustic = 1f, deepMul = 0.55f;
        public bool rainbow;
    }

    public static class LiquidSkins
    {
        static Color C(float r, float g, float b) { return new Color(r, g, b, 1f); }

        public static readonly LiquidSkin[] All =
        {
            new LiquidSkin { id = "water", name = "Water", main = C(0.22f, 0.62f, 1f), second = C(1f, 0.42f, 0.62f), dirty = C(0.42f, 0.44f, 0.30f),
                rim = C(0.85f, 0.97f, 1f), opacity = 0.62f, refraction = 0.035f, glow = 0.18f, deepMul = 0.5f },
            new LiquidSkin { id = "lava", name = "Lava", main = C(1f, 0.42f, 0.08f), second = C(1f, 0.85f, 0.2f), dirty = C(0.3f, 0.26f, 0.24f),
                rim = C(1f, 0.85f, 0.45f), foam = C(1f, 0.95f, 0.6f), opacity = 0.97f, refraction = 0.01f, emission = 0.45f, glow = 0.6f, spec = 0.5f, caustic = 1.4f, deepMul = 0.7f, sigma = 0.14f, beta = 0.02f },
            new LiquidSkin { id = "juice", name = "Juice", main = C(1f, 0.55f, 0.35f), second = C(0.55f, 0.85f, 0.25f), dirty = C(0.45f, 0.42f, 0.30f),
                rim = C(1f, 0.92f, 0.85f), opacity = 0.78f, refraction = 0.025f, glow = 0.2f, deepMul = 0.62f, sigma = 0.07f },
            new LiquidSkin { id = "slime", name = "Slime", main = C(0.45f, 0.92f, 0.30f), second = C(0.75f, 0.45f, 1f), dirty = C(0.36f, 0.36f, 0.28f),
                rim = C(0.9f, 1f, 0.8f), opacity = 0.82f, refraction = 0.03f, glow = 0.3f, deepMul = 0.5f, sigma = 0.22f, beta = 0.04f },
            new LiquidSkin { id = "honey", name = "Honey", main = C(1f, 0.74f, 0.18f), second = C(1f, 0.52f, 0.30f), dirty = C(0.4f, 0.36f, 0.26f),
                rim = C(1f, 0.95f, 0.7f), opacity = 0.88f, refraction = 0.02f, glow = 0.25f, deepMul = 0.62f, sigma = 0.32f, beta = 0.06f, caustic = 0.6f },
            new LiquidSkin { id = "rainbow", name = "Rainbow", main = C(1f, 1f, 1f), second = C(0.93f, 0.94f, 1f), dirty = C(0.42f, 0.42f, 0.36f),
                rim = C(1f, 1f, 1f), opacity = 0.72f, refraction = 0.03f, glow = 0.3f, deepMul = 0.6f, rainbow = true },
            new LiquidSkin { id = "chocolate", name = "Chocolate", main = C(0.50f, 0.28f, 0.16f), second = C(0.98f, 0.88f, 0.75f), dirty = C(0.30f, 0.30f, 0.26f),
                rim = C(0.9f, 0.7f, 0.55f), foam = C(0.95f, 0.85f, 0.75f), opacity = 0.96f, refraction = 0.01f, glow = 0.05f, spec = 0.75f, caustic = 0.25f, deepMul = 0.7f, sigma = 0.2f, beta = 0.03f },
        };

        public static LiquidSkin Get(string id)
        {
            foreach (LiquidSkin s in All) if (s.id == id) return s;
            return All[0];
        }

        public static Color LiquidColor(LiquidSkin skin, int liquid)
        {
            if (skin.rainbow && liquid != 1) return new Color(0.35f, 0.8f, 1f);
            return liquid == 1 ? skin.second : skin.main;
        }
    }
}
