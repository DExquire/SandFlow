using System;
using System.Collections.Generic;
using UnityEngine;
using SandFlow.Sand;

namespace SandFlow.Fluid
{
    /// <summary>Capsule collider (line segment with radius) used for cup walls and moving blockers.</summary>
    public struct Capsule
    {
        public float ax, ay, bx, by, r;
        public float minX, minY, maxX, maxY;

        public Capsule(Vector2 a, Vector2 b, float radius)
        {
            ax = a.x; ay = a.y; bx = b.x; by = b.y; r = radius;
            float m = radius + 0.1f;
            minX = Mathf.Min(a.x, b.x) - m; maxX = Mathf.Max(a.x, b.x) + m;
            minY = Mathf.Min(a.y, b.y) - m; maxY = Mathf.Max(a.y, b.y) + m;
        }
    }

    /// <summary>
    /// 2D particle fluid: "Particle-based Viscoelastic Fluid Simulation" (Clavet et al. 2005),
    /// double density relaxation + pairwise viscosity, uniform spatial hash grid (counting sort),
    /// collisions against the sand cell grid and capsule segments. Struct-of-arrays for speed.
    /// </summary>
    public class FluidSim
    {
        public const int MaxParticles = 3000;
        public const float H = 0.18f;
        public const float ParticleRadius = 0.04f;
        public const float WorldW = 9f;
        public const float WorldH = 16f;
        public const float ParticlesPerArea = 140f; // measured rest density (particles per world unit^2)

        public float restDensity = 2.5f;
        public float stiffness = 0.18f;
        public float nearStiffness = 0.38f;
        public float sigma = 0.05f;
        public float beta = 0f;
        public float gravity = 12f;
        public float maxSpeed = 8f;
        public int substeps = 3;

        public int Count;
        public readonly float[] px = new float[MaxParticles];
        public readonly float[] py = new float[MaxParticles];
        public readonly float[] vx = new float[MaxParticles];
        public readonly float[] vy = new float[MaxParticles];
        public readonly float[] foam = new float[MaxParticles];
        public readonly byte[] liquid = new byte[MaxParticles];
        public readonly bool[] dirty = new bool[MaxParticles];
        public readonly int[] pid = new int[MaxParticles];
        readonly float[] ox = new float[MaxParticles];
        readonly float[] oy = new float[MaxParticles];
        readonly bool[] kill = new bool[MaxParticles];
        readonly bool[] hit = new bool[MaxParticles];
        int nextId;

        public SandGrid sand;
        public readonly List<Capsule> capsules = new List<Capsule>();

        // spatial grid
        readonly int gw, gh;
        readonly int[] cellStart, cellFill, sorted, pCell;

        // neighbour scratch
        const int MaxNb = 72;
        readonly int[] nbJ = new int[MaxNb];
        readonly float[] nbQ = new float[MaxNb];
        readonly float[] nbX = new float[MaxNb];
        readonly float[] nbY = new float[MaxNb];

        public float AverageSpeed { get; private set; }

        public FluidSim()
        {
            gw = Mathf.CeilToInt(WorldW / H) + 3;
            gh = Mathf.CeilToInt((WorldH + 4f) / H) + 3;
            cellStart = new int[gw * gh + 1];
            cellFill = new int[gw * gh + 1];
            sorted = new int[MaxParticles];
            pCell = new int[MaxParticles];
        }

        public void Clear()
        {
            Count = 0;
            AverageSpeed = 0f;
        }

        public bool Spawn(float x, float y, float velX, float velY, int liquidId)
        {
            if (Count >= MaxParticles) return false;
            int i = Count++;
            px[i] = x; py[i] = y; vx[i] = velX; vy[i] = velY;
            ox[i] = x; oy[i] = y;
            foam[i] = 0.6f;
            liquid[i] = (byte)liquidId;
            dirty[i] = false;
            kill[i] = false;
            hit[i] = false;
            pid[i] = nextId++;
            return true;
        }

        public void MarkKill(int i) { kill[i] = true; }

        public void RemoveMarked()
        {
            for (int i = Count - 1; i >= 0; i--)
            {
                if (!kill[i]) continue;
                int last = --Count;
                if (i != last)
                {
                    px[i] = px[last]; py[i] = py[last]; vx[i] = vx[last]; vy[i] = vy[last];
                    ox[i] = ox[last]; oy[i] = oy[last]; foam[i] = foam[last];
                    liquid[i] = liquid[last]; dirty[i] = dirty[last]; pid[i] = pid[last];
                    hit[i] = hit[last];
                }
                kill[i] = false; // everything above i was already compacted, so the moved particle is alive
                kill[last] = false;
            }
        }

        int CellOf(float x, float y)
        {
            int cx = (int)(x / H) + 1;
            int cy = (int)((y + 2f) / H) + 1;
            if (cx < 0) cx = 0; else if (cx >= gw) cx = gw - 1;
            if (cy < 0) cy = 0; else if (cy >= gh) cy = gh - 1;
            return cy * gw + cx;
        }

        void BuildGrid()
        {
            int nCells = gw * gh;
            Array.Clear(cellStart, 0, nCells + 1);
            for (int i = 0; i < Count; i++)
            {
                int c = CellOf(px[i], py[i]);
                pCell[i] = c;
                cellStart[c + 1]++;
            }
            for (int c = 0; c < nCells; c++) cellStart[c + 1] += cellStart[c];
            Array.Copy(cellStart, cellFill, nCells + 1);
            for (int i = 0; i < Count; i++) sorted[cellFill[pCell[i]]++] = i;
        }

        public void Step(float dt)
        {
            if (Count == 0) { AverageSpeed = 0f; return; }
            dt = Mathf.Min(dt, 1f / 30f);
            float sdt = dt / substeps;
            for (int s = 0; s < substeps; s++) Substep(sdt);

            float sum = 0f;
            for (int i = 0; i < Count; i++)
            {
                float sp = Mathf.Sqrt(vx[i] * vx[i] + vy[i] * vy[i]);
                sum += sp;
                float target = Mathf.Clamp01((sp - 2.6f) / 3.5f);
                float f = foam[i] - dt * 1.4f;
                foam[i] = f > target ? f : target;
            }
            AverageSpeed = sum / Count;
        }

        void Substep(float dt)
        {
            int n = Count;
            float g = gravity * dt;
            for (int i = 0; i < n; i++) vy[i] -= g;

            BuildGrid();
            ApplyViscosity();

            for (int i = 0; i < n; i++)
            {
                ox[i] = px[i]; oy[i] = py[i];
                px[i] += vx[i] * dt;
                py[i] += vy[i] * dt;
            }

            BuildGrid();
            Relax();

            float maxStep = maxSpeed * dt;
            float maxStep2 = maxStep * maxStep;
            float inv = 1f / dt;
            bool anyKill = false;
            for (int i = 0; i < n; i++)
            {
                float dx = px[i] - ox[i], dy = py[i] - oy[i];
                float d2 = dx * dx + dy * dy;
                if (d2 > maxStep2)
                {
                    float k = maxStep / Mathf.Sqrt(d2);
                    px[i] = ox[i] + dx * k;
                    py[i] = oy[i] + dy * k;
                }
                Collide(i);
                float nvx = (px[i] - ox[i]) * inv;
                float nvy = (py[i] - oy[i]) * inv;
                if (hit[i]) { nvx *= 0.97f; nvy *= 0.97f; }
                // collision push-out can inject large velocities: clamp to maxSpeed
                float v2 = nvx * nvx + nvy * nvy;
                if (v2 > maxSpeed * maxSpeed)
                {
                    float kv = maxSpeed / Mathf.Sqrt(v2);
                    nvx *= kv; nvy *= kv;
                }
                vx[i] = nvx; vy[i] = nvy;
                // NaN guard (NaN != NaN): drop the particle instead of poisoning its neighbours
                if (nvx != nvx || nvy != nvy || px[i] != px[i] || py[i] != py[i])
                {
                    px[i] = ox[i] == ox[i] ? ox[i] : WorldW * 0.5f;
                    py[i] = oy[i] == oy[i] ? oy[i] : WorldH;
                    vx[i] = 0f; vy[i] = 0f;
                    kill[i] = true; anyKill = true;
                }
                else if (py[i] < -0.6f) { kill[i] = true; anyKill = true; }
                else if (kill[i]) anyKill = true;
            }
            if (anyKill) RemoveMarked();
        }

        void ApplyViscosity()
        {
            if (sigma <= 0f && beta <= 0f) return;
            int n = Count;
            const float h2 = H * H;
            const float invH = 1f / H;
            float sg = sigma, bt = beta;
            for (int i = 0; i < n; i++)
            {
                int c = pCell[i];
                int cx = c % gw, cy = c / gw;
                float xi = px[i], yi = py[i];
                for (int oyy = -1; oyy <= 1; oyy++)
                {
                    int yy = cy + oyy;
                    if (yy < 0 || yy >= gh) continue;
                    for (int oxx = -1; oxx <= 1; oxx++)
                    {
                        int xx = cx + oxx;
                        if (xx < 0 || xx >= gw) continue;
                        int cell = yy * gw + xx;
                        int end = cellStart[cell + 1];
                        for (int k = cellStart[cell]; k < end; k++)
                        {
                            int j = sorted[k];
                            if (j <= i) continue;
                            float dx = px[j] - xi, dy = py[j] - yi;
                            float r2 = dx * dx + dy * dy;
                            if (r2 >= h2 || r2 < 1e-12f) continue;
                            float r = Mathf.Sqrt(r2);
                            float nx = dx / r, ny = dy / r;
                            float q = 1f - r * invH;
                            float u = (vx[i] - vx[j]) * nx + (vy[i] - vy[j]) * ny;
                            if (u <= 0f) continue;
                            float f = sg + bt * u;
                            if (f > 1f) f = 1f;
                            float imp = 0.5f * q * u * f;
                            float ix = imp * nx, iy = imp * ny;
                            vx[i] -= ix; vy[i] -= iy;
                            vx[j] += ix; vy[j] += iy;
                        }
                    }
                }
            }
        }

        void Relax()
        {
            int n = Count;
            const float h2 = H * H;
            const float invH = 1f / H;
            float k = stiffness, kn = nearStiffness, rho0 = restDensity;
            for (int i = 0; i < n; i++)
            {
                int c = pCell[i];
                int cx = c % gw, cy = c / gw;
                float xi = px[i], yi = py[i];
                float rho = 0f, rhoN = 0f;
                int nb = 0;
                for (int oyy = -1; oyy <= 1; oyy++)
                {
                    int yy = cy + oyy;
                    if (yy < 0 || yy >= gh) continue;
                    for (int oxx = -1; oxx <= 1; oxx++)
                    {
                        int xx = cx + oxx;
                        if (xx < 0 || xx >= gw) continue;
                        int cell = yy * gw + xx;
                        int end = cellStart[cell + 1];
                        for (int kk = cellStart[cell]; kk < end; kk++)
                        {
                            int j = sorted[kk];
                            if (j == i) continue;
                            float dx = px[j] - xi, dy = py[j] - yi;
                            float r2 = dx * dx + dy * dy;
                            if (r2 >= h2 || r2 < 1e-12f) continue;
                            float r = Mathf.Sqrt(r2);
                            float q = 1f - r * invH;
                            float q2 = q * q;
                            rho += q2;
                            rhoN += q2 * q;
                            if (nb < MaxNb)
                            {
                                nbJ[nb] = j; nbQ[nb] = q; nbX[nb] = dx / r; nbY[nb] = dy / r;
                                nb++;
                            }
                        }
                    }
                }
                float P = k * (rho - rho0);
                if (P < 0f) P *= 0.5f;
                float PN = kn * rhoN;
                float dxi = 0f, dyi = 0f;
                for (int m = 0; m < nb; m++)
                {
                    float q = nbQ[m];
                    float D = (P * q + PN * q * q) * H * 0.5f;
                    float ddx = D * nbX[m], ddy = D * nbY[m];
                    int j = nbJ[m];
                    px[j] += ddx; py[j] += ddy;
                    dxi -= ddx; dyi -= ddy;
                }
                px[i] += dxi;
                py[i] += dyi;
            }
        }

        void Collide(int i)
        {
            float x = px[i], y = py[i];
            bool collided = false;
            const float wall = 0.03f;
            if (x < wall) { x = wall; collided = true; }
            else if (x > WorldW - wall) { x = WorldW - wall; collided = true; }
            if (y > WorldH + 3f) y = WorldH + 3f;

            if (sand != null && sand.IsSolidWorld(x, y))
            {
                collided = true;
                int cx = SandGrid.ToCellX(x), cy = SandGrid.ToCellY(y);
                float nx = 0f, ny = 0f;
                for (int oyy = -2; oyy <= 2; oyy++)
                    for (int oxx = -2; oxx <= 2; oxx++)
                        if (!sand.IsSolidCell(cx + oxx, cy + oyy)) { nx += oxx; ny += oyy; }
                bool resolved = false;
                float len2 = nx * nx + ny * ny;
                if (len2 > 0.01f)
                {
                    float inv = 1f / Mathf.Sqrt(len2);
                    nx *= inv; ny *= inv;
                    float stepLen = SandGrid.Cell * 0.6f;
                    for (int s = 1; s <= 4; s++)
                    {
                        float tx = x + nx * stepLen * s, ty = y + ny * stepLen * s;
                        if (!sand.IsSolidWorld(tx, ty)) { x = tx; y = ty; resolved = true; break; }
                    }
                }
                if (!resolved)
                {
                    float oxi = ox[i], oyi = oy[i];
                    if (!sand.IsSolidWorld(x, oyi)) y = oyi;
                    else if (!sand.IsSolidWorld(oxi, y)) x = oxi;
                    else if (!sand.IsSolidWorld(oxi, oyi)) { x = oxi; y = oyi; }
                    else kill[i] = true; // buried, cannot escape
                }
            }

            int nc = capsules.Count;
            for (int s = 0; s < nc; s++)
            {
                Capsule cp = capsules[s];
                if (x < cp.minX || x > cp.maxX || y < cp.minY || y > cp.maxY) continue;
                float abx = cp.bx - cp.ax, aby = cp.by - cp.ay;
                float t = ((x - cp.ax) * abx + (y - cp.ay) * aby) / (abx * abx + aby * aby + 1e-9f);
                if (t < 0f) t = 0f; else if (t > 1f) t = 1f;
                float qx = cp.ax + abx * t, qy = cp.ay + aby * t;
                float dx = x - qx, dy = y - qy;
                float d2 = dx * dx + dy * dy;
                float R = cp.r + ParticleRadius;
                if (d2 >= R * R) continue;
                float d = Mathf.Sqrt(d2);
                float nx, ny;
                if (d < 1e-5f)
                {
                    float l = Mathf.Sqrt(abx * abx + aby * aby) + 1e-6f;
                    nx = -aby / l; ny = abx / l;
                }
                else { nx = dx / d; ny = dy / d; }
                x = qx + nx * R;
                y = qy + ny * R;
                collided = true;
            }

            px[i] = x; py[i] = y;
            hit[i] = collided;
        }
    }
}
