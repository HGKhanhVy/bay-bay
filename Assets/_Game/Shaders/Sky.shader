Shader "BayBay/Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Canyon.hlsl"
            struct V { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float4 p : POSITION) { V o; o.pos = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            float4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d); float3 hz = Haze(d);
                float toSun = saturate(dot(d, SunDir)), up = saturate(d.y);
                float3 zenith = lerp(float3(.075, .06, .27), float3(.15, .08, .33), toSun);
                float3 c = lerp(hz, zenith, smoothstep(0, .42, up));
                c += float3(1, .45, .10) * pow(toSun, 18) * .55 + float3(1.6, 1.1, .45) * pow(toSun, 320);
                // Mây vệt kéo dài
                float2 uv = d.xz / (up + .12);
                float n = Noise(uv * float2(1.1, 2.6)) * .55 + Noise(uv * float2(2.7, 6.5) + 7) * .3 + Noise(uv * float2(6, 14) + 3) * .15;
                float cl = smoothstep(.52, .66, n) * smoothstep(.02, .16, up) * smoothstep(.95, .35, up);
                float3 cc = lerp(float3(.30, .12, .36), float3(1.1, .34, .22), smoothstep(.2, .95, toSun));
                return float4(lerp(c, cc, cl * .75), 1);
            }
            ENDHLSL
        }
    }
}
