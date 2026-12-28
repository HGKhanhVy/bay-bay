using System.Collections;
using UnityEngine;

namespace BayBay
{
    public partial class PlaneController
    {
        PlaneController Nearest(float range,bool ally=false)
        {
            PlaneController best=null;
            foreach(var p in Planes)
            {
                if(p==this || !p.Alive || (team==p.team)!=ally || !p.VisibleTo(team))continue;
                float d=Vector3.Distance(p.Pos,Pos);
                if(d>=range || !ArenaGrid.Clear(Pos,p.Pos))continue;
                range=d;best=p;
            }
            return best;
        }

        void CastFleet(SkillId id)
        {
            float t=Time.time;
            var dir=AimDir(Pos);
            switch(id)
            {
                case SkillId.Roll: case SkillId.Guard: Maneuver();break;
                case SkillId.Dive: Rush(dir,.32f,132);diveEnd=t+3;break;
                case SkillId.Overdrive: speedEnd=t+3;readyAt[0]-=4;Energy=1;break;
                case SkillId.Scope: scopeEnd=t+5;regenAt=0;break;
                case SkillId.Slash: Reveal();Slash(dir);break;
                case SkillId.Absorb: absorbEnd=t+4;BarrierFor(maxHp*.05f,4);break;
                case SkillId.Ram: Reveal();Rush(dir,.42f,115);StartCoroutine(Ram());break;
                case SkillId.VoidPulse: case SkillId.Blades:
                    bool blades=id==SkillId.Blades;
                    bool surprise=Cloaked || t<ambushEnd;
                    Reveal();ambushEnd=0;concealed=false;
                    int n=blades?4:3;
                    for(int j=0;j<n;j++)
                    {
                        var origin=blades?rig.Origin(bladeTips[j]):Pos+Facing*Vector3.right*(j-1)*2;
                        Projectile.Fire(this,team,origin,(Pos+dir*95-origin).normalized,blades?58:surprise?98:68,320,230,
                            !blades && surprise,blades?0:.45f);
                    }
                    break;
                case SkillId.Link: StartCoroutine(Link(Nearest(120,true)??this));break;
                case SkillId.Thermal: BarrierFor(maxHp*.19f,4);StartCoroutine(Field(id,4));break;
                case SkillId.Resonate: BarrierFor(maxHp*.22f,3);StartCoroutine(Shock());break;
                case SkillId.Prism:
                    foreach(var p in Planes)if(p.team==team && p.Alive && (p.Pos-Pos).sqrMagnitude<8100)
                    { p.BarrierFor(.12f*p.maxHp*(p==this?1:supportPower),3); p.speedEnd=t+2; }
                    break;
                case SkillId.Falcon: burstEnd=speedEnd=t+7;rig?.ExpandWings(7);break;
                case SkillId.Meteor: Reveal();StartCoroutine(Meteor(Pos+dir*Mathf.Clamp(Vector3.Distance(Pos,aimPoint),35,180)));break;
                case SkillId.Fortress: StartCoroutine(Field(id,6));break;
                case SkillId.Judgment: Reveal();StartCoroutine(Rails(3));break;
                case SkillId.Hive: StartCoroutine(Field(id,8));break;
                case SkillId.Reaper: Reveal();StartCoroutine(Reap());break;
                case SkillId.Night:
                    for(int j=0;j<8;j++)Mine.Drop(this,Pos,Quaternion.Euler(0,j*45,0)*Vector3.forward*68,true);
                    StartCoroutine(Field(id,5));break;
                case SkillId.Frenzy: Reveal();StartCoroutine(Barrage(12));break;
                case SkillId.Abyss:
                    if(Recast)
                    {
                        Vector3 delta=marked.Pos-Pos;
                        Rush(delta,Mathf.Min(.6f,delta.magnitude/185),180);
                        abyssEnd=0;
                    }
                    else { abyssEnd=t+5; StartCoroutine(Field(id,5)); }
                    break;
                default: CastFlight(id);break;
            }
        }

        IEnumerator Rails(int n)
        {
            for(int k=0;k<n;k++)
            {
                Fx.Ring(muzzles[0].position,AbilityColor,3,.3f);
                yield return new WaitForSeconds(n==1?.22f:.42f);
                RailShot(n>1);
            }
        }
        void Slash(Vector3 dir)
        {
            var end=Pos+dir*55;
            for(int sign=-1;sign<=1;sign+=2)
            {
                var offset=Facing*new Vector3(12,sign*12,0);
                Fx.Beam(end-offset,end+offset,AbilityColor);
                Fx.Streak(Pos+offset,dir*120-offset*4,AbilityColor,1,.32f);
            }
            foreach(var p in Planes)
                if(p.team!=team && p.Alive && Vector3.Distance(p.Pos,Pos)<65 &&
                   Vector3.Angle(p.Pos-Pos,dir)<42 && ArenaGrid.Clear(Pos,p.Pos))p.TakeDamage(235,this);
        }
        IEnumerator Reap()
        {
            for(int i=0;i<4;i++)
            {
                var target=Nearest(100); if(!target)yield break;
                var v=target.Pos-Pos;Rush(v,Mathf.Min(.28f,v.magnitude/180),160);
                Fx.Beam(Pos,target.Pos,AbilityColor);
                yield return new WaitForSeconds(.28f);
                if(target.Alive && Vector3.Distance(target.Pos,Pos)<65)target.Strike(155,this,-v.normalized,0,true);
                yield return new WaitForSeconds(.13f);
            }
        }
        IEnumerator Ram()
        {
            while(Time.time<dashUntil)
            {
                var p=Nearest(13);
                if(p){p.TakeDamage(240,this);if(!p.Protected){p.push=dashDir;p.pushTime=.45f;} Fx.Pulse(p.Pos,AbilityColor,14,.35f);yield break;}
                yield return null;
            }
        }
        IEnumerator Shock()
        {
            yield return new WaitForSeconds(2.8f);
            float amount=120+Mathf.Max(0,maxHp*.22f-Barrier)*.48f;
            Fx.Pulse(Pos,AbilityColor,48,.36f);Explode(Pos,48,amount,team,this);
        }
        IEnumerator Link(PlaneController p)
        {
            for(int i=0;i<12 && p && p.Alive && (p.Pos-Pos).sqrMagnitude<160*160;i++)
            {
                p.armorEnd=Time.time+.5f;
                if(p!=this)Fx.Beam(Pos,p.Pos,AbilityColor,transform,p.transform);
                else Fx.Halo(transform,AbilityColor,6,.45f);
                yield return new WaitForSeconds(.4f);
            }
        }
        IEnumerator Meteor(Vector3 center)
        {
            Fx.Warning(center,38,.8f);yield return new WaitForSeconds(.8f);
            for(int i=0;i<4;i++)
            {
                Fx.Beam(center+Vector3.up*70,center,Color.yellow);
                Fx.Explosion(center,2);Explode(center,38,145,team,this,true);
                yield return new WaitForSeconds(.38f);
            }
        }
        IEnumerator BurnZone(Vector3 center,float radius)
        {
            for(int i=0;i<6;i++)
            {
                Fx.Gate(center,Vector3.up,AbilityColor,radius,.5f);
                Fx.Spark(center,AbilityColor,10,24);
                Explode(center,radius,28,team,this,true);
                yield return new WaitForSeconds(.5f);
            }
        }
        IEnumerator Swarm()
        {
            float next=0;
            for(float until=Time.time+8;Time.time<until;)
            {
                if(Time.time>=next)
                {
                    next=Time.time+.045f;
                    for(int j=0;j<3;j++)
                    {
                        var v=Quaternion.Euler(0,Time.time*95+j*120,0)*Vector3.forward*10;
                        var center=Pos+v+Vector3.up*3;
                        Fx.Flash(center,AbilityColor,1.7f);
                        Fx.Streak(center,-Forward*14,Color.white,.38f,.1f);
                    }
                }
                yield return null;
            }
        }

        IEnumerator Field(SkillId id,int seconds)
        {
            float range=id switch { SkillId.Thermal=>42, SkillId.Abyss=>138, SkillId.Night=>100,_=>80 };
            for(int i=0;i<seconds*2;i++)
            {
                Fx.Gate(Pos,Vector3.up,AbilityColor,range,.5f);
                if(id==SkillId.Hive && i==0)StartCoroutine(Swarm());
                foreach(var p in Planes)
                {
                    if(!p.Alive || (p.Pos-Pos).sqrMagnitude>range*range)continue;
                    if(team!=p.team)
                    {
                        if(p.Protected)continue;
                        if(id==SkillId.Thermal)p.TakeDamage(38,this);
                        if(id==SkillId.Abyss || id==SkillId.Night || id==SkillId.Corridor)
                        {
                            p.jamEnd=Time.time+.65f;
                            if(id==SkillId.Abyss)p.slowUntil=Time.time+.55f;
                        }
                        continue;
                    }
                    if(id==SkillId.Fortress)p.shieldUntil=Mathf.Max(p.shieldUntil,Time.time+.6f);
                    if(id==SkillId.Hive || id==SkillId.Sanctuary)
                    {
                        if(id==SkillId.Sanctuary)p.slowUntil=0;
                        if(p!=this && p.Hp<p.maxHp)Fx.Beam(Pos,p.Pos,AbilityColor);
                        GiveHealth(p,.027f,true);
                    }
                }
                yield return new WaitForSeconds(.5f);
            }
        }
    }
}
