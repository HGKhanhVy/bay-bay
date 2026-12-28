using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BayBay
{
    public partial class Racer
    {
        public float reverseUntil;
        float lateral, slipReady, sideShift, tangledUntil, corridorUntil, wellUntil;
        public void Evade(int dir)
        {
            if(dir==1 || dir==-1)lateral=dir*7;
            if(dir==2)speed*=.83f;
            Dodge(.48f);
        }
        public void ShiftLane()
        {
            bool back=Now<reverseUntil;
            sideShift=back ? -sideShift : Mathf.Abs(steer)>.1f ? Mathf.Sign(steer) : -Mathf.Sign(lat);
            lateral=sideShift*10;
            reverseUntil=back ? 0 : Now+2;
            slipReady=Now+.32f;
        }
        public bool Displace(bool blades,float from)
        {
            if (Shielded || Now<safeUntil || Now<skillSafeUntil) return false;
            if (blades) tangledUntil=Now+1.5f;
            else lateral=Mathf.Sign(lat-from)*(plane.data.name=="Anvil"?7:10);
            skillSafeUntil=Now+SkillRest;
            return true;
        }
        public void EnterLight()
        {
            dragUntil=ufoUntil=wellUntil=0;
            corridorUntil=Now+2.5f;
            Fx.Halo(plane.transform,PlaneController.Rose,6,.5f);
        }
        public void EnterWell()
        {
            if (!Shielded && Now>=safeUntil && Now>=corridorUntil) wellUntil=Now+.25f;
        }
    }

    public partial class RaceManager
    {
        IEnumerator RaceGate(Racer caster,float distance,float lane)
        {
            var position=Track.Point(distance,lane);
            Fx.Gate(position,Track.Forward(distance),PlaneController.Rose,13,6);
            Fx.Gate(position,Track.Forward(distance),Color.yellow,12,6);
            var seen=new HashSet<Racer>();
            for (float end=Time.time+6;Time.time<end && MatchManager.InFlight;)
            {
                foreach(var o in Racers)
                    if (o.local && !o.Finished && (o==caster || !Foe(caster,o)) &&
                        Mathf.Abs(o.total-distance)<6 && Mathf.Abs(o.lat-lane)<13 && seen.Add(o)) o.EnterLight();
                yield return null;
            }
        }
        IEnumerator RaceWell(Racer caster,float distance,float lane)
        {
            var center=Track.Point(distance,lane);
            Fx.Warning(center,32,.8f);
            yield return new WaitForSeconds(.8f);
            Fx.Gate(center,Track.Forward(distance),Color.cyan,32,1.5f);
            for(float end=Time.time+1.5f;Time.time<end && MatchManager.InFlight;)
            {
                foreach(var o in Racers)
                    if (o.local && Foe(caster,o) && Vector3.Distance(center,o.Pos)<32) o.EnterWell();
                yield return null;
            }
            Fx.Pulse(center,Color.cyan,32,.45f);
        }
    }
}
