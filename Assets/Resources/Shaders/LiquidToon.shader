// Cartoon liquid: smoothed metaball field, flat cel bands, dark outline, white top highlight. No refraction/foam/sparkles.
Shader "SandFlow/LiquidToon"
{
    Properties
    {
        _FluidTex ("Fluid", 2D) = "black" {}
        _FoamTex ("Foam", 2D) = "black" {}
        _Threshold ("Threshold", Float) = 1.0
        _Scale ("Scale", Float) = 1
        _DeepMul ("Deep", Float) = 0.55
        _Emission ("Emission", Float) = 0
        _Outline ("Outline Width", Float) = 1.1
        _Smooth ("Smooth Radius", Float) = 2.5
        _RimColor ("Rim", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            ZWrite Off Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _FluidTex; float4 _FluidTex_TexelSize;
            float _Threshold, _Scale, _DeepMul, _Emission, _Outline, _Smooth;
            float4 _RimColor;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            // blurred sample -> rounder, calmer surface (removes per-particle bumps)
            float4 SampleSmooth (float2 uv, float2 ts)
            {
                float4 s = tex2D(_FluidTex, uv) * 0.28;
                s += tex2D(_FluidTex, uv + float2( ts.x, 0)) * 0.12;
                s += tex2D(_FluidTex, uv + float2(-ts.x, 0)) * 0.12;
                s += tex2D(_FluidTex, uv + float2(0,  ts.y)) * 0.12;
                s += tex2D(_FluidTex, uv + float2(0, -ts.y)) * 0.12;
                s += tex2D(_FluidTex, uv + float2( ts.x,  ts.y) * 0.7) * 0.06;
                s += tex2D(_FluidTex, uv + float2(-ts.x,  ts.y) * 0.7) * 0.06;
                s += tex2D(_FluidTex, uv + float2( ts.x, -ts.y) * 0.7) * 0.06;
                s += tex2D(_FluidTex, uv + float2(-ts.x, -ts.y) * 0.7) * 0.06;
                return s;
            }

            float4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float inv = 1.0 / max(_Scale, 1e-4);
                float2 ts = _FluidTex_TexelSize.xy * _Smooth;
                float4 c = SampleSmooth(uv, ts);
                float d = c.a * inv;
                float th = _Threshold;

                float2 gs = _FluidTex_TexelSize.xy * (_Smooth + 1.5);
                float dl = SampleSmooth(uv - float2(gs.x, 0), ts).a * inv;
                float dr = SampleSmooth(uv + float2(gs.x, 0), ts).a * inv;
                float dd = SampleSmooth(uv - float2(0, gs.y), ts).a * inv;
                float du = SampleSmooth(uv + float2(0, gs.y), ts).a * inv;
                float2 grad = float2(dr - dl, du - dd);
                float2 gdir = grad / (length(grad) + 1e-4);

                float aa = max(fwidth(d) * 0.9, 0.01);
                float body = smoothstep(th - aa, th + aa, d);
                if (body < 0.003) discard;

                float3 col = c.rgb / max(c.a, 1e-4);
                float t = _Time.y;

                // flat cel bands: light rim zone, base, deeper core
                float3 light = lerp(col, float3(1, 1, 1), 0.28);
                float3 deep = lerp(col, col * _DeepMul, 0.6);
                float3 rgb = col;
                float inner = smoothstep(th + 3.2 - aa * 2.0, th + 3.2 + aa * 2.0, d);
                rgb = lerp(rgb, deep, inner * 0.55);

                // light band hugging the upper surface (surface on top => inward gradient points down)
                float up = saturate(-gdir.y);
                float nearEdge = 1.0 - smoothstep(th + 2.4 - aa, th + 2.4 + aa, d);
                rgb = lerp(rgb, light, nearEdge * step(0.35, up));

                // crisp white highlight stroke slightly inside the top edge
                float hl = smoothstep(th + _Outline + 0.35 - aa, th + _Outline + 0.35 + aa, d) *
                           (1.0 - smoothstep(th + _Outline + 1.0 - aa, th + _Outline + 1.0 + aa, d));
                float hlMask = smoothstep(0.55, 0.85, up) * smoothstep(-0.1, 0.4, -gdir.x + 0.3);
                rgb = lerp(rgb, lerp(_RimColor.rgb, float3(1, 1, 1), 0.7), hl * hlMask * 0.9);

                // emission (lava): calm slow pulse, no flicker
                rgb += col * _Emission * (0.7 + 0.3 * sin(t * 1.2)) * 0.6;

                // dark outline
                float outl = 1.0 - smoothstep(th + _Outline - aa, th + _Outline + aa, d);
                float3 lineCol = col * 0.42;
                rgb = lerp(rgb, lineCol, outl);

                return float4(rgb, body);
            }
            ENDCG
        }
    }
}
