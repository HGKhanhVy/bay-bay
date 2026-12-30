Shader "BayBay/FreeFlight/PolarIce"
{
    SubShader
    {
        Tags {"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline"}
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float4 data:COLOR;};
            V vert(float4 p:POSITION,float4 c:COLOR)
            {
                V o; o.world=TransformObjectToWorld(p.xyz);
                o.pos=TransformWorldToHClip(o.world);o.data=c;return o;
            }
            float4 frag(V i):SV_Target
            {
                float3 p=i.world;
                float3 view=_WorldSpaceCameraPos-p;
                float3 n=normalize(cross(ddy(p),ddx(p)));
                float rim=pow(1-saturate(abs(dot(normalize(view),n))),3);
                float3 albedo=pow(abs(i.data.rgb),2.2);
                float kind=round(i.data.a*255);
                float t=_Time.y;
                float f=sin(p.x*.32+p.y*.52+p.z*.14+t*.65)+sin(p.y*.58-p.z*.43-t*.38);
                float aura=(1-smoothstep(27,163,length(p.xz)))*(1-smoothstep(0,58,abs(p.y-137)));
                if(kind==1 || kind==4)
                {
                    albedo+=float3(.028,.32,.44)*(rim+.26*smoothstep(1.4,2,f)+aura*.67);
                    albedo+=float3(.38,.71,1)*pow(saturate(dot(reflect(-normalize(view),n),normalize(float3(.35,.45,1)))),18);
                }
                if(kind==0) albedo+=float3(.01,.05,.07)*smoothstep(1.74,2,f);
                if(kind==3) albedo*=2.2+1.12*sin(t*5);
                float3 mist=float3(.035,.91,1);
                albedo=lerp(albedo,mist,.21*aura);
                float fog=smoothstep(198,940,length(view));
                return float4(lerp(albedo,float3(.38,.65,1),fog*.74),1);
            }
            ENDHLSL
        }
    }
}
