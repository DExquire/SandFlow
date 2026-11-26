// Splats fluid particles as soft radial blobs into an offscreen RenderTexture.
// Pass 0: rgb = sum(color * w), a = sum(w)  (density)
// Pass 1: r = sum(foam * w)
Shader "SandFlow/Splat"
{
    Properties
    {
        _Scale ("Scale", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest Always
        Blend One One

        CGINCLUDE
        #include "UnityCG.cginc"
        float _Scale;
        struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; };
        struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float2 extra : TEXCOORD1; };
        v2f vert (appdata v)
        {
            v2f o;
            o.pos = UnityObjectToClipPos(v.vertex);
            o.color = v.color;
            o.uv = v.uv;
            o.extra = v.uv2;
            return o;
        }
        float kernel (float2 uv)
        {
            float w = saturate(1.0 - dot(uv, uv));
            return w * w * _Scale;
        }
        ENDCG

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragColor
            float4 fragColor (v2f i) : SV_Target
            {
                float w = kernel(i.uv);
                return float4(i.color.rgb * w, w);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragFoam
            float4 fragFoam (v2f i) : SV_Target
            {
                float w = kernel(i.uv);
                return float4(i.extra.x * w, i.extra.y * w, 0, 0);
            }
            ENDCG
        }
    }
}
