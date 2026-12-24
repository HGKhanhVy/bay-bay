Shader "BayBay/Glow"
{
    // Hiệu ứng phát sáng/khói. _Mode: 0 đốm tròn, 1 vòng, 2 vệt dài, 3 bong bóng khiên
    Properties
    {
        [HDR] _Color ("Color", Color) = (1,1,1,1)
        _Mode ("Mode", Float) = 0
        _Boost ("Boost", Float) = 2
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Dst blend", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha [_Dst]
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Color; float _Mode; float _Boost; float _Dst;
            CBUFFER_END
            struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float4 col : COLOR; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 col : COLOR; float3 n : TEXCOORD1; float3 w : TEXCOORD2; };
            V vert(A i)
            {
                V o; o.w = TransformObjectToWorld(i.pos.xyz); o.pos = TransformWorldToHClip(o.w);
                o.uv = i.uv; o.n = TransformObjectToWorldNormal(i.n);
                o.col = _Mode == 1 || _Mode == 3 ? 1 : i.col; // mesh thường không có vertex color
                return o;
            }
            float4 frag(V i) : SV_Target
            {
                float r = length(i.uv - .5) * 2, a;
                if (_Mode < .5) a = pow(saturate(1 - r), 1.6);
                else if (_Mode < 1.5) a = smoothstep(.86, .95, r) * smoothstep(1, .97, r) + smoothstep(.2, 1, r) * step(r, .97) * .22;
                else if (_Mode < 2.5) a = pow(saturate(1 - abs(i.uv.y - .5) * 2), 1.5);
                else a = pow(saturate(1 - abs(dot(normalize(i.n), normalize(_WorldSpaceCameraPos - i.w)))), 3) * .75 + .02;
                float4 c = _Color * i.col;
                return float4(c.rgb * _Boost, saturate(c.a * a));
            }
            ENDHLSL
        }
    }
}
