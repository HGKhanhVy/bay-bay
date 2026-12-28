using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BayBay
{
    public partial class PlaneController
    {
        static readonly string[] bladeTips = {"Blade_Fore_L","Blade_Aft_L","Blade_Fore_R","Blade_Aft_R"};
        public static readonly Color Lime = new(.66f,1,.14f), Rose = new(1,.32f,.68f);
        float returnUntil, nextSlip, slipSide, slipTime, netUntil, lightUntil, pushTime, pullUntil;
        Vector3 push, pull, slide;
        EchoTarget leftEcho, rightEcho;
        public EchoTarget Decoy => leftEcho && leftEcho.Alive ? leftEcho : rightEcho && rightEcho.Alive ? rightEcho : null;

        void ResetFlightSkills()
        {
            returnUntil = slipTime = netUntil = lightUntil = pushTime = pullUntil = 0;
            if (leftEcho) Destroy(leftEcho.gameObject);
            if (rightEcho) Destroy(rightEcho.gameObject);
        }

        void ApplyImpulse(ref Vector3 velocity)
        {
            float dt = Time.fixedDeltaTime;
            if (slipTime > 0)
            {
                velocity = Forward * speed + slide * (100 * Mathf.Min(1, slipTime / dt));
                slipTime -= dt;
            }
            if (pushTime > 0)
            {
                velocity += push * (60 * Mathf.Min(1, pushTime / dt));
                pushTime -= dt;
            }
            if (Time.time < pullUntil && !Boosting) velocity += pull;
        }

        void CastFlight(SkillId id)
        {
            Vector3 dir = AimDir(Pos);
            switch (id)
            {
                case SkillId.SideSlip:
                    bool back = Time.time < returnUntil;
                    slipSide = back ? -slipSide : Mathf.Sign(strafe);
                    returnUntil = back ? 0 : Time.time + 2;
                    nextSlip = Time.time + .32f;
                    slide = Quaternion.Euler(0,heading,0) * Vector3.right * slipSide;
                    slipTime = .24f;
                    break;
                case SkillId.BladeNet: case SkillId.TwinWave:
                    Reveal();
                    StartCoroutine(Wave(id == SkillId.BladeNet,dir));
                    break;
                case SkillId.Gravity:
                    Reveal();
                    float reach = Mathf.Clamp(Vector3.Distance(Pos,aimPoint),1,140);
                    if (Physics.Raycast(Pos,dir,out var hit,reach,ObstacleMask)) reach = hit.distance;
                    StartCoroutine(GravityWell(Pos + dir * reach));
                    break;
                case SkillId.Corridor:
                    StartCoroutine(Field(id,5));
                    for (int i = 1; i <= 3; ++i) StartCoroutine(Gate(Pos + Forward * (40*i),Forward));
                    break;
                case SkillId.Echo: Split(false); break;
            }
        }

        IEnumerator Wave(bool net, Vector3 dir)
        {
            var hits = new Dictionary<Damageable,int>();
            int count = net ? 4 : 2;
            var origins = new Vector3[count];
            var vectors = new Vector3[count];
            var ranges = new float[count];
            var struck = new HashSet<Damageable>[count];
            Color tint = net ? Lime : Color.cyan;
            for (int i=0;i<count;i++)
            {
                Vector3 a = origins[i] = net ? rig.Origin(bladeTips[i]) : muzzles[i].position;
                Vector3 v = vectors[i] = net ? (Pos + dir * 90 - a).normalized : dir;
                ranges[i] = net ? 155 : 120;
                if (Physics.Raycast(a,v,out var wall,ranges[i],ObstacleMask)) ranges[i] = wall.distance;
                struck[i] = new();
            }
            float nextFx = 0;
            for (float dist=0; dist<155 && MatchManager.InFlight;)
            {
                if (Time.deltaTime == 0) { yield return null; continue; }
                float step = (net ? 295 : 220) * Time.deltaTime;
                for (int i=0;i<count;i++)
                {
                    if (dist >= ranges[i]) continue;
                    Vector3 v = vectors[i], a = origins[i] + v * dist;
                    float length = Mathf.Min(step,ranges[i]-dist);
                    Vector3 b = a + v * length;
                    if (Time.time >= nextFx)
                    {
                        if (net) { Fx.Streak(b,-v*55,tint,.96f,.115f); Fx.Flash(b,tint,2); }
                        else Fx.Gate(b,v,tint,3.4f,.085f);
                    }
                    for (int j=All.Count-1;j>=0;j--)
                    {
                        if (j>=All.Count) continue;
                        var d = All[j];
                        if (!d.Alive || !d.HostileTo(team) || struck[i].Contains(d)) continue;
                        var closest = a + v * Mathf.Clamp(Vector3.Dot(d.Pos-a,v),0,length);
                        if (Vector3.Distance(d.Pos,closest)>d.radius+(net?1.55f:3.45f)) continue;
                        struck[i].Add(d);
                        hits.TryGetValue(d,out int n);
                        hits[d] = ++n;
                        if(net && d is PlaneController victim)victim.Strike(95,this,-v,0,true);else d.TakeDamage(net ? 95 : 105,this);
                        Fx.Spark(closest,tint,9,12);
                        if (d is not PlaneController p || p.Shielded || p.Protected) continue;
                        if (net && n==3) p.netUntil = Time.time + 2;
                        if (!net && n==2) { p.push = dir; p.pushTime = p.data.name=="Anvil"?.175f:.25f; }
                    }
                }
                if (Time.time >= nextFx) nextFx = Time.time + .016f;
                dist += step;
                yield return null;
            }
        }

        IEnumerator GravityWell(Vector3 center)
        {
            Fx.Warning(center,32,.8f);
            yield return new WaitForSeconds(.8f);
            Fx.Gate(center,Vector3.up,Color.cyan,32,1.5f);
            for (float end=Time.time+1.5f;Time.time<end; )
            {
                if (!MatchManager.InFlight) yield break;
                foreach (var p in Planes)
                {
                    if (!p || p.team==team || !p.Alive || p.Shielded || p.Protected || p.Boosting) continue;
                    Vector3 delta = center - p.Pos;
                    if (delta.magnitude > 32) continue;
                    p.pull = Vector3.ClampMagnitude(delta*6,p.data.name=="Anvil"?40.6f:58);
                    p.pullUntil = Time.time + .08f;
                    Fx.Beam(p.Pos,center,Color.cyan);
                }
                yield return new WaitForSeconds(.055f);
            }
            Fx.Pulse(center,Color.cyan,32,.42f);
            Fx.Explosion(center,2);
            Explode(center,32,200,team,this,true);
        }

        IEnumerator Gate(Vector3 center, Vector3 normal)
        {
            Fx.Gate(center,normal,Rose,13,6);
            Fx.Gate(center,normal,Color.yellow,12,6);
            var inside = new HashSet<PlaneController>();
            for (float end=Time.time+6;Time.time<end && MatchManager.InFlight;)
            {
                foreach (var p in Planes)
                {
                    if (!p || p.team!=team || !p.Alive) continue;
                    var d = p.Pos-center;
                    if (Mathf.Abs(Vector3.Dot(d,normal))>3 || d.sqrMagnitude>169) { inside.Remove(p); continue; }
                    if (!inside.Add(p)) continue;
                    p.lightUntil=Time.time+2.5f;p.BarrierFor(p.maxHp*.09f*(p==this?1:supportPower),2.5f);
                    p.slowUntil=0;
                    Fx.Halo(p.transform,Rose,5,.6f);
                }
                yield return null;
            }
        }

        public void Split(bool race)
        {
            leftEcho = EchoTarget.Create(this,-1,race);
            rightEcho = EchoTarget.Create(this,1,race);
        }

        public bool Intercept()
        {
            if (!Decoy) return false;
            Decoy.TakeDamage(1,null);
            return true;
        }
    }
}

