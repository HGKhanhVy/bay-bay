using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace BayBay
{
    public partial class PlaneController
    {
        public float Charge { get; private set; }
        public float Barrier => Time.time < barrierEnd ? barrier : 0;
        public bool Scoped => Time.time < scopeEnd;
        public bool Jammed => Time.time < jamEnd;
        public bool Evading => Time.time < evadeEnd;
        public bool Guarding => Time.time < guardEnd;
        public bool Recast => Time.time < abyssEnd && marked && marked.Alive && Time.time < markEnd;
        public int Charges => data.name=="BoNgua" && Time.time>=readyAt[2] && Time.time>=reserveAt ? 2 : CooldownLeft(2)<=0 ? 1 : 0;
        public float Heat => heat;
        public int GuardSide {get; private set;}
        public int command;
        float evadeEnd, rollEnd, guardEnd, reserveAt, barrier, barrierEnd, guardFx, armorEnd, chargeWindow, earned;
        float combatEnd, regenAt, heat, scopeEnd, jamEnd, speedEnd, burstEnd, diveEnd, abyssEnd, markEnd;
        float spinEnd, turnBuff, previousTurn, accelerate, ambushEnd, huntEnd, rushSpeed=125;
        bool perfect, concealed, flipAxis;
        PlaneController marked;
        readonly Dictionary<PlaneController,float> contributors = new();
        internal Color AbilityColor => Signature?.Core ?? (data.airRole==AirRole.Support ? new Color(.18f,1,.62f) :
            data.airRole==AirRole.Tank ? Color.cyan : new Color(1,.46f,.12f));
        void ResetCombat()
        {
            absorbEnd=evadeEnd=rollEnd=guardEnd=barrierEnd=armorEnd=scopeEnd=jamEnd=speedEnd=burstEnd=diveEnd=abyssEnd=markEnd=0;
            combatEnd=spinEnd=turnBuff=accelerate=ambushEnd=huntEnd=heat=0;
            marked=null; concealed=false; contributors.Clear(); rushSpeed=125; dashSpin=0;
        }
        public void Gain(float value)
        {
            if(NetGame.IsClient || !Alive || value<=0)return;
            if(Time.time>=chargeWindow){chargeWindow=Time.time+1;earned=0;}
            value=Mathf.Min(value,14-earned);
            earned+=value;
            Charge=Mathf.Min(100,Charge+value);
        }
        void RecordHit(PlaneController enemy,float amount)
        {
            if(!enemy || enemy.team==team || !enemy.Alive)return;
            contributors[enemy]=Time.time+8;
            combatEnd=enemy.combatEnd=Time.time+5;
            enemy.Gain(amount*.02f);
            Gain(amount*.01f);
            if(enemy.data.name=="CaMap" && Time.time<enemy.spinEnd) enemy.Heal(amount*.32f);
        }
        void Lost(PlaneController killer)
        {
            Charge*=.7f;
            foreach(var pair in contributors)
                if(pair.Key && pair.Value>Time.time && pair.Key!=killer)pair.Key.Gain(6);
            if(killer && killer.team!=team)killer.Gain(10);
            StopAllCoroutines();
        }
        void GiveHealth(PlaneController p,float fraction,bool ultimate=false)
        {
            float before=p.Hp;
            p.Heal(fraction*p.maxHp*(p==this?1:supportPower)*(data.name=="Seraph" && p.Hp<p.maxHp*.4f?1.4f:1));
            if(p!=this && !ultimate)Gain((p.Hp-before)*.025f);
        }
        void BarrierFor(float amount,float duration)
        {
            barrier=Mathf.Min(maxHp*.38f,Barrier+amount);
            barrierEnd=Time.time+duration;
            Fx.Halo(transform,Color.cyan,5,.45f);
        }
        public Vector3 GuardNormal => Facing*(GuardSide switch { -1=>Vector3.left,1=>Vector3.right,2=>Vector3.back,_=>Vector3.forward });
        float Defend(float damage,PlaneController source,Vector3 incoming,float penetration,bool ultimate)
        {
            float now=Time.time;
            float start=damage;
            if(source && source.team!=team)
            {
                if(source.data.name=="XichUng" && Vector3.Dot(Forward,(source.Pos-Pos).normalized)<-.5f)damage*=1.12f;
                if(source.data.name=="UngNhan")damage*=1+.25f*Mathf.InverseLerp(80,360,(source.Pos-Pos).magnitude);
                if(source.data.name=="BoNgua" && (source.Pos-Pos).sqrMagnitude<3025)damage*=1.18f;
                start=damage;
                if(Guarding && Vector3.Dot(GuardNormal,incoming.normalized)>=.5f)
                {
                    if(perfect && guardEnd-now>=1.25f)
                    {
                        perfect=false;damage=0;
                        readyAt[2]=Mathf.Lerp(readyAt[2],now,.15f);
                        Fx.Ring(Pos,Color.white,10,.28f);Sfx.Play("Bell",Pos,.58f);
                        if(IsPlayer)HUD.I.Popup(Pos,"ĐỠ HOÀN HẢO",Color.cyan);
                    }
                    else damage*=.3f;
                    if(data.name=="Anvil" && !source.Protected){source.push=incoming.normalized; source.pushTime=.08f;}
                }
                if(data.name=="Inferno")heat=Mathf.Min(1,heat+start*(Guarding?.004f:.0018f));
            }
            if(data.name=="ThietGiap")damage*=.9f;
            if(now<armorEnd)damage*=.65f;
            if(Shielded)damage*=.25f;
            if(damage>0)damage=Mathf.Lerp(damage,start,penetration);
            float absorbed=Mathf.Min(Barrier,damage);
            barrier-=absorbed; damage-=absorbed;
            if(now<absorbEnd && damage>0)BarrierFor(damage*.5f,3);
            if(start>damage && source)
            {
                Gain((start-damage)*.02f);
                Fx.Halo(transform,Color.cyan,4.5f,.19f);
                Sfx.Play("Shatter",Pos,.25f);
            }
            if(!ultimate)RecordHit(source,Mathf.Min(Hp,damage));
            else if(source && source.team!=team)
            {
                contributors[source]=now+8;
                combatEnd=source.combatEnd=now+5;
                Gain(Mathf.Min(Hp,damage)*.01f);
                if(source.data.name=="CaMap" && source.Alive)source.Heal(Mathf.Min(Hp,damage)*.32f);
            }
            return damage;
        }

        void CombatFrame(float dt)
        {
            float now=Time.time;
            if(now<combatEnd)Gain(.8f*dt);
            heat=Mathf.Max(0,heat-dt*.055f);
            if(Cloaked)concealed=true;
            else if(concealed){ambushEnd=now+1.5f;concealed=false;}
            if(data.name=="SaoBang")accelerate=brake?0:Mathf.Min(.1f,accelerate+dt*.018f);
            if(data.name=="Kite" && Mathf.Abs(yawRate)>38)
            {
                if(previousTurn*yawRate<0)turnBuff=now+2;
                previousTurn=yawRate;
            }
            if(Guarding && now>=guardFx && shown)
            {
                guardFx=now+.075f;
                Fx.Gate(Pos+GuardNormal*5,GuardNormal,AbilityColor,5,.16f);
            }
            if (Time.time<burstEnd)fold=0;
            if(now<regenAt)return;
            regenAt=now+.32f;
            foreach(var p in Planes)
            {
                if(!p || !p.Alive)continue;
                float dist=(p.Pos-Pos).sqrMagnitude;
                if(p.team==team)
                {
                    if(data.name=="OngTho" && now>combatEnd && now>p.combatEnd && dist<3600)GiveHealth(p,.0032f);
                    if(data.name=="Mirage" && p!=this && ((leftEcho && (leftEcho.Pos-p.Pos).sqrMagnitude<100) ||
                       (rightEcho && (rightEcho.Pos-p.Pos).sqrMagnitude<100)))p.speedEnd=now+1.8f;
                }
                else if(Scoped && dist<360*360)p.revealUntil=now+.4f;
                else if(data.name=="CaMap" && p.VisibleTo(team) && p.Hp<p.maxHp*.4f && dist<240*240 && Vector3.Dot(Forward,(p.Pos-Pos).normalized)>.66f)huntEnd=now+.5f;
            }
        }
        float SpeedBonus => (Guarding?.8f:1)*(1+accelerate)*(Time.time<speedEnd || Time.time<huntEnd?1.2f:1);
        float FireRate => (Time.time<burstEnd?1.35f:1)*(Time.time<turnBuff?1.18f:1);
        float PrimaryDamage()
        {
            float d=data.damage*(1+heat*.25f);
            if(Time.time<diveEnd){d*=2;diveEnd=0;}
            if(Cloaked || Time.time<ambushEnd)
            {
                if(data.name=="CuDem")d*=1.65f;
                if(data.name=="PhantomX")d*=1.45f;
            }
            return d;
        }
        public void Mark(PlaneController p){marked=p;markEnd=Time.time+6;}
        void Rush(Vector3 direction,float time,float velocity)
        {
            dashDir=direction.normalized; dashUntil=Time.time+time; rushSpeed=velocity;
            Fx.Streak(Pos,-dashDir*22,AbilityColor,.55f,time);
        }
        public void ManeuverPose(int direction)
        {
            if(data.airRole==AirRole.Tank)
            {
                GuardSide=direction;guardEnd=Time.time+1.5f;perfect=true;
                rig?.GuardPlate(direction,1.5f);
                Fx.Gate(Pos+GuardNormal*5,GuardNormal,AbilityColor,6,.45f);
            }
            else
            {
                flipAxis=direction==0 || direction==2;
                dashSpin=direction==1 || direction==2?-360:360;
            }
        }
        void Maneuver()
        {
            ManeuverPose(command);
            if(data.airRole==AirRole.Tank)return;
            bool support=data.airRole==AirRole.Support;
            evadeEnd=Time.time+(support?.2f:.22f);
            rollEnd=Time.time+.45f;
            slowUntil=0;
            Vector3 v=command switch { -1=>Vector3.left+.32f*Vector3.forward,1=>Vector3.right+.32f*Vector3.forward,
                2=>Vector3.up*.6f+Vector3.back*.4f,_=>Vector3.forward };
            Rush(Facing*v,.32f,command==2?55:support?78:data.name=="Kite"?124:98);
            if(support)BarrierFor(maxHp*.05f,2);
            if(Signature!=null && (data.name=="PhantomX" || data.name=="Mirage") && !Decoy)
                leftEcho=EchoTarget.Create(this,command==1?-1:1,false,.85f);
        }
        float absorbEnd;
        public bool CanCast(int slot) => slot!=3 || Recast || Charge>=100;
        void Spend(int slot,SkillData s)
        {
            if(slot==3)
            {
                if(Recast)return;
                Charge=0;spinEnd=Time.time+(data.name=="OngTho"?8:7);
            }
            if(slot==2 && data.name=="BoNgua")
            {
                float last=Mathf.Max(readyAt[2],reserveAt);
                readyAt[2]=Mathf.Max(Time.time+.5f,last);
                reserveAt=Mathf.Max(last,Time.time)+s.cooldown;
                return;
            }
            if(slot!=1 || Time.time>=returnUntil)readyAt[slot]=Time.time+s.cooldown;
        }
    }
}
