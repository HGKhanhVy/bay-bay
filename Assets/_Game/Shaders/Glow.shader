Shader "BayBay/Glow"
{
    // Hiệu ứng phát sáng/khói. _Mode: 0 đốm tròn, 1 vòng, 2 vệt dài, 3 bong bóng khiên
    Properties
    {
        [HDR] _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Atlas", 2D) = "white" {}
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
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float4 col : COLOR; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 col : COLOR; float3 n : TEXCOORD1; float3 w : TEXCOORD2; };
            V vert(A i)
            {
                V o; o.w = TransformObjectToWorld(i.pos.xyz); o.pos = TransformWorldToHClip(o.w);
                o.uv = i.uv; o.n = TransformObjectToWorldNormal(i.n);
                o.col = _Mode == 0 || _Mode == 2 || _Mode == 5 ? i.col : 1; // mesh thường không có vertex color
                return o;
            }
            float4 frag(V i) : SV_Target
            {
                float r = length(i.uv - .5) * 2, a;
                if (_Mode == 5) {
                    float4 fire = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                    return float4(fire.rgb*i.col.rgb*1.6, fire.a*i.col.a);
                }
                if (_Mode == 4) {
                    float angle = atan2(i.uv.y-.5,i.uv.x-.5);
                    float dash = step(.28,frac(angle*3.82+_Time.y*.8));
                    a = smoothstep(.84,.93,r)*(1-smoothstep(.95,.99,r))*dash;
                    a += .7*(1-smoothstep(.01,.035,abs(r-.69)));
                }
                else if (_Mode < .5) a = pow(saturate(1 - r), 1.6);
                else if (_Mode < 1.5) a = smoothstep(.86, .95, r) * smoothstep(1, .97, r) + smoothstep(.2, 1, r) * step(r, .97) * .22;
                else if (_Mode < 2.5) a = pow(saturate(1 - abs(i.uv.y - .5) * 2), 1.5);
                else {
                    float edge = 1 - abs(dot(normalize(i.n),normalize(_WorldSpaceCameraPos-i.w)));
                    float2 p=i.uv*float2(40,20);
                    float2 cell=float2(1,1.73205);
                    float2 u=frac(p/cell)*cell-cell*.5, v=frac(p/cell+.5)*cell-cell*.5;
                    float2 h=abs(dot(u,u)<dot(v,v)?u:v);
                    float hex=max(h.x,dot(h,float2(.5,.866)));
                    float band=pow(saturate(1-abs(frac(i.uv.y-_Time.y*.35)-.5)*10),2);
                    a=pow(saturate(edge),3)*.5 + smoothstep(.445,.49,hex)*(.08+.24*band+edge*.2)+.012;
                }
                float4 c = _Color * i.col;
                return float4(c.rgb * _Boost, saturate(c.a * a));
            }
            ENDHLSL
        }
    }
}
