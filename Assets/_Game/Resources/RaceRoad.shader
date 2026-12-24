Shader "BayBay/RaceRoad"
{
    // Mặt đường đua: nền tối trong, vạch sáng, mũi tên báo cua. _Pad = 1: dải tăng tốc
    Properties { _Pad ("Pad", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-20" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../Shaders/Canyon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Pad;
            CBUFFER_END
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; float4 col : COLOR; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 col : COLOR; float3 w : TEXCOORD1; };
            V vert(A i) { V o; o.w = TransformObjectToWorld(i.pos.xyz); o.pos = TransformWorldToHClip(o.w); o.uv = i.uv; o.col = i.col; return o; }
            float Band(float x, float c, float w) { float f = fwidth(x) + 1e-4; return saturate((w - abs(x - c)) / f + .5); }
            float4 frag(V i) : SV_Target
            {
                float x = i.uv.x * 2 - 1, s = i.uv.y, far = saturate(1 - length(i.w - _WorldSpaceCameraPos) / 520);
                if (_Pad > .5)
                {
                    float t = frac((s + abs(x) * 5 - _Time.y * 26) / 8.6667);
                    float a = smoothstep(.45, .6, t) * smoothstep(1, .9, t) * step(abs(x), .95) + Band(abs(x), .97, .03);
                    return float4(float3(1, .62, .12) * 2.2, saturate(a * .9 + .18) * (.25 + .75 * far));
                }
                float3 c = lerp(float3(.045, .03, .12), float3(.09, .055, .2), step(.5, frac(s / 24)));
                float a = .8, lane = Band(abs(x), .33, .006) * step(frac(s / 16), .5) * far, edge = Band(abs(x), .965, .02);
                c = lerp(c, float3(.75, .7, 1), lane * .55);
                c += float3(.35, .75, 1.3) * edge;
                // Mũi tên báo khúc cua, chạy về phía phải bẻ lái
                float b = i.col.r * 2 - 1, amt = smoothstep(.35, .6, abs(b));
                float u = x * sign(b) * 24, k = frac((u - abs(frac(s / 12) - .5) * 9 - _Time.y * 14) / 12);
                c = lerp(c, float3(1.6, .45, .1), amt * smoothstep(.55, .62, k) * smoothstep(.95, .88, k) * step(.5, abs(x)) * step(abs(x), .93) * .9 * far);
                // Vạch xuất phát
                float ck = step(.5, frac(i.uv.x * 12 + .5 * step(.5, frac(s / 5)))), on = step(s, 10);
                c = lerp(c, ck.xxx * 1.1, on); a = lerp(a, .95, on);
                return float4(Atmos(c, i.w, .8), a);
            }
            ENDHLSL
        }
    }
}
