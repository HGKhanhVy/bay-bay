using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace BayBay
{
    // Caldera.bytes is generated from the evaluated Blender meshes by export_unity.py.
    internal sealed class Caldera : MonoBehaviour
    {
        const string Path = "FreeFlight/";
        static readonly Vector3 Crater = new(35.85f,205,45.8f);
        static readonly Color Ember = new(1,.31f,.025f);
        readonly List<Object> owned = new();
        readonly List<Curtain> falls = new();
        readonly List<Rock> debris = new();
        readonly HashSet<Collider> hot = new();
        readonly Collider[] hits = new Collider[32];
        Material terrain, formerSky;
        Mesh basalt;
        ParticleSystem fountain;
        AudioSource lava, tunnel, events;
        AudioClip boom, vent, beep;
        HuntMissile missile;
        float heatAt, dustAt, nextBlast=16, nextShot, noticeUntil, ventUntil;
        bool warned, shelter, paused;
        public bool Defense { get; private set; }
        public string Message { get; private set; }
        public bool Hazard { get; private set; }
        string notice;
        sealed class Curtain
        {
            public GameObject sheet;
            public Bounds bounds;
            public float change;
            public bool warned;
        }
        sealed class Rock
        {
            public GameObject model;
            public Vector3 origin, target;
            public float start, duration;
        }

        T Own<T>(T item) where T:Object { owned.Add(item); return item; }

        public void Load()
        {
            formerSky = RenderSettings.skybox;
            var sky = Own(new Material(Resources.Load<Shader>(Path+"Sunset")));
            sky.mainTexture = Resources.Load<Texture2D>(Path+"Dusk");
            RenderSettings.skybox = sky;
            terrain = Own(new Material(Resources.Load<Shader>(Path+"Basalt")));
            basalt = Own(BuildBasalt());
            CreateFountain();
            using var r = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>(Path+"Caldera").bytes));
            if (r.ReadInt32()!=0x31304c4c) throw new InvalidDataException("Invalid Lo Lua mesh");
            int count = r.ReadInt32();
            for (int i=0;i<count;i++) ReadChunk(r);
            lava = Sfx.MapSource(transform,Resources.Load<AudioClip>(Path+"Magma"),true);
            tunnel = Sfx.MapSource(transform,Resources.Load<AudioClip>(Path+"Tunnel"),true);
            events = Sfx.MapSource(transform,null,false);
            boom=Resources.Load<AudioClip>(Path+"Eruption");
            beep=Resources.Load<AudioClip>(Path+"Warning");
            vent=Resources.Load<AudioClip>(Path+"Vent");
            lava.Play(); tunnel.Play();
            nextBlast+=Time.time;
        }

        // Angular basalt fragments with an incandescent band around the fracture.
        static Mesh BuildBasalt()
        {
            var m = new Mesh { name = "Fractured basalt" };
            var v = new List<Vector3>();
            var c = new List<Color32>();
            var t = new List<int>();
            void Face(Vector3 a,Vector3 b,Vector3 d,bool hot)
            {
                var col = hot ? new Color32(255,153,18,3) : new Color32((byte)(78+v.Count%65),43,43,0);
                foreach (var p in new[]{a,b,d}) { t.Add(v.Count); v.Add(p); c.Add(col); }
            }
            Vector3 Point(int i,float h)
            {
                float a = i*Mathf.PI/4;
                return new Vector3(Mathf.Cos(a),h+.16f*Mathf.Sin(3*a),.82f*Mathf.Sin(a))*(1+.1f*Mathf.Cos(5*a));
            }
            for(int i=0;i<8;i++)
            {
                var a=Point(i,-.08f); var b=Point(i+1,-.08f);
                var d=Point(i,.08f); var e=Point(i+1,.08f);
                Face(new Vector3(.14f,1.18f,.09f),e,d,false);
                Face(a,d,b,true); Face(b,d,e,true);
                Face(new Vector3(-.28f,-.94f,.14f),a,b,false);
            }
            m.SetVertices(v); m.SetColors(c); m.SetTriangles(t,0);
            return m;
        }

        void CreateFountain()
        {
            var go = new GameObject("Crater spray");
            go.transform.SetParent(transform,false);
            go.transform.position = Crater;
            go.transform.rotation = Quaternion.LookRotation(Vector3.up);
            fountain = go.AddComponent<ParticleSystem>();
            fountain.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = fountain.main;
            main.startColor = new ParticleSystem.MinMaxGradient(Ember,new Color(1,.85f,.15f));
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f,2.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(22,52);
            main.startSize = new ParticleSystem.MinMaxCurve(1,4);
            main.gravityModifier = 4;
            main.maxParticles = 380;
            var shape = fountain.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18;
            shape.radius = 5;
            var emission = fountain.emission;
            emission.rateOverTime = Sfx.Quality > 0 ? 80 : 30;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = MatchManager.I.config.fxGlow;
            fountain.Play();
        }

        void ReadChunk(BinaryReader r)
        {
            string id=r.ReadString();
            int count=r.ReadInt32();
            var vertices=new Vector3[count];
            var colors=new Color32[count];
            var indices=new int[count];
            for(int j=0;j<count;j++)
            {
                vertices[j]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                colors[j]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
                indices[j]=(j/3)*3+2-j%3;
            }
            var mesh=Own(new Mesh {name=id,indexFormat=count>65535?IndexFormat.UInt32:IndexFormat.UInt16});
            mesh.vertices=vertices; mesh.colors32=colors; mesh.triangles=indices;
            var go=new GameObject(id);
            go.transform.SetParent(transform,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=terrain;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            if(id=="Trim" || id=="Vein" || id=="Scenery") return;
            go.layer=Damageable.ObstacleLayer;
            var collider=go.AddComponent<MeshCollider>();
            collider.sharedMesh=mesh;
            if(id=="Rock") return;
            hot.Add(collider);
            if(id.StartsWith("Fall"))
                falls.Add(new Curtain {sheet=go,bounds=mesh.bounds,change=Time.time+5+falls.Count*1.4f});
        }

        void Update()
        {
            if (paused == !MatchManager.Playing) return;
            paused=!MatchManager.Playing;
            foreach(var a in new[]{lava,tunnel,events})
                if(paused)a.Pause();else a.UnPause();
        }

        public void ToggleDefense()
        {
            Defense=!Defense;
            ClearShot();
            nextShot=Time.time+1;
            Notice(Defense?"Đã bật tập né tên lửa":"Đã tắt tên lửa",1);
        }

        public void ClearShot()
        {
            if (missile) Destroy(missile.gameObject);
            nextShot = Time.time + 4;
        }

        void Notice(string text,float seconds)
        {
            notice=text;
            noticeUntil=Time.time+seconds;
        }

        bool NearMagma(Vector3 p,float radius)
        {
            int count=Physics.OverlapSphereNonAlloc(p,radius,hits,Damageable.ObstacleMask);
            for(int i=0;i<count;i++) if(hot.Contains(hits[i]))return true;
            return false;
        }

        public void Tick(PlaneController player)
        {
            float now=Time.time;
            Vector3 p=player.Pos;
            float volume=Sfx.Level(2)*.01f;
            events.volume=volume*.72f;
            bool heat=player.Alive && NearMagma(p,8);
            shelter=Physics.Raycast(p,Vector3.up,110,Damageable.ObstacleMask);
            tunnel.volume=Mathf.MoveTowards(tunnel.volume,shelter?volume*.34f:0,Time.deltaTime);
            float proximity=heat?.61f:NearMagma(p,35)?.32f:NearMagma(p,85)?.15f:.032f;
            lava.volume=Mathf.MoveTowards(lava.volume,volume*proximity,Time.deltaTime);
            if(heat && now>=heatAt)
            {
                heatAt=now+.3f;
                player.TakeDamage(player.maxHp*.036f,null);
                Fx.Spark(p,Ember,9,8);
            }
            CycleFalls(p,now);
            Erupt(player,now);
            if(Defense) DefenseDrill(player,now);
            if(now>=dustAt)
            {
                dustAt=now+.08f;
                Fx.Spark(Crater,Ember,12,40);
                Fx.Flash(Crater,Ember,7);
                if(Sfx.Quality>0) Fx.Smoke(Crater+Vector3.up*8,new Color(.24f,.085f,.05f,.28f),2,7);
                foreach(var f in falls)
                    if(f.sheet.activeSelf && f.bounds.SqrDistance(p)<210*210)
                        Fx.Spark(f.bounds.center,Ember,6,16);
            }
            Hazard=heat || warned || now<ventUntil || missile;
            Message=heat?"QUÁ NHIỆT   •   Rời xa dung nham":
                warned?$"PHUN TRÀO SAU {Mathf.CeilToInt(nextBlast-now)} GIÂY   •   Tìm mái che":
                now<ventUntil?"CẢNH BÁO   •   Thác dung nham sắp phun":
                missile?"TÊN LỬA BÁM ĐUÔI   •   Núp sau vách đá":
                now<noticeUntil?notice:shelter?"Đang dưới mái đá":"";
        }

        void CycleFalls(Vector3 p,float now)
        {
            foreach(var f in falls)
            {
                float distance=Mathf.Sqrt(f.bounds.SqrDistance(p));
                if(!f.sheet.activeSelf && !f.warned && f.change-now<2)
                {
                    f.warned=true;
                    Fx.Warning(f.bounds.center,12,2);
                    Fx.Beam(f.bounds.center+Vector3.up*f.bounds.extents.y,f.bounds.center-Vector3.up*f.bounds.extents.y,Ember);
                }
                if (f.warned && distance < 130 && ventUntil < f.change)
                {
                    ventUntil = f.change;
                    events.PlayOneShot(beep,.46f);
                }
                if(now<f.change)continue;
                bool open=!f.sheet.activeSelf;
                f.sheet.SetActive(open);
                f.warned=false;
                f.change=now+(open?9:6);
                if(!open)continue;
                Fx.Spark(f.bounds.center,Ember,28,23);
                if(distance<155)events.PlayOneShot(vent,.66f*(1-distance/155));
            }
        }

        void Erupt(PlaneController player,float now)
        {
            if(!warned && nextBlast-now<=3)
            {
                warned=true;
                events.PlayOneShot(beep,.82f);
                Fx.Warning(Crater,48,3);
            }
            if(now>=nextBlast)
            {
                nextBlast=now+23;
                warned=false;
                events.PlayOneShot(boom,.94f);
                CameraRig.Shake(.72f);
                Fx.Explosion(Crater,5);
                fountain.Emit(100);
                Fx.Spark(Crater,Ember,64,64);
                for(int i=0;i<12;i++)
                {
                    float angle=i*Mathf.PI/6+now;
                    Vector3 target=Crater+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*(90+i%4*55);
                    target.y=140;
                    if(i==0 && player.Alive && !shelter) target=player.Pos+player.Velocity*3;
                    if(Physics.Raycast(new Vector3(target.x,330,target.z),Vector3.down,out var h,310,Damageable.ObstacleMask))
                        target.y=Mathf.Max(target.y,h.point.y+2);
                    float duration=i==0?3:2.4f+.14f*i;
                    var model = new GameObject("Volcanic bomb");
                    model.transform.SetParent(transform,false);
                    model.transform.position = Crater;
                    model.transform.localScale = Vector3.one * (2.4f + i%3*.42f);
                    model.AddComponent<MeshFilter>().sharedMesh = basalt;
                    model.AddComponent<MeshRenderer>().sharedMaterial = terrain;
                    Fx.Warning(target,16,duration);
                    debris.Add(new Rock {model=model,origin=Crater,target=target,start=now,duration=duration});
                }
            }
            for(int i=debris.Count-1;i>=0;i--)
            {
                var rock=debris[i];
                float k=Mathf.Clamp01((now-rock.start)/rock.duration);
                var tr=rock.model.transform;
                Vector3 pos=Vector3.Lerp(rock.origin,rock.target,k)+Vector3.up*(410*k*(1-k));
                bool hit=Physics.Linecast(tr.position,pos,out var wall,Damageable.ObstacleMask);
                if(hit)pos=wall.point;
                tr.position=pos; tr.Rotate(125*Time.deltaTime,0,83*Time.deltaTime);
                if(Sfx.Quality>0 && Time.frameCount%3==0)Fx.Smoke(pos,new Color(.5f,.17f,.055f,.65f),1,4);
                Fx.Flash(pos,Ember,3.1f);
                float distance=Vector3.Distance(player.Pos,pos);
                if(!hit && k<1 && (!player.Alive || distance>6))continue;
                Fx.Explosion(pos,1.65f);
                if(distance<18 && !Physics.Linecast(player.Pos,pos,Damageable.ObstacleMask))
                    player.TakeDamage(player.maxHp*.27f,null);
                Destroy(rock.model);debris.RemoveAt(i);
            }
        }

        void DefenseDrill(PlaneController p,float now)
        {
            if(!p.Alive || missile || now<nextShot)return;
            Vector3 from=p.Pos-p.Forward*90+Vector3.up*4;
            if(Physics.Linecast(p.Pos,from,Damageable.ObstacleMask))return;
            missile=HuntMissile.Launch(from,(p.Pos-from).normalized,p,p.maxHp*.18f,88,1.7f);
            missile.OnCover=()=>Notice("Đã cắt khóa mục tiêu",1.8f);
            nextShot=now+10;
            Sfx.PlayUI("Incoming",.58f);
        }

        void OnDestroy()
        {
            if(formerSky) RenderSettings.skybox=formerSky;
            foreach(var resource in owned) if(resource) Destroy(resource);
        }
    }
}
