using UnityEngine;
using SandFlow.Core;
using SandFlow.Rendering;

namespace SandFlow.Sand
{
    /// <summary>Turns pointer drags into circular brush strokes on the sand grid.</summary>
    public class Digger
    {
        public float radius = 0.3f;
        public bool precision;
        public const float PrecisionOffset = 0.75f;

        public int DugThisFrame { get; private set; }
        public bool Stroking { get; private set; }
        public bool HasDug { get; private set; }

        bool active;
        Vector2 last;
        SpriteRenderer cursor;
        SpriteRenderer cursorFill;

        public void CreateCursor(Transform parent)
        {
            cursor = RenderUtil.SpriteObject("BrushCursor", parent, ProcTex.Ring, new Color(1f, 1f, 1f, 0.8f), RenderUtil.OrderCursor);
            cursorFill = RenderUtil.SpriteObject("BrushFill", cursor.transform, ProcTex.SoftCircle, new Color(1f, 1f, 1f, 0.25f), RenderUtil.OrderCursor - 1);
            cursor.gameObject.SetActive(false);
        }

        public void ResetStroke()
        {
            Stroking = false;
            active = false;
            HasDug = false;
            DugThisFrame = 0;
            if (cursor != null) cursor.gameObject.SetActive(false);
        }

        public void Tick(Camera cam, SandGrid grid, FxSystem fx, bool allowed, System.Func<Vector2, bool> overUI)
        {
            DugThisFrame = 0;
            Vector2 screen = GameInput.PointerPosition; // poll every frame so PointerDown edges stay correct
            if (!allowed)
            {
                active = false;
                Stroking = false;
                if (cursor != null) cursor.gameObject.SetActive(false);
                return;
            }

            if (GameInput.PointerDown)
            {
                active = !(overUI != null && overUI(screen));
                if (active)
                {
                    last = ToWorld(cam, screen);
                    Haptics.Light();
                }
            }
            if (!GameInput.PointerHeld) active = false;

            Stroking = active;
            if (cursor != null)
            {
                cursor.gameObject.SetActive(active);
            }
            if (!active) return;

            Vector2 w = ToWorld(cam, screen);
            float dist = (w - last).magnitude;
            int steps = Mathf.Max(1, Mathf.CeilToInt(dist / (radius * 0.3f)));
            for (int s = 1; s <= steps; s++)
            {
                Vector2 p = Vector2.Lerp(last, w, s / (float)steps);
                int removed = grid.Dig(p, radius);
                if (removed > 0)
                {
                    DugThisFrame += removed;
                    HasDug = true;
                    if (fx != null && UnityEngine.Random.value < 0.6f)
                    {
                        Vector2 dir = UnityEngine.Random.insideUnitCircle;
                        Color c = SandGrid.SandColor * UnityEngine.Random.Range(0.85f, 1.05f);
                        c.a = 0.9f;
                        fx.Emit(p + dir * radius * 0.8f, dir * 1.4f + new Vector2(0f, 0.8f), 0.5f, 0.12f, c, 6f, 1.5f);
                    }
                }
            }
            last = w;
            if (cursor != null)
            {
                cursor.transform.position = new Vector3(w.x, w.y, 0f);
                float d = radius * 2.1f;
                cursor.transform.localScale = new Vector3(d, d, 1f);
            }
        }

        Vector2 ToWorld(Camera cam, Vector2 screen)
        {
            Vector3 wp = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10f));
            Vector2 w = new Vector2(wp.x, wp.y);
            if (precision) w.y += PrecisionOffset;
            return w;
        }
    }
}
