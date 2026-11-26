// Metaball composite: thresholds the splatted density field and shades it as glossy liquid.
Shader "SandFlow/LiquidComposite"
{
    Properties
    {
        _FluidTex ("Fluid", 2D) = "black" {}
        _FoamTex ("Foam", 2D) = "black" {}
        _Threshold ("Threshold", Float) = 0.55
        _Scale ("Scale", Float) = 1
        _DeepMul ("Deep", Float) = 0.55
        _Opacity ("Opacity", Float) = 0.75
        _Refraction ("Refraction", Float) = 0.025
        _Emission ("Emission", Float) = 0
        _Glow ("Glow", Float) = 0.25
        _Spec ("Spec", Float) = 1
        _Caustic ("Caustic", Float) = 1
        _RimColor ("Rim", Color) = (1,1,1,1)
        _FoamColor ("Foam", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        GrabPass { "_SFGrab" }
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
            sampler2D _FoamTex;
            sampler2D _SFGrab;
            float _Threshold, _Scale, _DeepMul, _Opacity, _Refraction, _Emission, _Glow, _Spec, _Caustic;
            float4 _RimColor, _FoamColor;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 grab : TEXCOORD1; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.grab = ComputeGrabScreenPos(o.pos);
                return o;
            }

            float hash12 (float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            float4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float inv = 1.0 / max(_Scale, 1e-4);
                float4 c = tex2D(_FluidTex, uv);
                float d = c.a * inv;
                float th = _Threshold;
                float2 ts = _FluidTex_TexelSize.xy * 1.5;
                float dl = tex2D(_FluidTex, uv - float2(ts.x, 0)).a * inv;
                float dr = tex2D(_FluidTex, uv + float2(ts.x, 0)).a * inv;
                float dd = tex2D(_FluidTex, uv - float2(0, ts.y)).a * inv;
                float du = tex2D(_FluidTex, uv + float2(0, ts.y)).a * inv;
                float2 grad = float2(dr - dl, du - dd);
                float2 gdir = grad / (length(grad) + 1e-4);

                float aa = max(fwidth(d) * 0.8, 0.015);
                float body = smoothstep(th - aa, th + aa, d);

                float3 col = c.rgb / max(c.a, 1e-4);
                float depth = saturate((d - th) / 2.2);
                float3 n = normalize(float3(-grad * 0.9, 1.0));

                // fake refraction of whatever is behind the liquid
                float2 guv = i.grab.xy / i.grab.w;
                float3 bg = tex2D(_SFGrab, guv + n.xy * _Refraction).rgb;

                float t = _Time.y;
                float2 wp = uv * float2(9.0, 16.0);

                float3 shallow = lerp(col, float3(1, 1, 1), 0.18);
                float3 deep = col * _DeepMul;
                float3 liq = lerp(shallow, deep, smoothstep(0.0, 1.0, depth));
                float op = saturate(_Opacity + depth * 0.35);
                float3 rgb = lerp(bg * lerp(float3(1, 1, 1), col, 0.55), liq, op);

                // animated caustics
                float cs = sin(wp.x * 2.7 + t * 1.6 + sin(wp.y * 2.1 + t * 0.9) * 1.4) *
                           sin(wp.y * 3.1 - t * 1.2 + sin(wp.x * 1.9 - t * 0.6) * 1.3);
                cs = pow(saturate(cs), 3.0) * _Caustic * (0.15 + 0.35 * depth);
                rgb += cs * lerp(col, float3(1, 1, 1), 0.6) * 0.5;

                // rim light on edges facing the light, soft shade on the opposite side
                float rim = 1.0 - smoothstep(th, th + 0.9, d);
                float lit = saturate(dot(gdir, float2(0.6, -0.8)));
                rgb += _RimColor.rgb * rim * (0.16 + 0.5 * lit);
                float shade = saturate(dot(gdir, float2(-0.6, 0.8))) * rim;
                rgb *= 1.0 - shade * 0.22;

                // glossy specular
                float3 L = normalize(float3(-0.45, 0.6, 0.65));
                float3 Hv = normalize(L + float3(0, 0, 1));
                float spec = pow(saturate(dot(n, Hv)), 48.0) * _Spec;
                rgb += spec * 0.9;

                // sparkles
                float hs = hash12(floor(wp * 9.0));
                float sp = step(0.975, hs) * pow(saturate(sin(t * 2.5 + hs * 80.0)), 12.0);
                rgb += sp * 0.8 * (1.0 - depth * 0.5) * _Spec;

                // foam where particles move fast
                float foam = saturate(tex2D(_FoamTex, uv).r / max(c.a, 1e-3) * 1.4);
                rgb = lerp(rgb, _FoamColor.rgb, foam * 0.75);

                // emission (lava)
                float pulse = 0.75 + 0.25 * sin(t * 2.0 + wp.y * 1.3 + wp.x * 0.7);
                rgb += col * _Emission * pulse * (0.4 + 0.6 * depth);

                // soft outer glow
                float glow = (1.0 - body) * smoothstep(0.03, th, d) * _Glow;
                float3 glowCol = lerp(col, float3(1, 1, 1), 0.3) * (1.0 + _Emission);
                float a = saturate(body + glow);
                if (a < 0.003) discard;
                float3 outc = (rgb * body + glowCol * glow) / max(a, 1e-4);
                return float4(outc, a);
            }
            ENDCG
        }
    }
}
