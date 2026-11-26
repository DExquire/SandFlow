using UnityEngine;

namespace SandFlow.Rendering
{
    /// <summary>Lightweight world-space particle effects (sand puffs, steam, sparkles) drawn as one dynamic mesh.</summary>
    public class FxSystem : MonoBehaviour
    {
        const int Max = 600;

        struct P
        {
            public Vector2 pos, vel;
            public float life, maxLife, size, gravity, drag, grow;
            public Color col;
        }

        readonly P[] ps = new P[Max];
        int count;
        Mesh mesh;
        Vector3[] verts;
        Color32[] cols;
        int lastCount;

        public void Init()
        {
            verts = new Vector3[Max * 4];
            cols = new Color32[Max * 4];
            Vector2[] uvs = new Vector2[Max * 4];
            int[] tris = new int[Max * 6];
            for (int i = 0; i < Max; i++)
            {
                uvs[i * 4] = new Vector2(0, 0); uvs[i * 4 + 1] = new Vector2(1, 0);
                uvs[i * 4 + 2] = new Vector2(1, 1); uvs[i * 4 + 3] = new Vector2(0, 1);
                tris[i * 6] = i * 4; tris[i * 6 + 1] = i * 4 + 2; tris[i * 6 + 2] = i * 4 + 1;
                tris[i * 6 + 3] = i * 4; tris[i * 6 + 4] = i * 4 + 3; tris[i * 6 + 5] = i * 4 + 2;
            }
            mesh = new Mesh();
            mesh.name = "FxMesh";
            mesh.MarkDynamic();
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.colors32 = cols;
            mesh.triangles = tris;
            mesh.bounds = new Bounds(new Vector3(4.5f, 8f, 0f), new Vector3(40f, 40f, 10f));

            Material mat = new Material(RenderUtil.FindShader("SandFlow/Fx"));
            mat.mainTexture = ProcTex.SoftCircle.texture;
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.sortingOrder = RenderUtil.OrderFx;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void Emit(Vector2 pos, Vector2 vel, float life, float size, Color col, float gravity, float drag = 1f, float grow = 0f)
        {
            if (count >= Max) return;
            ps[count++] = new P { pos = pos, vel = vel, life = life, maxLife = life, size = size, col = col, gravity = gravity, drag = drag, grow = grow };
        }

        public void Burst(Vector2 pos, int n, Color col, float speed, float size, float life, float gravity)
        {
            for (int i = 0; i < n; i++)
            {
                Vector2 dir = UnityEngine.Random.insideUnitCircle;
                Emit(pos, dir * speed + new Vector2(0, speed * 0.4f), life * UnityEngine.Random.Range(0.7f, 1.2f), size * UnityEngine.Random.Range(0.6f, 1.3f), col, gravity, 2f);
            }
        }

        public void Clear() { count = 0; }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            for (int i = count - 1; i >= 0; i--)
            {
                P p = ps[i];
                p.life -= dt;
                if (p.life <= 0f) { ps[i] = ps[--count]; continue; }
                p.vel.y -= p.gravity * dt;
                p.vel *= Mathf.Max(0f, 1f - p.drag * dt);
                p.pos += p.vel * dt;
                p.size += p.grow * dt;
                ps[i] = p;
            }
            for (int i = 0; i < count; i++)
            {
                P p = ps[i];
                float k = p.life / p.maxLife;
                float s = p.size * (0.4f + 0.6f * Mathf.Min(1f, k * 3f)) * 0.5f;
                Color c = p.col;
                c.a *= Mathf.Min(1f, k * 2.5f);
                Color32 c32 = c;
                int v = i * 4;
                verts[v] = new Vector3(p.pos.x - s, p.pos.y - s, 0);
                verts[v + 1] = new Vector3(p.pos.x + s, p.pos.y - s, 0);
                verts[v + 2] = new Vector3(p.pos.x + s, p.pos.y + s, 0);
                verts[v + 3] = new Vector3(p.pos.x - s, p.pos.y + s, 0);
                cols[v] = cols[v + 1] = cols[v + 2] = cols[v + 3] = c32;
            }
            for (int i = count; i < lastCount; i++)
            {
                int v = i * 4;
                verts[v] = verts[v + 1] = verts[v + 2] = verts[v + 3] = Vector3.zero;
            }
            lastCount = count;
            mesh.vertices = verts;
            mesh.colors32 = cols;
        }
    }
}
