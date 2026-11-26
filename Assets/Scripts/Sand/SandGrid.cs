using System.Collections.Generic;
using UnityEngine;
using SandFlow.Levels;
using SandFlow.Rendering;

namespace SandFlow.Sand
{
    /// <summary>
    /// 180x320 cell grid covering the 9x16 world. Stored in an RGBA32 texture:
    /// r = sand, g = rock, b = wetness, a = original sand area (for the dug back wall).
    /// </summary>
    public class SandGrid : MonoBehaviour
    {
        public const int W = 180;
        public const int H = 320;
        public const float Cell = 0.05f;
        public const byte Empty = 0, SandCell = 1, RockCell = 2;

        public readonly byte[] cells = new byte[W * H];
        readonly byte[] wet = new byte[W * H];
        readonly Color32[] pix = new Color32[W * H];
        Texture2D tex;
        bool dirty;
        Material frontMat, backMat;

        public int DugCount { get; private set; }
        public static readonly Color SandColor = new Color(0.95f, 0.78f, 0.52f);

        public static int ToCellX(float x) { return Mathf.FloorToInt(x / Cell); }
        public static int ToCellY(float y) { return Mathf.FloorToInt(y / Cell); }

        public void Init()
        {
            tex = new Texture2D(W, H, TextureFormat.RGBA32, false, true);
            tex.name = "SandGrid";
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Shader sh = RenderUtil.FindShader("SandFlow/Sand");
            frontMat = new Material(sh);
            frontMat.mainTexture = tex;
            frontMat.SetFloat("_Mode", 0f);
            backMat = new Material(sh);
            backMat.mainTexture = tex;
            backMat.SetFloat("_Mode", 1f);
            RenderUtil.QuadObject("SandBack", transform, 0f, 0f, W * Cell, H * Cell, backMat, RenderUtil.OrderSandBack);
            RenderUtil.QuadObject("SandFront", transform, 0f, 0f, W * Cell, H * Cell, frontMat, RenderUtil.OrderSand);
        }

        public void Build(List<Shape> sand, List<Shape> rocks, List<Shape> carve)
        {
            DugCount = 0;
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) * Cell, (y + 0.5f) * Cell);
                    bool inSand = Any(sand, p);
                    byte c = inSand ? SandCell : Empty;
                    if (Any(rocks, p)) c = RockCell;
                    if (c == SandCell && Any(carve, p)) c = Empty;
                    int i = y * W + x;
                    cells[i] = c;
                    wet[i] = 0;
                    pix[i] = new Color32(c == SandCell ? (byte)255 : (byte)0, c == RockCell ? (byte)255 : (byte)0, 0, inSand ? (byte)255 : (byte)0);
                }
            }
            dirty = true;
        }

        static bool Any(List<Shape> list, Vector2 p)
        {
            if (list == null) return false;
            for (int i = 0; i < list.Count; i++) if (list[i].Contains(p)) return true;
            return false;
        }

        public bool IsSolidCell(int x, int y)
        {
            if (x < 0 || x >= W) return true;
            if (y < 0 || y >= H) return false;
            return cells[y * W + x] != Empty;
        }

        public bool IsSolidWorld(float x, float y)
        {
            return IsSolidCell(Mathf.FloorToInt(x / Cell), Mathf.FloorToInt(y / Cell));
        }

        public bool IsSandWorld(float x, float y)
        {
            int cx = ToCellX(x), cy = ToCellY(y);
            if (cx < 0 || cx >= W || cy < 0 || cy >= H) return false;
            return cells[cy * W + cx] == SandCell;
        }

        /// <summary>Removes sand (never rock) inside a circle. Returns the number of removed cells.</summary>
        public int Dig(Vector2 center, float radius)
        {
            int x0 = Mathf.Max(0, ToCellX(center.x - radius)), x1 = Mathf.Min(W - 1, ToCellX(center.x + radius));
            int y0 = Mathf.Max(0, ToCellY(center.y - radius)), y1 = Mathf.Min(H - 1, ToCellY(center.y + radius));
            float r2 = radius * radius;
            int removed = 0;
            for (int y = y0; y <= y1; y++)
            {
                float dy = (y + 0.5f) * Cell - center.y;
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x + 0.5f) * Cell - center.x;
                    if (dx * dx + dy * dy > r2) continue;
                    int i = y * W + x;
                    if (cells[i] != SandCell) continue;
                    cells[i] = Empty;
                    Color32 c = pix[i];
                    c.r = 0;
                    pix[i] = c;
                    removed++;
                }
            }
            if (removed > 0)
            {
                DugCount += removed;
                dirty = true;
            }
            return removed;
        }

        /// <summary>Darkens sand cells touching a liquid particle.</summary>
        public void Wet(float x, float y)
        {
            int cx = ToCellX(x), cy = ToCellY(y);
            WetCell(cx + 1, cy); WetCell(cx - 1, cy); WetCell(cx, cy + 1); WetCell(cx, cy - 1);
        }

        void WetCell(int x, int y)
        {
            if (x < 0 || x >= W || y < 0 || y >= H) return;
            int i = y * W + x;
            if (cells[i] != SandCell || wet[i] >= 230) return;
            int w = wet[i] + 46;
            wet[i] = (byte)(w > 230 ? 230 : w);
            Color32 c = pix[i];
            c.b = wet[i];
            pix[i] = c;
            dirty = true;
        }

        void LateUpdate()
        {
            if (!dirty) return;
            dirty = false;
            tex.SetPixels32(pix);
            tex.Apply(false, false);
        }
    }
}
