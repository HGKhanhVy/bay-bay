Shader "BayBay/BossToon"
{
    // Như BayBay/Toon nhưng có texture (alpha = vùng phát sáng) và nét viền đen kiểu truyện tranh. Vertex color giữ pháp tuyến mượt cho nét viền.
    Properties
    {
        _BaseMap ("Texture (A = glow)", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _Spec ("Specular", Range(0,2)) = .15
        _Gloss ("Gloss", Range(4,200)) = 40
        _Glow ("Glow strength", Range(0,6)) = 1.8
        _Flash ("Hit flash", Range(0,1)) = 0
        _Ink ("Outline width (px)", Range(0,6)) = 1.6
        _Fog ("Fog strength", Range(0,1)) = .35
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Canyon.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _BaseColor; float _Spec, _Gloss, _Glow, _Flash, _Ink, _Fog;
        CBUFFER_END
        struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float4 smooth : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; };
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.w = TransformObjectToWorld(i.pos.xyz); o.pos = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; return o; }
            float4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n + 1e-5), v = normalize(_WorldSpaceCameraPos - i.w);
                float4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                float3 L = normalize(float3(.55, .75, -.25));
                float ndl = dot(n, L), band = smoothstep(-.04, .06, ndl) * .55 + smoothstep(.55, .66, ndl) * .35;
                float3 light = lerp(float3(.22, .20, .32), float3(.42, .40, .56), n.y * .5 + .5);
                light += float3(1.0, .88, .78) * band + float3(.34, .33, .37) * saturate(dot(n, v));
                light += float3(1.0, .34, .10) * smoothstep(.1, .6, dot(n, SunDir)) * .35;
                float3 c = t.rgb * _BaseColor.rgb * light;
                c += _Spec * float3(1, .9, .8) * smoothstep(.4, .6, pow(saturate(dot(n, normalize(L + v))), _Gloss)) * (1 - t.a);
                c = lerp(c, t.rgb * _Glow, t.a);
                c = lerp(c, float3(1.6, 1.3, 1.1), _Flash);
                return float4(Atmos(c, i.w, _Fog * (1 - t.a * .6)), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Outline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); o.uv = i.uv;
                o.w = TransformObjectToWorld(i.pos.xyz); o.n = TransformObjectToWorldNormal(i.smooth.xyz * 2 - 1);
                // Độ dày theo pixel, giới hạn theo mét để không phình khi nhìn từ xa
                float d = distance(o.w, _WorldSpaceCameraPos), px = 2 * d / (abs(UNITY_MATRIX_P._m11) * _ScreenParams.y);
                o.w += o.n * min(px * _Ink, .22); o.pos = TransformWorldToHClip(o.w); return o;
            }
            float4 frag(V i) : SV_Target { return float4(Atmos(float3(.012, .012, .022), i.w, _Fog), 1); }
            ENDHLSL
        }
    }
}
