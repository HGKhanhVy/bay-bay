Shader "BayBay/Toon"
{
    // Kim loại kiểu hoạt hình: 2 mảng sáng, viền sáng, điểm bóng gọn
    Properties
    {
        _BaseColor ("Base", Color) = (1,1,1,1)
        _Spec ("Specular", Range(0,2)) = .5
        _Gloss ("Gloss", Range(4,200)) = 50
        [HDR] _Emission ("Emission", Color) = (0,0,0,1)
        [HideInInspector] _Phase ("Phase shift", Float) = 0
        _Fog ("Fog strength", Range(0,1)) = .7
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
                float4 _BaseColor, _Emission; float _Spec, _Gloss, _Fog, _Phase;
            CBUFFER_END
            struct A { float4 pos : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.w = TransformObjectToWorld(i.pos.xyz); o.pos = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); return o; }
            float4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n + 1e-5), v = normalize(_WorldSpaceCameraPos - i.w);
                // Đèn chính đặt cao hơn mặt trời thật để thấy rõ hình khối khi bay ngược nắng
                float3 L = normalize(float3(.55, .75, -.25));
                float ndl = dot(n, L), band = smoothstep(-.04, .06, ndl) * .55 + smoothstep(.55, .66, ndl) * .35;
                float3 light = lerp(float3(.20, .16, .34), float3(.42, .38, .62), n.y * .5 + .5);
                light += float3(1.0, .80, .66) * band + float3(.34, .32, .38) * saturate(dot(n, v));
                light += float3(1.0, .34, .10) * smoothstep(.1, .6, dot(n, SunDir)) * .7;
                float3 c = _BaseColor.rgb * light;
                c += _Spec * float3(1, .9, .8) * smoothstep(.4, .6, pow(saturate(dot(n, normalize(L + v))), _Gloss));
                c += pow(saturate(1 - dot(n, v)), 4) * float3(.9, .45, .35) * .35;
                c = Atmos(c, i.w, _Fog) + _Emission.rgb;
                if (_Phase > .001)
                {
                    float scan = frac(i.w.y*.72 - _Time.y*1.7);
                    float cell = frac(dot(floor(i.pos.xy/3),float2(.75487,.56984)));
                    clip(cell - _Phase*.52);
                    float rim = pow(1-saturate(dot(n,v)),2);
                    c = lerp(c, float3(.24,.08,.5)*(.3+scan) + float3(.76,.31,1.6)*(rim+step(.94,scan)),_Phase);
                }
                return float4(c, 1);
            }
            ENDHLSL
        }
    }
}
