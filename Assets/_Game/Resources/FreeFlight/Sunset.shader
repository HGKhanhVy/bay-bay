Shader "BayBay/FreeFlight/Sunset"
{
    Properties { _MainTex("Sunset",2D)="white"{} }
    SubShader
    {
        Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline"}
        Pass
        {
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            struct V {float4 pos:SV_POSITION;float3 dir:TEXCOORD0;};
            V vert(float4 p:POSITION){V o;o.pos=TransformObjectToHClip(p.xyz);o.dir=p.xyz;return o;}
            float4 frag(V i):SV_Target
            {
                float3 d=normalize(i.dir);
                float u=atan2(d.x,d.z)/6.2831853+.5;
                float v=clamp(.865+d.y*.98,.015,.995);
                float3 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,float2(u,v)).rgb;
                // Join the two ends of the panoramic painting behind the volcano.
                float3 seam=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,float2(.045,v)).rgb;
                c=lerp(c,seam,smoothstep(.425,.499,abs(u-.5)));
                float3 low=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,float2(.5+.48*d.x,.05)).rgb;
                c=lerp(c,low,smoothstep(.73,.94,-d.y));
                c=lerp(c,float3(.43,.145,.16),smoothstep(.87,1,-d.y));
                c=lerp(c,float3(.062,.036,.19),smoothstep(.077,.53,d.y));
                return float4(c,1);
            }
            ENDHLSL
        }
    }
}
