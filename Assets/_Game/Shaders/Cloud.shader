Shader "BayBay/Cloud"
{
    // Mây bán trong suốt; pass đầu ghi depth để các khối không chồng lộ lên nhau
    Properties { [HDR] _Color ("Color", Color) = (1.15,.55,.42,.9) _Shade ("Shade", Color) = (.30,.17,.42,1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Canyon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Color, _Shade;
        CBUFFER_END
        struct A { float4 pos : POSITION; float3 n : NORMAL; };
        struct V { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; };
        V vert(A i) { V o; o.w = TransformObjectToWorld(i.pos.xyz); o.pos = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); return o; }
        float4 fragDepth(V i) : SV_Target { return 0; }
        float4 frag(V i) : SV_Target
        {
            float d = dot(normalize(i.n), normalize(SunDir + float3(0,.6,0))) * .5 + .5;
            return float4(Atmos(lerp(_Shade.rgb, _Color.rgb, smoothstep(.3, .98, d)), i.w, 1), _Color.a);
        }
        ENDHLSL
        Pass { Tags { "LightMode"="SRPDefaultUnlit" } ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fragDepth
            ENDHLSL }
        Pass { Tags { "LightMode"="UniversalForward" } ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDHLSL }
    }
}
