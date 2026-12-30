using System.IO;
using UnityEngine;

namespace BayBay
{
    internal sealed class PolarRift : TrialTerrain
    {
        const string Folder = "FreeFlight/Arctic/";
        const float Deck = 180;
        static readonly Vector3 Radar = new(89, 215, 87);
        static readonly Color Ice = new(.12f,.89f,1f);
        AudioSource outside, inside, signal;
        AudioClip crack, ping;
        ParticleSystem powder;
        HuntMissile missile;
        float nextScan, lockAt, effectAt, wakeUntil, messageUntil;
        bool paused, diving, armed;
        string notice;
        internal bool Sheltered { get; private set; }
        internal int Passes { get; private set; }

        public override void Load()
        {
            SetSky(Folder+"Daylight",Folder+"Dawn");
            terrain = Own(new Material(Resources.Load<Shader>(Folder+"Frost")));
            using var reader = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>(Folder+"Rift").bytes));
            if (reader.ReadInt32()!=0x31454349) throw new InvalidDataException("Expected ICE1 mesh");
            int count = reader.ReadInt32();
            for (int i=0;i<count;i++) ReadChunk(reader);
            outside = Sfx.MapSource(transform, Resources.Load<AudioClip>(Folder+"Polar"), true);
            inside = Sfx.MapSource(transform, Resources.Load<AudioClip>(Folder+"Hollow"), true);
            signal = Sfx.MapSource(transform,null,false);
            crack = Resources.Load<AudioClip>(Folder+"Dive");
            ping = Resources.Load<AudioClip>(Folder+"Ping");
            outside.Play();
            inside.Play();
            powder = SnowField();
        }

        // The horizon pieces are hundreds of metres below the minimum flight altitude.
        protected override bool IsObstacle(string id) => id!="05";

        ParticleSystem SnowField()
        {
            var go = new GameObject("Drifting snow");
            go.transform.SetParent(transform,false);
            var snow = go.AddComponent<ParticleSystem>();
            snow.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = snow.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 2.5f;
            main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(.09f,.55f);
            main.startColor = new Color(.74f,.93f,1,.84f);
            main.maxParticles = 1800;
            var shape = snow.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(112,74,112);
            var vel = snow.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = 8; vel.y = -3; vel.z = -1;
            var rate = snow.emission;
            rate.rateOverTime = Sfx.Quality==0 ? 130 : 590;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = MatchManager.I.config.fxGlow;
            snow.Play();
            return snow;
        }

        public override void ClearShot()
        {
            if (missile) Destroy(missile.gameObject);
            missile = null;
            lockAt = wakeUntil = messageUntil = 0;
            armed = diving = false;
            nextScan = Time.time+2;
        }

        public override void ToggleDefense()
        {
            Defense = !Defense;
            ClearShot();
            Notice(Defense ? "Đã bật thử thách radar" : "Đã tắt thử thách radar");
        }

        void Notice(string message)
        {
            notice = message;
            messageUntil = Time.time+1.85f;
        }

        void Update()
        {
            if (MatchManager.Playing && MatchManager.I.OpenSky)
            {
                var pilot=MatchManager.I.Player;
                bool below=pilot.Pos.y<Deck;
                powder.transform.position=pilot.Pos+pilot.Forward*37;
                outside.volume=Sfx.Level(2)*(below?.0006f:.0017f);
                inside.volume=Sfx.Level(2)*(below?.0032f:0);
            }
            if (paused == !MatchManager.Playing) return;
            paused = !MatchManager.Playing;
            if (paused) { outside.Pause(); inside.Pause(); signal.Pause(); }
            else { outside.UnPause(); inside.UnPause(); signal.UnPause(); }
        }

        void Scan(PlaneController pilot, float now)
        {
            if (missile) return;
            bool visible = !pilot.Cloaked && !Physics.Linecast(Radar,pilot.Pos,Damageable.ObstacleMask);
            if (lockAt > 0)
            {
                if (!visible)
                {
                    lockAt = 0;
                    Notice("Đã tránh được radar");
                }
                else if (now >= lockAt)
                {
                    lockAt = 0;
                    missile = HuntMissile.Launch(Radar,(pilot.Pos-Radar).normalized,pilot,pilot.maxHp*.16f,79,1.65f);
                    missile.OnCover = () => Notice("Đã cắt khóa sau vách băng");
                }
                return;
            }
            if (now<nextScan) return;
            nextScan = now+10;
            Fx.Ring(Radar,Ice,350,2.4f);
            Fx.Flash(Radar,Ice,14);
            signal.PlayOneShot(ping,visible ? .64f : .24f);
            if (!visible) return;
            Fx.Beam(Radar,pilot.Pos,Ice);
            lockAt = now+3;
        }

        public override void Tick(PlaneController pilot)
        {
            float now = Time.time;
            var p = pilot.Pos;
            float radius = new Vector2(p.x,p.z).magnitude;
            Sheltered = p.y<Deck && Physics.Raycast(p,Vector3.up,Deck+5-p.y,Damageable.ObstacleMask);
            powder.transform.position = p+pilot.Forward*37;
            float gain = Sfx.Level(2)*.01f;
            signal.volume = gain;
            outside.volume = Mathf.MoveTowards(outside.volume,gain*(Sheltered?.032f:.19f),Time.deltaTime*.56f);
            inside.volume = Mathf.MoveTowards(inside.volume,gain*(Sheltered?.41f:radius<80?.16f:.015f),Time.deltaTime*.56f);
            if (!pilot.Alive) { ClearShot(); Hazard = false; Message = ""; return; }
            // Only a full descent through the central opening earns a slipstream.
            if (p.y > Deck+7) { armed = true; diving = false; }
            if (radius > 97 || p.y<Deck-55) { diving = false; if (p.y<Deck) armed = false; }
            if (armed && p.y<=Deck && p.y>=Deck-12 && radius<73 && pilot.Velocity.y<0)
            {
                armed = false;
                diving = true;
            }
            if (diving && p.y < Deck-35 && pilot.Velocity.y<0)
            {
                diving = false;
                Passes++;
                wakeUntil = now+2.4f;
                pilot.RideRift();
                signal.PlayOneShot(crack,.86f);
                Fx.Gate(p,pilot.Forward,Ice,18,.66f);
                Fx.Spark(p,Ice,32,19);
            }
            if (Defense) Scan(pilot,now);
            if (now >= effectAt)
            {
                effectAt = now+.09f;
                Fx.Flash(Radar,Ice,2+Mathf.PingPong(now*4,3));
                if (now<wakeUntil) Fx.Spark(p-pilot.Forward*5,Ice,7,6);
                if (radius<175) Fx.Spark(new Vector3(0,148,0),Ice,10,31);
            }
            Hazard = lockAt>0 || missile;
            Message = missile ? "TÊN LỬA BÁM ĐUÔI   •   Núp sau vách băng" :
                lockAt>0 ? $"RADAR ĐANG KHÓA   •   Tìm chỗ nấp trong {Mathf.CeilToInt(lockAt-now)} giây" :
                now<wakeUntil ? "XUYÊN KHE   •   Tăng tốc 30% và hồi đầy năng lượng" :
                now<messageUntil ? notice :
                Sheltered ? "Dưới mái băng   •   Khuất tầm nhìn từ trên" :
                p.y>=Deck ? $"Tầng trên   •   Khe giữa cách {radius:0} m   •   Bổ nhào để tăng tốc" :
                diving ? "Tiếp tục bổ nhào qua khe" : "Tầng dưới   •   Bay xuyên khe để trở lên";
        }
    }
}
