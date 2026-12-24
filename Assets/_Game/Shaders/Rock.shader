Shader "BayBay/Rock"
{
    // Đá hẻm núi: mặt khuất tím sẫm, mặt đón nắng đỏ cam, chìm dần vào sương
    Properties
    {
        [HDR] _Lit ("Sunlit", Color) = (.85, .15, .055, 1)
        _Shade ("Shade", Color) = (.075, .042, .105, 1)
        _Top ("Top", Color) = (.17, .12, .27, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Canyon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Lit, _Shade, _Top;
            CBUFFER_END
            struct A { float4 pos : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.w = TransformObjectToWorld(i.pos.xyz); o.pos = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); return o; }
            float4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n), v = normalize(_WorldSpaceCameraPos - i.w);
                float ndl = dot(n, SunDir), side = abs(n.x) > abs(n.z) ? i.w.z : i.w.x;
                float tex = Noise(float2(side * .13, i.w.y * .06)) * .6 + Noise(float2(side * .5, i.w.y * .16)) * .4;
                float3 c = lerp(_Shade.rgb, _Top.rgb, smoothstep(.15, .8, n.y));
                c += float3(.05, .018, .03) * saturate(n.z * .6 + .4);           // tách khối giữa các mặt khuất
                c *= .72 + .6 * smoothstep(.3, .7, tex);
                float lit = smoothstep(.02, .55, ndl) * (.35 + .95 * tex);
                c = lerp(c, _Lit.rgb, lit * .72);
                float rim = pow(saturate(1 - dot(n, v)), 3) * saturate(dot(-v, SunDir) * .5 + .5);
                c += _Lit.rgb * rim * .28;
                return float4(Atmos(c, i.w, 1), 1);
            }
            ENDHLSL
        }
    }
}
