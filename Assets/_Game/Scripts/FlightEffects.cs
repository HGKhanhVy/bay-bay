using UnityEngine;

namespace BayBay
{
    public partial class PlaneController
    {
        public float FlightSpeed=>speed;
        public (string motor,float pitch) SoundProfile {get;private set;}
        internal AircraftFX Signature { get; private set; }
        Color exhaust;
        bool wasDrifting;
        public float CameraClearance { get; private set; }
        bool burning,closePass,phase,guard;
        float sparkAt,smokeAt,phaseAmount;
        MaterialPropertyBlock phaseBlock;
        void ChangePhase(bool cloaked)
        {
            float target=cloaked?1:0;
            if(phaseAmount==target)return;
            phaseAmount=Mathf.MoveTowards(phaseAmount,target,Time.deltaTime*4);
            phaseBlock??=new MaterialPropertyBlock();
            phaseBlock.SetFloat("_Phase",phaseAmount);
            foreach(var mesh in renderers)mesh.SetPropertyBlock(phaseAmount==0?null:phaseBlock);
            if(phaseAmount==0 && Signature!=null)
                foreach(var flame in flames) Fx.PaintJet(flame.GetComponent<Renderer>(),exhaust);
        }
        void ConfigureFlight()
        {
            CameraClearance=data.name switch { "Anvil"=>3.6f, "Mirage"=>3.1f, "Kite"=>2.25f, _=>0 };
            Signature=AircraftFX.Find(data.name);
            SoundProfile=Signature!=null ? (Signature.Motor,Signature.Pitch) : data.name switch{
                "SaoBang"=>("Cruise",1.24f), "XichUng"=>("Cruise",1.11f),
                "ThietGiap"=>("HeavyFan",.76f),"UngNhan"=>("Cruise",.94f),
                "OngTho"=>("Fan",1.23f),"BoNgua"=>("Fan",1.47f),
                "CuDem"=>("Flux",.73f),"CaMap"=>("HeavyFan",1.14f),
                _=>("Cruise",1f)
            };
            exhaust=Signature?.Core ?? Color.Lerp(GameConfig.TeamColor(team),Color.white,.37f);
        }
        void FlightFeedback()
        {
            if(!shown || !Alive || !MatchManager.Playing)return;
            bool drift=racer!=null && racer.Drifting, cloak=racer!=null?racer.Cloaked:Cloaked;
            bool shield=racer!=null?racer.Shielded:Shielded;
            var col=drift?Color.Lerp(new Color(1,.39f,.04f),Color.cyan,racer.gauge):Boosting?new Color(.21f,.89f,1):exhaust;
            if(!IsPlayer && MatchManager.I.Player)
            {
                float d=(MatchManager.I.Player.Pos-Pos).sqrMagnitude;
                if(d<425 && !closePass && !cloak && Vector3.Dot(Forward,MatchManager.I.Player.Forward)<.8f)
                {Sfx.Play(Signature?.Fly ?? "Fly",Pos,.55f);closePass=true;}
                if(d>1600)closePass=false;
                if(d>90000)return;
            }
            if(guard && !shield){Fx.Spark(Pos,Color.cyan,13,7);Sfx.Play("Break",Pos,.32f);}
            guard=shield;
            ChangePhase(cloak);
            if(phase && !cloak){Fx.Ring(Pos,exhaust,8,.3f); Sfx.Play("Phase",Pos,.35f);}
            phase=cloak;
            if(Signature!=null)
            {
                col=drift ? Color.Lerp(exhaust,Signature.Edge,racer.gauge) :
                    Boosting ? Color.Lerp(exhaust,Signature.Edge,.52f) : exhaust;
                if(!cloak && ((racer==null && Boosting && !burning) || (drift && !wasDrifting)))
                    Fx.Wave(Signature,Pos-Forward*3,Facing,drift?4:7,.42f,drift);
                wasDrifting=drift;
            }
            else if(racer==null && Boosting && !burning)Fx.Ring(Pos-Forward*3,col,7,.42f);
            burning=Boosting;
            float bank=Mathf.Clamp01(Mathf.Abs(yawRate/data.turn));
            if(cloak)col=new Color(.67f,.32f,1);
            foreach(var trail in trails)
            {
                var tint=col; tint.a=drift?.9f:Boosting?.69f:.06f+bank*.45f;
                trail.startColor=tint; tint.a=0; trail.endColor=tint;
                trail.startWidth=drift?.84f:Boosting?.62f:.26f+bank*.32f;
                trail.time=Boosting?.74f:.41f;
                if(Signature!=null)
                {
                    trail.startWidth*=Signature.Width;
                    trail.time*=Signature.Length;
                    var edge=Signature.Edge; edge.a=0; trail.endColor=edge;
                }
            }
            if(Time.time>=sparkAt)
            {
                sparkAt=Time.time+(Sfx.Quality==2?.028f:Sfx.Quality==1?.052f:.1f)*(IsPlayer?1:2);
                foreach(var f in flames)
                {
                    Fx.Flash(f.position,col,Boosting?1.85f:.82f);
                    if(Boosting && Sfx.Quality>0)Fx.Streak(f.position,-Forward*8,Signature?.Edge ?? col,.22f,.16f);
                }
                if(drift || bank>.66f || cloak)
                    foreach(var t in trails)
                        if(drift || cloak)Fx.Streak(t.transform.position,-Forward*6,cloak?exhaust:col,.24f,.29f);
                        else if(Sfx.Quality>0)Fx.Smoke(t.transform.position,new Color(.9f,.97f,1,.19f),1,.68f);
            }
            if(racer==null && Hp<maxHp*.27f && Time.time>=smokeAt)
            {
                smokeAt=Time.time+.09f; Fx.Smoke(Pos-Forward*3,new Color(.13f,.09f,.13f,.58f),1,1.3f);
                Fx.Streak(Pos-Forward*2,-Forward*4,Color.yellow,.21f,.24f);
            }
        }
        public void SkillFeedback(SkillId id)
        {
            var violet=new Color(.68f,.2f,1);var mint=new Color(.22f,1,.85f);
            string sound=id switch {
                SkillId.Roll=>"SlipWing", SkillId.Guard or SkillId.Resonate or SkillId.Absorb or SkillId.Thermal=>"Shield",
                SkillId.Meteor or SkillId.Ram=>"Slam", SkillId.Judgment=>"Rail", SkillId.Scope=>"Lock",
                SkillId.Reaper or SkillId.Slash or SkillId.Blades=>"BladeNet", SkillId.VoidPulse or SkillId.Abyss=>"Disrupt",
                SkillId.Link or SkillId.Prism or SkillId.Fortress=>"Sanctuary", SkillId.Hive=>"Drone",
                SkillId.Night=>"Cloak", SkillId.Frenzy=>"Volley", SkillId.Falcon or SkillId.Overdrive=>"Shock",
                SkillId.SideSlip=>"SlipWing",SkillId.BladeNet=>"BladeNet",SkillId.TwinWave=>"TwinWave",
                SkillId.Gravity=>"Gravity",SkillId.Echo=>"Double",SkillId.Corridor=>"Corridor",
                SkillId.Missiles=>"Rocket",SkillId.Shield=>"Shield",SkillId.BombRun=>"Door",
                SkillId.RailShot=>"Rail",SkillId.Cloak=>"Cloak",SkillId.HealPulse=>"Heal",
                SkillId.Emp=>"Emp",SkillId.Barrage=>"Volley",SkillId.Mines=>"Mine",
                SkillId.PhaseShift=>"Phase",SkillId.Disrupt=>"Disrupt",SkillId.RepairLink=>"Drone",
                SkillId.Sanctuary=>"Sanctuary",SkillId.Volley=>"Slam",SkillId.Apocalypse=>"Charge",_=>"Dash"};
            bool ultimate=data.ultimate.id==id;
            bool move=data.maneuver.id==id;
            if(!shown && !IsPlayer)return;
            if(Signature==null || (!ultimate && !move)) Sfx.Play(sound,Pos,IsPlayer?.74f:.48f);
            if(ultimate)
            {
                Fx.Ring(Pos,AbilityColor,13,.56f);
                Fx.Spark(Pos,AbilityColor,24,16);
                if(IsPlayer)CameraRig.Shake(.16f);
            }
            if(Signature!=null && shown)
            {
                bool second=data.skill2.id==id;
                Sfx.Play(ultimate?Signature.Ult:move?Signature.C:second?Signature.E:Signature.Q,
                    Pos,ultimate?(IsPlayer?.86f:.5f):move?.54f:IsPlayer?.37f:.21f);
                if(ultimate)
                {
                    for(int j=1;j<=(Sfx.Quality==0?1:3);j++)
                        Fx.Wave(Signature,Pos+Forward*(3*j),Facing*Quaternion.Euler(0,0,15*j),9+2*j,.38f+.18f*j,j%2!=0);
                    Fx.Pulse(Pos,Signature.Edge,7,.36f);
                }
                if(move)Fx.Streak(Pos,-Forward*25,Signature.Edge,.55f,.3f);
                Fx.Wave(Signature,Pos,Facing,second?9:6,second?.62f:.4f);
                if(second && Sfx.Quality>0) Fx.Wave(Signature,Pos+Forward*2,Facing,6,.54f,true);
            }
            switch(id)
            {
                case SkillId.Dive: rig?.ExpandWings(1.15f);break;
                case SkillId.Falcon: rig?.ExpandWings(7);break;
                case SkillId.Overdrive: rig?.ExpandWings(3);break;
                case SkillId.Meteor: rig?.ExpandWings(2.5f);break;
                case SkillId.Fortress: rig?.ExpandWings(6);break;
                case SkillId.Blades: case SkillId.SideSlip: case SkillId.BladeNet:
                    rig?.ExpandWings(.48f);
                    foreach(var n in bladeTips) Fx.Beam(rig?.Origin(n)??Pos,Pos,Lime);
                    break;
                case SkillId.Resonate: case SkillId.TwinWave: case SkillId.Gravity:
                    rig?.ExpandWings(.75f);
                    foreach(var m in muzzles) Fx.Ring(m.position,Color.cyan,4,.35f);
                    break;
                case SkillId.Prism: case SkillId.Echo: case SkillId.Corridor:
                    if(id==SkillId.Corridor) rig?.OpenBelly(4);
                    rig?.ExpandWings(1.4f); Fx.Halo(transform,Rose,6,.68f);break;
                case SkillId.PhaseShift:case SkillId.Cloak:
                    Fx.Pulse(Pos,violet,6,.3f); Fx.Spark(Pos,violet,19,6);break;
                case SkillId.Abyss: case SkillId.VoidPulse: case SkillId.Disrupt:case SkillId.Emp:
                    if(id==SkillId.Abyss) rig?.ExpandWings(2.4f);
                    Fx.Halo(transform,violet,5,.45f);break;
                case SkillId.Link: case SkillId.Sanctuary:case SkillId.RepairLink:case SkillId.HealPulse:
                    Fx.Halo(rig?.Point("Sanctuary_Origin")??transform,mint,id==SkillId.Sanctuary?8:5,1.55f);
                    Fx.Spark(Pos,mint,15,5);break;
                case SkillId.Thermal: case SkillId.Volley:case SkillId.Apocalypse:case SkillId.BombRun:
                    Fx.Flash(Pos+Forward*3,new Color(1,.36f,.05f),3);
                    Sfx.Play("Door",Pos,.65f);break;
                case SkillId.RailShot:case SkillId.Barrage:case SkillId.Missiles:
                    foreach(var m in muzzles) Fx.Flash(m.position,exhaust,2);break;
                case SkillId.Mines: Fx.Spark(Pos-Forward*4,Color.yellow,9,5);break;
                case SkillId.Dash: Fx.Streak(Pos,-Forward*15,exhaust,.6f,.31f);break;
                case SkillId.Shield: Fx.Halo(transform,Color.cyan,5,.6f);break;
            }
        }
    }
}
