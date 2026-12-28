using UnityEngine;

namespace BayBay
{
    public sealed class EchoTarget : Damageable
    {
        PlaneController owner;
        float lifetime,born, side, flashAt;
        bool racing;

        public static EchoTarget Create(PlaneController pilot, int sign, bool race,float duration=4)
        {
            var g = new GameObject("Mirage echo");
            g.transform.SetParent(pilot.transform.parent,false);
            var echo = g.AddComponent<EchoTarget>();
            echo.lifetime=duration;echo.owner=pilot; echo.side=sign; echo.born=Time.time; echo.racing=race;
            echo.team=pilot.team; echo.radius=pilot.radius; echo.Hp=echo.maxHp=1;
            if (!race)
            {
                g.layer=PlaneLayer;
                var sphere=g.AddComponent<SphereCollider>();
                sphere.radius=pilot.radius; sphere.isTrigger=true;
            }
            echo.Pose();
            var skin=Instantiate(pilot.visual.gameObject,g.transform,false);
            skin.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            var block=new MaterialPropertyBlock();
            block.SetFloat("_Phase",.58f);
            foreach (var r in skin.GetComponentsInChildren<Renderer>())
                if (r is MeshRenderer) r.SetPropertyBlock(block); else r.enabled=false;
            return echo;
        }
        void Pose()
        {
            float t=Time.time-born;
            var offset = new Vector3(side*(racing?7:9),Mathf.Sin(t*4)*2,racing ? -3-t*2 : 4+Mathf.Sin(t*2)*2);
            transform.SetPositionAndRotation(owner.Pos+owner.visual.rotation*offset*Mathf.Clamp01(t*4),owner.visual.rotation);
        }
        void LateUpdate()
        {
            if (!owner || !owner.Alive || Time.time-born>=lifetime || !MatchManager.InFlight) { Destroy(gameObject); return; }
            Pose();
            if (owner.fire && Time.time>flashAt)
            {
                Fx.Beam(Pos,Pos+transform.forward*34,PlaneController.Rose);
                flashAt=Time.time+.18f;
            }
        }
        public override void TakeDamage(float amount,PlaneController source) { if (Alive && amount>0) Die(source); }
        protected override void Die(PlaneController source)
        {
            Hp=0; Fx.Ring(Pos,PlaneController.Rose,7,.34f); Destroy(gameObject);
        }
    }
}
