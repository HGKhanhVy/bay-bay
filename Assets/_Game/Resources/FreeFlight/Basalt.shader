Shader "BayBay/FreeFlight/Caldera"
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
            float2 hash(float2 p)
            {
                float3 q=frac(p.xyx*float3(.1031,.103,.0973));
                q+=dot(q,q.yzx+33.33);
                return frac((q.xx+q.yz)*q.zy);
            }
            float cells(float2 p)
            {
                float2 id=floor(p), f=frac(p);
                float a=5,b=5;
                [unroll] for(int y=-1;y<=1;y++)
                [unroll] for(int x=-1;x<=1;x++)
                {
                    float2 d=float2(x,y);
                    float2 v=d+.18+.64*hash(id+d)-f;
                    float m=dot(v,v);b=min(b,max(a,m));a=min(a,m);
                }
                return sqrt(b)-sqrt(a);
            }
            float4 frag(V i):SV_Target
            {
                float t=_Time.y;
                float3 p=i.world;
                int k=(int)round(i.data.a*255);
                float3 c=pow(abs(i.data.rgb),2.2);
                if(k==1 || k==2){
                    float v=p.y+t*12;
                    float f=k==2 ? .48+.25*sin(p.x*2.2+sin(v*.42))+.27*sin(p.x*.9-p.z*1.3+v*.3)
                                : 1-smoothstep(.02,.18,cells(p.xz*.12+.12*sin(p.zx*.45+t*.8)+float2(t*.06,0)));
                    c=lerp(float3(1.25,.058,.003),float3(3.45,1.24,.028),saturate(f));
                    c*=.96+.09*sin(p.z*.7+t*3);
                }
                if(k==3)c=c*3+.08;
                if(k==4)c*=.91+.18*hash(floor(p.xz*1.8)).x;
                float dist=length(p-_WorldSpaceCameraPos);
                float fog=smoothstep(175,870,dist)*.88;
                float3 haze=lerp(float3(.98,.28,.135),float3(.55,.19,.32),smoothstep(0,205,p.y));
                c=lerp(c,haze,max(fog,.45*(1-smoothstep(0,74,p.y))));
                return float4(c,1);
            }
            ENDHLSL
        }
    }
}
