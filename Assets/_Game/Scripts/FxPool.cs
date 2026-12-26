using UnityEngine;
using System.Collections.Generic;

namespace BayBay
{
    public partial class Fx
    {
        enum Shape { Ring, Pulse, Beam, Marker, Halo, Gate, Wave }
        sealed class Effect
        {
            public Renderer renderer;
            public Transform node, follow, end;
            public LineRenderer line;
            public Shape shape;
            public Color tint;
            public float elapsed,duration,size,spin;
            public bool active;
        }
        readonly List<Effect> pool=new();
        MaterialPropertyBlock properties;
        Material bubble,marker,fire;
        Mesh quad,sphere;
        Camera eye;
        ParticleSystem cinders,blast;
        static readonly int TintId=Shader.PropertyToID("_Color");
        static Mesh Geometry(PrimitiveType type)
        {
            var primitive=GameObject.CreatePrimitive(type);
            primitive.SetActive(false);
            Mesh mesh=primitive.GetComponent<MeshFilter>().sharedMesh;
            Destroy(primitive); return mesh;
        }
        static readonly System.Random variation=new();
        static float Sample(float low,float high)=>Mathf.Lerp(low,high,(float)variation.NextDouble());
        static Vector3 Scatter()=>new Vector3(Sample(-1,1),Sample(-1,1),Sample(-1,1)).normalized;
        void Prepare()
        {
            properties=new MaterialPropertyBlock();
            eye=Camera.main;
            quad=Geometry(PrimitiveType.Quad); sphere=Geometry(PrimitiveType.Sphere);
            bubble=new Material(cfg.fxGlow); bubble.SetFloat("_Mode",3);
            marker=new Material(cfg.fxRing); marker.SetFloat("_Mode",4);
            fire=new Material(cfg.fxSmoke); fire.SetFloat("_Mode",5);
            fire.mainTexture=Resources.Load<Texture2D>("BlastAtlas");
            blast=Create("Fireball",fire,.4f,1.2f);
            var sheet=blast.textureSheetAnimation;
            sheet.enabled=true; sheet.numTilesX=sheet.numTilesY=4;
            sheet.frameOverTime=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,0,1,.999f));
            cinders=Create("Sparks",cfg.fxGlow,1,0);
            var pr=cinders.GetComponent<ParticleSystemRenderer>();
            pr.renderMode=ParticleSystemRenderMode.Stretch; pr.velocityScale=.07f; pr.lengthScale=2;
            var main=cinders.main; main.gravityModifier=.9f;
            foreach(Shape s in System.Enum.GetValues(typeof(Shape)))
                for(int i=0;i<(s==Shape.Beam?8:4);i++) Allocate(s);
        }
        void OnDestroy(){Destroy(bubble);Destroy(marker);Destroy(fire);}
        static MeshRenderer MeshNode(Transform parent,string name,Mesh mesh,Material mat)
        {
            var t=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer)).transform;
            t.SetParent(parent,false); t.GetComponent<MeshFilter>().sharedMesh=mesh;
            var r=t.GetComponent<MeshRenderer>(); r.sharedMaterial=mat;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; return r;
        }
        void Paint(Renderer r,Color c)
        {
            properties.SetColor(TintId,c);
            r.SetPropertyBlock(properties);
        }
        Effect Allocate(Shape shape)
        {
            var e=new Effect{shape=shape};
            if(shape is Shape.Beam or Shape.Wave)
            {
                var lr=new GameObject(shape.ToString()).AddComponent<LineRenderer>();
                lr.transform.SetParent(transform,false); lr.sharedMaterial=cfg.fxLine; lr.positionCount=2;
                lr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                if(shape==Shape.Wave)
                {
                    lr.loop=true; lr.useWorldSpace=false;
                    lr.alignment=LineAlignment.TransformZ;
                }
                e.line=lr; e.renderer=lr;
            }
            else e.renderer=MeshNode(transform,shape.ToString(),shape==Shape.Pulse?sphere:quad,
                shape==Shape.Pulse?bubble:shape is Shape.Ring or Shape.Gate?cfg.fxRing:marker);
            e.node=e.renderer.transform; e.renderer.enabled=false;
            pool.Add(e); return e;
        }
        static Effect Rent(Shape shape,Vector3 pos,Color color,float size,float duration)
        {
            Effect e=null;
            foreach(var item in I.pool) if(!item.active && item.shape==shape){e=item;break;}
            if(e==null){
                // Reserve the original 72 slots for gameplay cues.
                int waves=0;
                foreach(var item in I.pool) if(item.shape==Shape.Wave) waves++;
                if(shape==Shape.Wave ? waves>=10 : I.pool.Count-waves>=72)return null;
                e=I.Allocate(shape);
            }
            e.active=e.renderer.enabled=true; e.elapsed=0; e.tint=color; e.duration=duration;
            e.follow=e.end=null; e.size=size; e.node.position=pos;
            return e;
        }
        void LateUpdate()
        {
            foreach(var e in pool)
            {
                if(!e.active) continue;
                float t=e.elapsed/e.duration; e.elapsed+=Time.deltaTime;
                if(t>=1){e.active=e.renderer.enabled=false;continue;}
                Color c=e.tint; c.a*=1-t*t;
                if(e.shape==Shape.Beam)
                {
                    if(e.follow)e.line.SetPosition(0,e.follow.position);
                    if(e.end)e.line.SetPosition(1,e.end.position);
                    e.line.widthMultiplier=e.size*(1-t);
                }
                else
                {
                    if(e.follow)
                    {
                        e.node.position=e.follow.position;
                        if(!e.follow.gameObject.activeInHierarchy){e.renderer.enabled=e.active=false;continue;}
                    }
                    float radius=e.size*Mathf.Sqrt(Mathf.Max(.003f,t));
                    if(e.shape==Shape.Marker){radius=e.size*(1-.88f*t);c.a=e.tint.a;}
                    if(e.shape==Shape.Halo)radius=e.size*(1+.08f*Mathf.Sin(t*12));
                    if(e.shape==Shape.Wave)
                    {
                        e.node.Rotate(0,0,e.spin*Time.deltaTime);
                        radius*=.5f;
                        c.a*=.78f*(1-t);
                    }
                    else if(e.shape==Shape.Gate)radius=e.size;
                    else if(e.shape!=Shape.Pulse)e.node.rotation=eye.transform.rotation;
                    e.node.localScale=Vector3.one*(2*radius);
                }
                Paint(e.renderer,c);
            }
        }
        public static void Gate(Vector3 p,Vector3 normal,Color c,float radius,float duration)
        {
            var e=Rent(Shape.Gate,p,c,radius,duration);
            if(e!=null)e.node.rotation=Quaternion.LookRotation(normal);
        }
        public static void Ring(Vector3 p,Color c,float r,float time)=>Rent(Shape.Ring,p,c,r,time);
        public static void Pulse(Vector3 p,Color c,float r,float time)=>Rent(Shape.Pulse,p,c,r,time);
        public static void Warning(Vector3 p,float r,float time)
        {
            Rent(Shape.Marker,p,new Color(1,.26f,.03f,.86f),r,time);
            Rent(Shape.Halo,p,new Color(1,.14f,.02f,.43f),r,time);
        }
        public static void Beam(Vector3 a,Vector3 b,Color color,Transform start=null,Transform end=null)
        {
            for(int i=0;i<2;i++)
            {
                var e=Rent(Shape.Beam,a,i==0?color:new Color(1,1,1,.85f),i==0?2.6f:.65f,end?.49f:.31f);
                if(e==null) return;
                e.follow=start;e.end=end;e.line.SetPosition(0,a);e.line.SetPosition(1,b);
            }
        }
        public static GameObject ShieldBubble(Transform parent,Team team,float size)
        {
            var r=MeshNode(parent,"Shield",I.sphere,I.bubble); r.transform.localScale=Vector3.one*size;
            I.Paint(r,GameConfig.TeamColor(team));r.gameObject.SetActive(false);return r.gameObject;
        }
        public static void Halo(Transform target,Color c,float size,float time)
        {
            var e=Rent(Shape.Halo,target.position,c,size,time);
            if(e!=null)e.follow=target;
        }
        public static void Streak(Vector3 pos,Vector3 velocity,Color c,float size,float life)
            =>Emit(I.cinders,pos,velocity,c,size,life);
        public static void Finish(PlaneController p)
        {
            for(int i=0;i<6;i++)Spark(p.Pos+p.Forward*12+Vector3.up*3,Color.HSVToRGB(i/6f,.8f,1),15,15);
            Ring(p.Pos+p.Forward*10,Color.yellow,24,.65f);
        }
        static void Fireball(Vector3 p,float size)
        {
            Emit(I.blast,p,Vector3.up*size,Color.white,size*4,.88f);
            for(int i=0;i<(3+Sfx.Quality*5)*Mathf.Min(2,size);i++)
                Streak(p,Scatter()*size*9,new Color(1,.46f,.05f),.15f,.68f);
            if(size<1.8f)return;
            Sfx.Play("Debris",p,.48f);
            if(size>=3)Sfx.Play("Rumble",p,.51f);
            var player=MatchManager.I.Player;
            if(player)CameraRig.Shake(.27f*Mathf.Clamp01(1-Vector3.Distance(player.Pos,p)/65));
            if(Sfx.Quality>0)I.StartCoroutine(I.Aftershock(p,size));
        }
        System.Collections.IEnumerator Aftershock(Vector3 p,float size)
        {
            yield return new WaitForSeconds(.11f);
            Emit(blast,p+Vector3.up*size,Vector3.up*size*1.7f,Color.white,size*3,1.1f);
            yield return new WaitForSeconds(.18f);
            Smoke(p+Vector3.up*size,new Color(.13f,.105f,.15f,.68f),4,size*1.6f);
            Spark(p,Color.yellow,6,4);
        }
    }
}
