using UnityEngine;

namespace SandFlow.Rendering
{
    public static class RenderUtil
    {
        // Sorting orders (all world renderers use the transparent queue and are ordered by sortingOrder).
        public const int OrderBackground = -100;
        public const int OrderParallax = -90;
        public const int OrderSandBack = -20;
        public const int OrderCupBack = -10;
        public const int OrderLiquid = 0;
        public const int OrderBlocker = 5;
        public const int OrderSand = 10;
        public const int OrderHazard = 12;
        public const int OrderCupFront = 20;
        public const int OrderPipe = 22;
        public const int OrderFx = 30;
        public const int OrderCursor = 40;
        public const int OrderVignette = 50;
        public const int OrderLetterbox = 60;

        public static Shader FindShader(string name)
        {
            Shader s = Shader.Find(name);
            if (s == null)
            {
                Debug.LogError("SandFlow: shader not found: " + name);
                s = Shader.Find("Sprites/Default");
            }
            return s;
        }

        public static Mesh Quad(float x0, float y0, float x1, float y1)
        {
            Mesh m = new Mesh();
            m.name = "Quad";
            m.vertices = new[] { new Vector3(x0, y0, 0), new Vector3(x1, y0, 0), new Vector3(x1, y1, 0), new Vector3(x0, y1, 0) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            m.RecalculateBounds();
            return m;
        }

        public static MeshRenderer QuadObject(string name, Transform parent, float x0, float y0, float x1, float y1, Material mat, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = Quad(x0, y0, x1, y1);
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.sortingOrder = order;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return mr;
        }

        public static SpriteRenderer SpriteObject(string name, Transform parent, Sprite sprite, Color color, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>Sliced sprite renderer with an explicit world size.</summary>
        public static SpriteRenderer SlicedObject(string name, Transform parent, Sprite sprite, Color color, int order, Vector2 size)
        {
            SpriteRenderer sr = SpriteObject(name, parent, sprite, color, order);
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = size;
            return sr;
        }

        /// <summary>Scales a simple sprite renderer so it covers the given world size.</summary>
        public static void FitSprite(SpriteRenderer sr, Vector2 size)
        {
            Vector2 s = sr.sprite.bounds.size;
            sr.transform.localScale = new Vector3(size.x / Mathf.Max(1e-4f, s.x), size.y / Mathf.Max(1e-4f, s.y), 1f);
        }
    }
}
