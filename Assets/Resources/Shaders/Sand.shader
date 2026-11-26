// Sand/rock grid renderer. _MainTex: r = sand, g = rock, b = wetness, a = original sand mask.
// _Mode 0 = front sand layer (above liquid), 1 = dug back wall (below liquid).
Shader "SandFlow/Sand"
{
    Properties
    {
        _MainTex ("Grid", 2D) = "black" {}
        _Mode ("Mode", Float) = 0
        _SandA ("Sand A", Color) = (0.97, 0.82, 0.55, 1)
        _SandB ("Sand B", Color) = (0.92, 0.70, 0.45, 1)
        _SandC ("Sand C", Color) = (0.84, 0.58, 0.40, 1)
        _BackColor ("Back", Color) = (0.50, 0.34, 0.26, 1)
        _RockA ("Rock A", Color) = (0.40, 0.43, 0.54, 1)
        _RockB ("Rock B", Color) = (0.60, 0.64, 0.74, 1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        ZWrite Off Cull Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex; float4 _MainTex_TexelSize;
            float _Mode;
            float4 _SandA, _SandB, _SandC, _BackColor, _RockA, _RockB;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            float hash12 (float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            float vnoise (float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash12(i);
                float b = hash12(i + float2(1, 0));
                float c = hash12(i + float2(0, 1));
                float d = hash12(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float solidAt (float2 uv)
            {
                float4 c = tex2D(_MainTex, uv);
                return max(c.r, c.g);
            }

            float ring (float2 uv, float2 ts, float r)
            {
                float s = solidAt(uv + float2(ts.x * r, 0)) + solidAt(uv - float2(ts.x * r, 0)) +
                          solidAt(uv + float2(0, ts.y * r)) + solidAt(uv - float2(0, ts.y * r)) +
                          solidAt(uv + ts * r * 0.7) + solidAt(uv - ts * r * 0.7) +
                          solidAt(uv + float2(ts.x, -ts.y) * r * 0.7) + solidAt(uv + float2(-ts.x, ts.y) * r * 0.7);
                return s * 0.125;
            }

            float4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float2 ts = _MainTex_TexelSize.xy;
                float2 wp = uv * float2(9.0, 16.0);
                float4 g = tex2D(_MainTex, uv);

                if (_Mode > 0.5)
                {
                    float ma = smoothstep(0.3, 0.7, g.a);
                    if (ma < 0.002) discard;
                    float nb = vnoise(wp * 6.0) * 0.6 + vnoise(wp * 17.0) * 0.4;
                    float3 bc = _BackColor.rgb * (0.82 + nb * 0.3);
                    float stripes = sin(wp.y * 5.5 + vnoise(wp * 3.0) * 2.5);
                    bc *= 0.95 + 0.05 * stripes;
                    float occ = ring(uv, ts, 3.0) * 0.6 + ring(uv, ts, 7.0) * 0.4;
                    bc *= 1.0 - occ * 0.4;
                    float sh = solidAt(uv + float2(-ts.x * 2.5, ts.y * 3.5));
                    bc *= 1.0 - sh * 0.3;
                    return float4(bc, ma);
                }

                float sand = g.r;
                float rock = g.g;
                float solid = max(sand, rock);
                float aa = max(fwidth(solid) * 0.8, 0.03);
                float m = smoothstep(0.5 - aa, 0.5 + aa, solid);
                float shs = solidAt(uv + float2(-ts.x * 1.5, ts.y * 2.0));

                // drop shadow cast down-right onto the liquid / back wall (applied at the end so that
                // all gradient-based sampling happens in uniform control flow)
                float dropSh = smoothstep(0.2, 0.9, shs) * 0.35;

                float gx = solidAt(uv + float2(ts.x, 0)) - solidAt(uv - float2(ts.x, 0));
                float gy = solidAt(uv + float2(0, ts.y)) - solidAt(uv - float2(0, ts.y));
                float2 grad = float2(gx, gy);
                float e = ring(uv, ts, 2.5);
                float inner = smoothstep(0.55, 1.0, e);
                float hl = saturate(dot(grad, float2(0.55, -0.8)) * 1.6);
                float dk = saturate(dot(grad, float2(-0.55, 0.8)) * 1.6);

                // sand: strata + grain
                float n1 = vnoise(wp * 3.0);
                float n2 = vnoise(wp * 11.0);
                float strata = sin(wp.y * 5.5 + n1 * 2.5 + sin(wp.x * 0.9) * 0.8);
                float3 sc = lerp(_SandA.rgb, _SandB.rgb, smoothstep(-0.4, 0.4, strata));
                float band2 = smoothstep(0.82, 0.97, sin(wp.y * 1.9 + n1 * 1.5 + 1.3));
                sc = lerp(sc, _SandC.rgb, band2 * 0.7);
                float grain = hash12(floor(uv * _MainTex_TexelSize.zw * 3.0));
                sc *= 0.93 + grain * 0.11 + (n2 - 0.5) * 0.08;
                sc += step(0.985, grain) * 0.12;
                sc = lerp(sc, sc * float3(0.62, 0.52, 0.45), saturate(g.b) * 0.85);
                sc = sc * lerp(0.72, 1.0, inner) + hl * 0.22 * (1.0 - inner) - dk * 0.08;
                float outline = 1.0 - smoothstep(0.5, 0.62, solid);
                sc = lerp(sc, sc * 0.55, outline * 0.8);

                // rock: stylized stone with cracks and outline
                float3 rc = lerp(_RockA.rgb, _RockB.rgb, vnoise(wp * 2.2) * 0.7 + vnoise(wp * 7.0) * 0.3);
                float crack = smoothstep(0.05, 0.0, abs(vnoise(wp * 3.5) - 0.5));
                rc *= 1.0 - crack * 0.35;
                rc = rc * lerp(0.75, 1.0, inner) + hl * 0.3 * (1.0 - inner) - dk * 0.08;
                float rockEdge = 1.0 - smoothstep(0.5, 0.72, rock);
                rc = lerp(rc, _RockA.rgb * 0.35, rockEdge * 0.9);

                float rw = saturate((rock - sand) * 3.0 + 0.5);
                float3 col = lerp(sc, rc, rw);
                if (m < 0.002)
                {
                    if (dropSh < 0.003) discard;
                    return float4(0.15, 0.08, 0.05, dropSh);
                }
                return float4(col, m);
            }
            ENDCG
        }
    }
}
