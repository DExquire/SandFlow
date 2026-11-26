using UnityEngine;
using SandFlow.Rendering;

namespace SandFlow.Fluid
{
    /// <summary>
    /// Liquid rendering: (1) all particles are splatted as soft blobs into two half-res RenderTextures
    /// (color*density + density, foam), (2) a world quad with the metaball composite shader turns that
    /// field into a glossy, refractive liquid surface.
    /// </summary>
    public class FluidRenderer : MonoBehaviour
    {
        public float blobRadius = 0.15f;
        public float threshold = 0.55f;

        // Liquid render styles (selectable in Settings). Glossy = original refractive look, Cartoon = flat cel look.
        public const int StyleGlossy = 0, StyleCartoon = 1;
        public static readonly string[] StyleNames = { "Glossy", "Cartoon" };
        const float GlossyRadius = 0.15f, GlossyThreshold = 0.55f;
        const float CartoonRadius = 0.2f, CartoonThreshold = 1.0f;
        Shader glossyShader, toonShader;
        int style = -1;
        public int Style { get { return style; } }

        FluidSim sim;
        Mesh mesh;
        Vector3[] verts;
        Color32[] cols;
        Vector2[] uv2s;
        int lastCount;
        RenderTexture rtFluid, rtFoam;
        Material splatMat, compMat;
        float scale = 1f;
        LiquidSkin skin;
        Color32 c0, c1, cDirty;
        UnityEngine.Rendering.CommandBuffer cb;

        public LiquidSkin Skin { get { return skin; } }

        public void Init(FluidSim s)
        {
            sim = s;
            splatMat = new Material(RenderUtil.FindShader("SandFlow/Splat"));
            glossyShader = RenderUtil.FindShader("SandFlow/LiquidComposite");
            toonShader = RenderUtil.FindShader("SandFlow/LiquidToon");
            compMat = new Material(glossyShader);

            int max = FluidSim.MaxParticles;
            verts = new Vector3[max * 4];
            cols = new Color32[max * 4];
            uv2s = new Vector2[max * 4];
            Vector2[] uvs = new Vector2[max * 4];
            int[] tris = new int[max * 6];
            for (int i = 0; i < max; i++)
            {
                int v = i * 4;
                uvs[v] = new Vector2(-1, -1); uvs[v + 1] = new Vector2(1, -1);
                uvs[v + 2] = new Vector2(1, 1); uvs[v + 3] = new Vector2(-1, 1);
                int t = i * 6;
                tris[t] = v; tris[t + 1] = v + 2; tris[t + 2] = v + 1;
                tris[t + 3] = v; tris[t + 4] = v + 3; tris[t + 5] = v + 2;
            }
            mesh = new Mesh();
            mesh.name = "FluidSplats";
            mesh.MarkDynamic();
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.uv2 = uv2s;
            mesh.colors32 = cols;
            mesh.triangles = tris;
            mesh.bounds = new Bounds(new Vector3(0.5f, 0.5f, 0f), new Vector3(4f, 4f, 4f));

            CreateTargets();
            RenderUtil.QuadObject("LiquidSurface", transform, 0f, 0f, FluidSim.WorldW, FluidSim.WorldH, compMat, RenderUtil.OrderLiquid);
            ApplySkin(LiquidSkins.All[0]);
        }

        void CreateTargets()
        {
            bool half = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf);
            RenderTextureFormat fmt = half ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.ARGB32;
            scale = half ? 1f : 0.2f;
            int h = Mathf.Clamp(Screen.height / 2, 400, 900);
            if (Screen.height < Screen.width) h = Mathf.Clamp(Screen.height * 3 / 4, 400, 900);
            int w = Mathf.RoundToInt(h * FluidSim.WorldW / FluidSim.WorldH);
            rtFluid = MakeRT(w, h, fmt);
            rtFoam = MakeRT(w, h, fmt);
            compMat.SetTexture("_FluidTex", rtFluid);
            compMat.SetTexture("_FoamTex", rtFoam);
            compMat.SetFloat("_Scale", scale);
            splatMat.SetFloat("_Scale", scale);
        }

        static RenderTexture MakeRT(int w, int h, RenderTextureFormat fmt)
        {
            RenderTexture rt = new RenderTexture(w, h, 0, fmt, RenderTextureReadWrite.Linear);
            rt.name = "SandFlowFluidRT";
            rt.filterMode = FilterMode.Bilinear;
            rt.wrapMode = TextureWrapMode.Clamp;
            rt.useMipMap = false;
            rt.Create();
            return rt;
        }

        public void SetStyle(int newStyle)
        {
            newStyle = Mathf.Clamp(newStyle, 0, 1);
            if (compMat == null || newStyle == style) return;
            style = newStyle;
            compMat.shader = style == StyleCartoon ? toonShader : glossyShader;
            blobRadius = style == StyleCartoon ? CartoonRadius : GlossyRadius;
            threshold = style == StyleCartoon ? CartoonThreshold : GlossyThreshold;
            compMat.SetTexture("_FluidTex", rtFluid);
            compMat.SetTexture("_FoamTex", rtFoam);
            compMat.SetFloat("_Scale", scale);
            if (skin != null) ApplySkin(skin);
        }

        public void ApplySkin(LiquidSkin s)
        {
            skin = s;
            if (style < 0) { SetStyle(SandFlow.Core.SaveSystem.Data.liquidStyle); return; } // SetStyle re-applies this skin
            c0 = LiquidSkins.LiquidColor(s, 0);
            c1 = LiquidSkins.LiquidColor(s, 1);
            cDirty = s.dirty;
            sim.sigma = s.sigma;
            sim.beta = s.beta;
            compMat.SetFloat("_Threshold", threshold);
            compMat.SetFloat("_DeepMul", s.deepMul);
            compMat.SetFloat("_Opacity", s.opacity);
            compMat.SetFloat("_Refraction", s.refraction);
            compMat.SetFloat("_Emission", s.emission);
            compMat.SetFloat("_Glow", s.glow);
            compMat.SetFloat("_Spec", s.spec);
            compMat.SetFloat("_Caustic", s.caustic);
            compMat.SetColor("_RimColor", s.rim);
            compMat.SetColor("_FoamColor", s.foam);
        }

        public Color ColorOf(int liquidId)
        {
            return LiquidSkins.LiquidColor(skin, liquidId);
        }

        void LateUpdate()
        {
            if (sim == null) return;
            if (!rtFluid.IsCreated()) rtFluid.Create();
            if (!rtFoam.IsCreated()) rtFoam.Create();

            int n = sim.Count;
            float rx = blobRadius / FluidSim.WorldW, ry = blobRadius / FluidSim.WorldH;
            float invW = 1f / FluidSim.WorldW, invH = 1f / FluidSim.WorldH;
            float time = Time.time;
            bool rainbow = skin.rainbow;
            float[] px = sim.px, py = sim.py, foam = sim.foam;
            for (int i = 0; i < n; i++)
            {
                float u = px[i] * invW, v = py[i] * invH;
                int b = i * 4;
                verts[b] = new Vector3(u - rx, v - ry, 0f);
                verts[b + 1] = new Vector3(u + rx, v - ry, 0f);
                verts[b + 2] = new Vector3(u + rx, v + ry, 0f);
                verts[b + 3] = new Vector3(u - rx, v + ry, 0f);
                Color32 c;
                if (sim.dirty[i]) c = cDirty;
                else if (sim.liquid[i] == 1) c = c1;
                else if (rainbow) c = Color.HSVToRGB(Mathf.Repeat(sim.pid[i] * 0.0037f + time * 0.05f, 1f), 0.62f, 1f);
                else c = c0;
                cols[b] = cols[b + 1] = cols[b + 2] = cols[b + 3] = c;
                Vector2 e = new Vector2(foam[i], 0f);
                uv2s[b] = uv2s[b + 1] = uv2s[b + 2] = uv2s[b + 3] = e;
            }
            for (int i = n; i < lastCount; i++)
            {
                int b = i * 4;
                verts[b] = verts[b + 1] = verts[b + 2] = verts[b + 3] = Vector3.zero;
            }
            lastCount = n;
            mesh.vertices = verts;
            mesh.colors32 = cols;
            mesh.uv2 = uv2s;

            // Splat into the offscreen targets with a command buffer executed immediately.
            // The render target is set before the projection, so Unity applies the platform RT flip
            // consistently and the composite quad can sample the RT with plain 0..1 UVs.
            if (cb == null) { cb = new UnityEngine.Rendering.CommandBuffer(); cb.name = "SandFlowFluidSplat"; }
            cb.Clear();
            Matrix4x4 proj = Matrix4x4.Ortho(0f, 1f, 0f, 1f, -1f, 1f);
            cb.SetRenderTarget(rtFluid);
            cb.SetViewProjectionMatrices(Matrix4x4.identity, proj);
            cb.ClearRenderTarget(false, true, new Color(0f, 0f, 0f, 0f));
            if (n > 0) cb.DrawMesh(mesh, Matrix4x4.identity, splatMat, 0, 0);
            cb.SetRenderTarget(rtFoam);
            cb.SetViewProjectionMatrices(Matrix4x4.identity, proj);
            cb.ClearRenderTarget(false, true, new Color(0f, 0f, 0f, 0f));
            if (n > 0) cb.DrawMesh(mesh, Matrix4x4.identity, splatMat, 0, 1);
            Graphics.ExecuteCommandBuffer(cb);
        }

        void OnDestroy()
        {
            if (rtFluid != null) rtFluid.Release();
            if (rtFoam != null) rtFoam.Release();
            if (cb != null) cb.Release();
        }
    }
}
