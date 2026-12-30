Shader "BayBay/FreeFlight/Daylight"
{
    Properties { _MainTex("Daybreak",2D)="white"{} }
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
                // Wrap the horizon. Crossfade into a planar cloud deck near the nadir.
                float u=atan2(d.x,d.z)/6.2831853+.5;
                float v=clamp(.925+d.y*.89,.02,.994);
                float3 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,float2(u,v)).rgb;
                float3 seam=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,float2(.07,v)).rgb;
                c=lerp(c,seam,smoothstep(.41,.498,abs(u-.5)));
                float3 below=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,float2(.5,.415)+d.xz*float2(.49,.43)).rgb;
                c=lerp(c,below,smoothstep(.37,.72,-d.y));
                float3 high=lerp(float3(.36,.62,1),float3(.035,.26,.77),smoothstep(.02,.79,d.y));
                float sun=saturate(dot(d,normalize(float3(.54,.1,1))));
                high+=float3(1,.59,.26)*(.46*pow(sun,33)+.46*pow(sun,550)+.9*smoothstep(.99945,.9998,sun));
                c=lerp(c,high,smoothstep(.023,.085,d.y));
                return float4(c,1);
            }
            ENDHLSL
        }
    }
}
