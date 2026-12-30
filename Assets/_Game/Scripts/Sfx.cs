using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace BayBay
{
    // One scene-owned set of voices. No gameplay random numbers are consumed by the mixer.
    public sealed class Sfx : MonoBehaviour
    {
        public const string Heavy="Heavy", Shoot="Shoot", Boom="Boom", Hit="Hit",
            Heal="Heal", Click="Click", Win="Win", Lose="Lose";
        static Sfx current;
        static readonly string[] busNames={"Music","Flight","World","Interface"};
        readonly float[] gain=new float[4];
        readonly AudioMixerGroup[] buses=new AudioMixerGroup[4];
        readonly Dictionary<string,AudioClip> clips=new();
        readonly Dictionary<(string,bool),float> next=new();
        readonly Dictionary<string,int> variant=new();
        readonly Dictionary<string,AudioClip[]> choices=new();
        readonly System.Random random=new();
        readonly AudioSource[] voices=new AudioSource[18], decks=new AudioSource[2], motors=new AudioSource[6];
        readonly float[] priority=new float[18];
        SoundBank bank;
        int deck, rank, lap, streak;
        float alert, duck;
        bool boosting, braking, drifting, locked, finished;
        string track, menu="Hub";
        public static int Quality { get; private set; }
        public static void SetQuality(int q) { Quality=Mathf.Clamp(q,0,2); PlayerPrefs.SetInt("FxLevel",Quality); }
        public static int Level(int i)=>Mathf.RoundToInt(current.gain[i]*100);
        public static void SetLevel(int i,int level)
        {
            current.gain[i]=Mathf.Clamp01(level*.01f);
            PlayerPrefs.SetFloat("Volume"+i,current.gain[i]);
        }
        public static void Hangar(bool show) => current.menu=show?"Hangar":"Hub";
        public static void Init(GameObject host)
        {
            current=host.AddComponent<Sfx>();
            current.Initialize();
        }
        void Initialize()
        {
            Quality=Mathf.Clamp(PlayerPrefs.GetInt("FxLevel",Application.platform==RuntimePlatform.WebGLPlayer?1:2),0,2);
            AudioListener.volume=PlayerPrefs.GetInt("Muted",0)==1?0:1;
            bank=Resources.Load<SoundBank>("FlightBank");
            foreach(var clip in bank.clips) clips.Add(clip.name,clip);
            foreach(var pair in clips)
                if(clips.TryGetValue(pair.Key+"_1",out var b) && clips.TryGetValue(pair.Key+"_2",out var c))
                    choices.Add(pair.Key,new[]{pair.Value,b,c});
            for(int i=0;i<4;i++)
            {
                gain[i]=PlayerPrefs.GetFloat("Volume"+i,1);
                if(Application.platform!=RuntimePlatform.WebGLPlayer)
                {
                    var groups=bank.mixer.FindMatchingGroups("Master/"+busNames[i]);
                    if(groups.Length>0) buses[i]=groups[0];
                }
            }
            for(int i=0;i<2;i++) decks[i]=Source(0,true);
            for(int i=0;i<motors.Length;i++) motors[i]=Source(1,true);
            for(int i=0;i<voices.Length;i++) voices[i]=Source(i<4?3:2,false);
            Debug.Log($"Bay Bay audio: {clips.Count} clips, FX level {Quality}");
        }
        internal static AudioSource MapSource(Transform parent, AudioClip clip, bool loop)
        {
            var a = current.Source(2, loop);
            a.transform.SetParent(parent, false);
            a.clip = clip;
            return a;
        }

        AudioSource Source(int bus,bool loop)
        {
            var g=new GameObject(busNames[bus]); g.transform.SetParent(transform,false);
            var a=g.AddComponent<AudioSource>();
            a.playOnAwake=false; a.loop=loop; a.volume=0; a.outputAudioMixerGroup=buses[bus];
            a.dopplerLevel=0; a.rolloffMode=AudioRolloffMode.Linear; a.minDistance=24; a.maxDistance=275;
            return a;
        }
        // Isolate the five overlapping reveal layers so skipping never stops unrelated UI audio.
        readonly AudioSource[] summonVoices = new AudioSource[5];
        internal static void PrepareSummon(PlaneData[] planes)
        {
            var s=current;
            if(!s)return;
            for(int i=0;i<s.summonVoices.Length;i++) s.summonVoices[i] ??= s.Source(3,false);
            void Warm(string cue)
            {
                if(s.clips.TryGetValue(cue,out var clip) && clip.loadState==AudioDataLoadState.Unloaded)
                    clip.LoadAudioData();
            }
            foreach(var key in new[]{"Charge","Thunder","Choir","Bell","WinTone","Spark","Start","Pop","Fly"}) Warm(key);
            foreach(var p in planes)
            {
                var fx=AircraftFX.Find(p.name);
                if(fx!=null){Warm(fx.Fly);Warm(fx.E);Warm(fx.Motor);}
            }
        }

        internal static void Summon(int layer, string cue, float volume)
        {
            var s = current;
            var voice = s.summonVoices[layer] ??= s.Source(3, false);
            voice.Stop();
            voice.clip = s.clips[cue];
            voice.volume = volume * s.gain[3] * s.bank.interfaceGain;
            voice.Play();
        }

        internal static void StopSummon()
        {
            foreach (var voice in current.summonVoices) if (voice) voice.Stop();
        }

        public static void Play(string cue,Vector3 pos,float vol) => current.Fire(cue,pos,vol,false);
        public static void PlayUI(string cue,float vol=.75f)=>current.Fire(cue,default,vol,true);
        void Fire(string cue,Vector3 pos,float vol,bool ui)
        {
            var p=MatchManager.I.Player;
            float d=ui||!p?0:Vector3.Distance(pos,p.Pos);
            bool spatial=d>9;
            if(spatial) vol*=Mathf.Clamp01(1-(d-9)/240);
            vol*=ui?gain[3]*bank.interfaceGain:gain[2]*bank.effects;
            float now=Time.unscaledTime;
            if(vol<.012f || next.TryGetValue((cue,spatial),out var until)&&now<until) return;
            int best=-1;
            float score=vol+(spatial?0:.25f);
            for(int i=ui?0:4;i<(ui?4:voices.Length);i++)
            {
                if(!voices[i].isPlaying){best=i;break;}
                if(priority[i]<score){best=i;score=priority[i];}
            }
            if(best<0) return;
            next[(cue,spatial)]=now+(cue=="Incoming"?1.8f:cue.EndsWith("Fly",System.StringComparison.Ordinal)?.85f:cue=="Tick"?.095f:.045f);
            var clip=clips[cue];
            if(!ui && choices.TryGetValue(cue,out var takes))
            {
                variant.TryGetValue(cue,out int v);
                clip=takes[v]; variant[cue]=(v+1)%takes.Length;
            }
            bool important=cue is Win or Lose or "Incoming" or "Frag" or "Lap";
            if(important) duck=now+(cue is Win or Lose?4:1);
            priority[best]=important?2:vol+(spatial?0:.25f);
            var a=voices[best]; a.Stop(); a.transform.position=pos;
            a.spatialBlend=spatial?.87f:0; a.clip=clip; a.volume=vol;
            a.pitch=ui?1:.96f+(float)random.NextDouble()*.08f;
            a.Play();
        }
        void Music(string name,float target,float dt)
        {
            if(name!=track)
            {
                deck=1-deck; track=name;
                var a=decks[deck]; a.Stop(); a.clip=clips[name]; a.volume=0; a.Play();
            }
            for(int i=0;i<2;i++){
                var a=decks[i];
                float v=i==deck?target*gain[0]*bank.music*(Time.unscaledTime<duck?.32f:1):0;
                a.volume=Mathf.MoveTowards(a.volume,v,dt*.58f);
                if(i!=deck && a.volume==0 && a.isPlaying)a.Stop();
            }
        }
        void Motor(int i,string id,float vol,float pitch,float dt)
        {
            var a=motors[i];
            if(vol>0 && (!a.isPlaying || a.clip!=clips[id])) { a.clip=clips[id]; a.Play(); }
            a.volume=Mathf.Lerp(a.volume,vol*gain[1]*bank.engines,1-Mathf.Exp(-9*dt));
            a.pitch=Mathf.Lerp(a.pitch,pitch,1-Mathf.Exp(-6*dt));
            if(vol==0 && a.volume<.001f && a.isPlaying) a.Stop();
        }
        public static void Kill(PlaneController victim,PlaneController killer)
        {
            if(victim.IsPlayer) current.streak=0;
            if(killer && killer.IsPlayer && victim!=killer) PlayUI(++current.streak>1?"WinTone":"Frag");
        }
        void LateUpdate()
        {
            var mm=MatchManager.I; var p=mm.Player;
            float dt=Time.unscaledDeltaTime;
            var r=mm.Racing && RaceManager.I?RaceManager.I.Me:null;
            bool final=r!=null && r.Lap==RaceManager.Laps;
            string theme=mm.State==MatchState.Menu?menu:!mm.Racing?"Battle":final?"Sprint":RaceManager.Items?"Party":"Race";
            Music(theme,mm.State==MatchState.Ended?0:mm.State==MatchState.Paused?.26f:1,dt);
            if(!MatchManager.Playing || !p || !p.Alive || (r!=null && r.Finished))
            {
                for(int i=0;i<motors.Length;i++)Motor(i,"Idle",0,1,dt);
                if(r!=null && r.Finished && !finished){finished=true; Fx.Finish(p);}
                boosting=braking=drifting=locked=false;
                return;
            }
            float speed=Mathf.Clamp01(r!=null?r.speed/r.top:p.FlightSpeed/p.CruiseSpeed);
            float turn=Mathf.Clamp01(Mathf.Abs(p.steer.x));
            float power=p.Boosting?1:0;
            bool drift=r!=null && r.Drifting;
            var profile=p.SoundProfile;
            var fx=p.Signature;
            float rpm=(.78f+.37f*speed+power*.17f)*profile.pitch;
            Motor(0,"Idle",.44f-speed*.26f,rpm,dt);
            Motor(1,profile.motor,speed*.59f,rpm,dt);
            Motor(2,"Wind",speed*speed*(.33f+.15f*turn),.78f+speed*.36f,dt);
            Motor(3,fx?.Burn ?? "Burn",power*.69f,profile.pitch,dt);
            Motor(4,fx?.Skid ?? "Skid",drift?.49f:.12f*turn*speed,1+turn*.22f,dt);
            Motor(5,"Hiss",p.brake?.23f:power*.18f,.75f+speed*.25f,dt);
            if(boosting!=p.Boosting)
            {
                if(p.Boosting){if(r==null)Play(fx?.Boost ?? "Dash",p.Pos,.67f); CameraRig.Shake(.17f);}
                else Play(fx?.Mini ?? "Rush",p.Pos,.36f);
            }
            if(p.brake && !braking) Play("Brake",p.Pos,.39f);
            if(drift && !drifting) Play(fx?.Drift ?? "Drift",p.Pos,.5f);
            if(!locked && p.lockTarget && p.assist) PlayUI("Lock",.32f);
            locked=p.lockTarget && p.assist;
            boosting=p.Boosting; braking=p.brake; drifting=drift;
            if(r==null)
            {
                if(p.Hp<p.maxHp*.25f && Time.time>alert){PlayUI("Alarm");alert=Time.time+3;}
            }
            else
            {
                if(final && lap!=r.Lap) PlayUI("Lap");
                if(r.rank<rank && RaceManager.I.Clock>2)PlayUI("Pass",.47f);
                rank=r.rank; lap=r.Lap;
            }
        }
    }
}
