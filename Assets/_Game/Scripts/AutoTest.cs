#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace BayBay
{
    /// Kiểm thử tự động (chỉ có trong development build):
    /// BayBay.exe -autotest <thư mục ảnh> [-plane 0..13] [-fast 1]
    public partial class AutoTest : MonoBehaviour
    {
        internal static int PreviewForm { get; private set; }
        static string Arg(string n) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (Arg("-autotest") != null) DontDestroyOnLoad(new GameObject("AutoTest", typeof(AutoTest))); }

        // -flightkeys 1 -mode 0|1|2: exercise the actual player controllers in a Windows development build.
        IEnumerator CheckFlightKeys(MatchManager mm)
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            keyboard.MakeCurrent();
            mouse.MakeCurrent();
            while (mm.Racing && RaceManager.I.Clock < .45f) yield return null;
            var plane = mm.Player;
            var racer = mm.Racing ? RaceManager.I.Me : null;
            bool Steering() => racer != null ? racer.gas && racer.steer > 0 : plane.boost && plane.strafe > 0;
            bool Idle() => racer != null ? !racer.gas && racer.steer == 0 && !racer.drift && !racer.brake :
                !plane.fire && !plane.boost && !plane.brake && plane.strafe == 0;
            void Press()
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.D, Key.K));
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
            }
            Press();
            yield return new WaitForSeconds(.1f);
            bool moved = Steering();
            mm.SendMessage("OnApplicationFocus", false);
            yield return null;
            bool cleared = Idle() && !FlightKeys.Enabled;
            mm.SendMessage("OnApplicationFocus", true);
            yield return null;
            bool clean = Idle() && FlightKeys.Enabled;
            Press();
            yield return new WaitForSeconds(.1f);
            bool resumed = Steering();
            mm.TogglePause();
            yield return null;
            bool paused = Idle() && !FlightKeys.Enabled;
            mm.TogglePause();
            Debug.Log($"KEYCHECK {MatchManager.Mode} moved={moved} cleared={cleared} clean={clean} resumed={resumed} paused={paused}");
            Application.Quit(moved && cleared && clean && resumed && paused ? 0 : 1);
        }

        // -flightcheck 1 trên sân trống với mục tiêu đứng yên.
        IEnumerator FlightCheck(PlaneController p)
        {
            foreach (var plane in PlaneController.Planes)
            {
                plane.GetComponent<BotBrain>().enabled = false;
                plane.GetComponent<Rigidbody>().constraints = RigidbodyConstraints.FreezeAll;
                plane.fire = false;
            }
            yield return new WaitForSeconds(3);
            var target = PlaneController.Planes.First(o => o.team != p.team);
            var origin = Enumerable.Range(-10, 21).Select(i => new Vector3(-90, 58, i*14))
                .First(a => ArenaGrid.Clear(a, a + Vector3.right * 160, 6));
            void Place(PlaneController o, Vector3 v) => o.GetComponent<Rigidbody>().position = o.transform.position = v;
            Place(p, origin);
            Place(target, origin + Vector3.right * 90);
            yield return new WaitForFixedUpdate();
            p.aimPoint = target.Pos;
            bool ok = !p.UseSkill(3);
            p.command=0;
            ok &= p.UseSkill(2) && !p.UseSkill(2);
            float before=p.Hp;
            p.Strike(100,target,p.Forward);
            ok &= before==p.Hp;
            yield return new WaitForSeconds(.55f);
            ok &= p.UseSkill(0) && !p.UseSkill(0);
            yield return new WaitForSeconds(.8f);
            ok &= p.UseSkill(1);
            if(p.data.name=="Mirage")ok &= p.Intercept() && p.Intercept() && !p.Intercept();
            if(p.data.name=="Kite")
            {
                yield return new WaitForSeconds(.4f);
                ok &= p.UseSkill(1) && !p.UseSkill(1);
            }
            yield return new WaitForSeconds(.5f);
            using(var ms=new System.IO.MemoryStream())
            {
                var w=new System.IO.BinaryWriter(ms);
                p.WriteAim(w);p.WriteState(w);ms.Position=0;
                var reader=new System.IO.BinaryReader(ms);
                p.ReadAim(reader);p.ReadState(reader);
                ok &= ms.Position==ms.Length;
            }
            for(int n=0;n<9 && p.Charge<100;n++){p.Gain(14); yield return new WaitForSeconds(1.02f);}
            ok &= p.UseSkill(3) && p.Charge==0;
            yield return new WaitForSeconds(3);
            Debug.Log($"FLIGHTCHECK {p.data.name} ok={ok} Q={p.Skill(0).id} E={p.Skill(1).id} C={p.Skill(2).id} Ultimate={p.Skill(3).id} hp={p.Hp} dps={p.data.DPS}");
            Application.Quit(ok ? 0 : 1);
        }

        /// Viễn chinh: -exp NORMAL_01_01,ELITE_01_07 -stars 1 [-speed 4] [-shots 1]; máy lái thay người chơi, "menu" để chụp các màn chọn ải.
        IEnumerator Expedition(MatchManager mm, int plane, string dir, string ids, int stars, Action<string> shot)
        {
            ExpProgress.Dry = true;
            foreach (var id in ids.Split(','))
            {
                if (id == "menu")
                {
                    ExpProgress.OpenAll = true; HUD.I.SendMessage("OpenExpedition"); yield return new WaitForSeconds(1); shot("menu_types"); yield return null; yield return null;
                    foreach (var (t, c, k) in new[] { (ExpType.Normal, 1, 1), (ExpType.Elite, 3, 7), (ExpType.Race, 2, 3), (ExpType.Normal, 6, 7) }) { HUD.I.TestMap(t, c, k); yield return new WaitForSeconds(k == 7 ? 3 : 1); shot($"menu_{t}_{c}_{k}"); yield return null; }
                    continue;
                }
                var s = ExpCatalog.ById(id); mm = MatchManager.I; HUD.I.TestStage(s, stars); yield return null; mm.StartMatch(plane); yield return null;
                if (s.IsRace) RaceManager.I.Me.bot = true;
                else { mm.Player.GetComponent<PlayerInput>().enabled = false; var b = mm.Player.gameObject.AddComponent<PilotBrain>(); b.skills = true; b.aimError = .012f; b.weave = .25f; if (ExpeditionRun.I.Zone.w > 0) b.hold = ExpeditionRun.I.Zone; if (Arg("-god") != null) mm.Player.Tune(20, 2.2f, 1, 1); }
                float beamAt = 0; string lastAlert = "";
                float speed = float.Parse(Arg("-speed") ?? "4"), next = 0, wall = Time.unscaledTime; int n = 0; string goal = "";
                while (mm.State != MatchState.Ended && Time.unscaledTime - wall < 200)
                {
                    float t = s.IsRace ? RaceManager.I.Clock : ExpeditionRun.I.Clock; Time.timeScale = speed; if (Arg("-god") != null && !s.IsRace && ExpeditionRun.I.Boss is { } boss && boss) mm.Player.GetComponent<PilotBrain>().prey = boss.Extras.FirstOrDefault() ?? (boss.Phase >= 3 ? boss.Parts.LastOrDefault() : boss.Parts.FirstOrDefault(p => p && p.Alive)); goal = s.IsRace ? ExpeditionRace.I.Goal : ExpeditionRun.I.Goal;
                    if (t >= next) { next = Mathf.Max(next, t) + float.Parse(Arg("-every") ?? "15"); Debug.Log($"EXP {id} t={t:0} goal={goal} foes={PlaneController.Planes.Count(p => p.team == Team.Red && p.Alive)} hp={mm.Player.Hp:0} pos={mm.Player.Pos:0}" + (!s.IsRace && ExpeditionRun.I.Boss ? $" boss={ExpeditionRun.I.Boss.Hp:0}/{ExpeditionRun.I.Boss.maxHp:0} phase={ExpeditionRun.I.Boss.Phase} parts={ExpeditionRun.I.Boss.Parts.Count(p => p && p.Alive)}" : "")); if (Arg("-shots") != null) { Time.timeScale = 1; yield return null; shot($"{id}_{n++:00}"); yield return null; } }
                    if (Arg("-god") != null && !s.IsRace && ExpeditionRun.I.Alert is { } al && al != lastAlert) { lastAlert = al; if (al.StartsWith("LASER") || al.StartsWith("PHÁO TẬN")) beamAt = t + (al[0] == 'L' ? 2.3f : 4); }
                    if (beamAt > 0 && t > beamAt) { beamAt = 0; Time.timeScale = .2f; shot($"{id}_beam{n++:00}"); yield return null; yield return null; }
                    yield return null;
                }
                Time.timeScale = 1; Debug.Log($"EXPEND {id} stars={stars} state={mm.State} win={MatchManager.ExpResult.win} reason={mm.EndReason} t={(s.IsRace ? RaceManager.I.Clock : ExpeditionRun.I.Clock):0} limit={s.limit} kills={mm.Player.Kills} deaths={mm.Player.Deaths} dmg={mm.Player.DamageDealt:0} last={goal}");
                yield return new WaitForSeconds(.6f); shot($"{id}_end"); yield return null; mm.Restart(false); yield return new WaitForSeconds(1.2f); shot($"{id}_back"); yield return null;
            }
            Application.Quit();
        }

        /// Chơi chung trên một máy: -net host|join -code 4321 -humans 3 [-swap 1] [-leave <giây>] [-rounds 2]
        IEnumerator Net(string role, int plane, string dir)
        {
            System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            NetLink.TestLag = int.Parse(Arg("-lag") ?? "0"); NetLink.TestLoss = int.Parse(Arg("-loss") ?? "0");
            RoomService.Local = Arg("-cloud") == null; RoomService.LocalCode = Arg("-code") ?? "4321";
            MatchManager mm; var net = NetGame.I; string who = role + plane; float Now() => (float)(DateTime.UtcNow - DateTime.UtcNow.Date).TotalSeconds;
            void Shot(string n) => ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, $"net_{who}_{n}.png"));
            bool verifyDraw=role=="join" && Arg("-verifyDraw")!=null && AuthClient.ServerUrl=="http://127.0.0.1:18765";
            if(verifyDraw)
            {
                string uid="NET"+Guid.NewGuid().ToString("N").Substring(0,8);
                bool ok=false;
                yield return AuthClient.Register(uid,uid+"@example.invalid",Guid.NewGuid().ToString("N"),(success,err)=>ok=success);
                if(ok)yield return AuthClient.FetchBootstrap((success,err)=>ok=success);
                if(ok)yield return AuthClient.SetGachaTarget("lim_s1","PhantomX",(success,err)=>ok=success);
                if(ok)yield return AuthClient.PullGacha("lim_s1",1,(success,result,err)=>ok=success && AuthClient.Owns("PhantomX"));
                if(!ok){Debug.LogError("NET draw failed");Application.Quit(1);yield break;}
                HUD.I.ApplyServerBootstrapToUI();
            }
            NetGame.PlayerName = "Test " + plane; HUD.I.Pick(plane);
            yield return new WaitForSeconds(role == "host" ? .5f : 2);
            if (role == "host") { net.SetMode((GameMode)int.Parse(Arg("-mode") ?? "0")); net.Create(); } else net.Join(Arg("-code") ?? "4321");
            for (float t = 0; t < 25 && !net.Joined; t += Time.unscaledDeltaTime) yield return null;
            Debug.Log($"NET joined={net.Joined} code={net.Code} seat={net.MySeat} status={net.Status}");
            if (!net.Joined) { Application.Quit(); yield break; }
            if (verifyDraw)
            {
                yield return AuthClient.Equip("PhantomX",(ok,msg)=>Debug.Log($"NET equipped={ok} plane={net.Room[net.MySeat].plane}"));
            }
            if (Arg("-swap") != null) { net.Swap(); yield return new WaitForSeconds(1); Debug.Log($"NET swapped seat={net.MySeat}"); }
            float leave = float.Parse(Arg("-leave") ?? "9999");
            for (int round = 1; round <= int.Parse(Arg("-rounds") ?? "1"); round++)
            {
                if (role == "host") { while (net.Humans < int.Parse(Arg("-humans") ?? "2")) yield return null; yield return new WaitForSeconds(.5f); Shot("lobby_wait"); int g = net.Guests; bool early = net.AllReady; if (!early) { net.StartMatch(); Debug.Log($"NET early start blocked={!net.InMatch} ready={net.ReadyGuests}/{g}"); } else Debug.Log("NET everyone was ready already"); while (!net.AllReady) yield return null; Debug.Log($"NET all ready {net.ReadyGuests}/{net.Guests}"); yield return new WaitForSeconds(1); Shot("lobby"); yield return new WaitForSeconds(.5f); net.StartMatch(); }
                else { float w = Time.unscaledTime + 2 + plane; while (net.InMatch || Time.unscaledTime < w) { if (MatchManager.I.State == MatchState.Playing) break; yield return null; } Shot("before_ready"); yield return new WaitForSeconds(.3f); net.SetReady(true); yield return new WaitForSeconds(.4f); Debug.Log($"NET ready={net.Ready}"); Shot("ready"); }
                while (!(MatchManager.I && MatchManager.I.State == MatchState.Playing)) yield return null;
                yield return null;
                mm = MatchManager.I;
                if (mm.Racing) { yield return RaceRun(dir, $"net_{who}_r{round}", float.Parse(Arg("-leave") ?? "9999")); if (!NetGame.Online) { Debug.Log($"NET dropped status={net.Status}"); yield return new WaitForSeconds(1); Application.Quit(); yield break; } yield return new WaitForSeconds(role == "host" ? 2.5f : 1.5f); net.BackToRoom(); yield return new WaitForSeconds(1); Debug.Log($"NET room joined={net.Joined} humans={net.Humans} mode={MatchManager.Mode}"); continue; }
                mm.Player.GetComponent<PlayerInput>().enabled = false; mm.Player.gameObject.AddComponent<BotBrain>().lane = new Vector3(0, ArenaGrid.MidY, 0);
                float next = 0; int shots = 0;
                while (mm && mm.State == MatchState.Playing)
                {
                    if (mm.Elapsed > leave) { Debug.Log("NET leaving"); net.Leave(); yield return new WaitForSeconds(1); Application.Quit(); yield break; }
                    if (Time.time > next)
                    {
                        next = Time.time + .1f;
                        Debug.Log($"NETPOS {Now():0.000} {string.Join(" ", mm.Slots.Select(p => $"{p.Pos.x:0.0},{p.Pos.y:0.0},{p.Pos.z:0.0},{p.Hp:0},{p.Deaths}"))} {mm.blueBase.Hp:0} {mm.redBase.Hp:0} {mm.Elapsed:0.0} {1 / Time.smoothDeltaTime:0}");
                    }
                    if (mm.Elapsed > 4 + shots * 5 && shots < 4) Shot($"r{round}_{shots++}");
                    yield return null;
                }
                if (!mm) { yield return new WaitForSeconds(1); Debug.Log($"NET dropped state={MatchManager.I.State} status={net.Status}"); Shot("dropped"); yield return new WaitForSeconds(1); Application.Quit(); yield break; }
                Debug.Log($"NET end round={round} winner={mm.Winner} reason={mm.EndReason} t={mm.Elapsed:0} kills={mm.kills[0]}-{mm.kills[1]} base={mm.blueBase.Hp:0}/{mm.redBase.Hp:0} " + string.Join(" ", mm.Slots.Select(p => $"{p.DisplayName}:{p.Kills}/{p.Deaths}/{p.DamageDealt:0}")));
                yield return new WaitForSeconds(1.5f); Shot($"end{round}"); yield return new WaitForSeconds(role == "host" ? 1.5f : .5f);
                net.BackToRoom(); yield return new WaitForSeconds(1);
                Debug.Log($"NET room joined={net.Joined} humans={net.Humans}");
            }
            Application.Quit();
        }

        /// Bot lái thay người chơi, ghi số liệu và chụp ảnh.
        IEnumerator RaceRun(string dir, string tag, float leave)
        {
            yield return null; var rm = RaceManager.I; rm.Me.bot = true; Time.timeScale = NetGame.Online ? 1 : float.Parse(Arg("-speed") ?? "1"); int n = 0; float next = 0, sec = 0, cut = float.Parse(Arg("-cut") ?? "9999"); int frames = 0; float real = Time.realtimeSinceStartup;
            foreach (var r in rm.Racers) Debug.Log($"RACE {r.slot} {r.plane.data.name} top={r.top:0.0} turn={r.turn:0.0} charge={r.charge:0.00} local={r.local} bot={r.bot}");
            while (rm && MatchManager.I.State == MatchState.Playing)
            {
                frames++;
                if (rm.Clock > cut) { cut = 9999; Debug.Log("NET cut"); NetGame.I.TestCut(); }
                if (rm.Clock > leave) { NetGame.I.Leave(); yield return new WaitForSeconds(1); yield break; }
                if (rm.Clock > next) { next += 7; ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, $"{tag}_{n++:00}.png")); }
                if (rm.Clock > sec) { sec += .5f; Debug.Log($"RACEPOS {(DateTime.UtcNow - DateTime.UtcNow.Date).TotalSeconds:0.00} {rm.Clock:0.0} " + string.Join(" ", rm.Racers.Select(r => $"{r.total:0}/{r.lat:0}/{r.speed:0}{(r.Drifting ? "D" : "")}{(r.Nitro ? "N" : "")}{(r.Spinning ? "S" : "")}{(r.Ufo ? "U" : "")}"))); }
                yield return null;
            }
            if (!rm) yield break;
            Debug.Log($"RACE hits={rm.Hits} skills={rm.SkillsUsed} fps={frames / (Time.realtimeSinceStartup - real):0} end " + string.Join(" ", rm.Order.Select(r => $"{r.rank}:{r.plane.DisplayName}:{r.finish:0.00}")));
            yield return new WaitForSecondsRealtime(1); ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, tag + "_end.png"));
        }

        IEnumerator Start()
        {
            Application.runInBackground = true;
            string dir = Arg("-autotest"); int plane = int.Parse(Arg("-plane") ?? "0"); bool fast = Arg("-fast") != null;
            // A hidden Windows player has no usable swap chain. Capture the game
            // camera separately for model and effect checks without the UI layer.
            RenderTexture view = null;
            if (Arg("-camera") != null)
            {
                view = new RenderTexture(int.Parse(Arg("-viewWidth")??"960"),int.Parse(Arg("-viewHeight")??"540"),24);
                Camera.main.targetTexture = view;
            }
            void Shot(string n)
            {
                string path = System.IO.Path.Combine(dir, n + ".png");
                if (!view) { ScreenCapture.CaptureScreenshot(path); return; }
                var previous = RenderTexture.active;
                Canvas.ForceUpdateCanvases();
                Camera.main.Render();
                RenderTexture.active = view;
                var pixels = new Texture2D(view.width, view.height, TextureFormat.RGB24, false);
                pixels.ReadPixels(new Rect(0,0,view.width,view.height),0,0);
                RenderTexture.active = previous;
                System.IO.File.WriteAllBytes(path,pixels.EncodeToPNG());
                Destroy(pixels);
            }
            var mm = MatchManager.I;
            if(Arg("-uiReview")!=null)
            {
                yield return HUD.I.ReviewFlightUI(Shot,Arg("-uiReview"));
                Application.Quit();
                yield break;
            }
            if (Arg("-arena") != null)
            {
                yield return ArenaTest(Arg("-arena"),Arg("-guest")!=null,Arg("-code")??"7532",Shot);
                yield break;
            }
            if (Arg("-trial") != null)
            {
                yield return TrialFlightTest.Run(Arg("-trial"),plane,Shot);
                yield break;
            }
            if (Arg("-net") != null) { yield return Net(Arg("-net"), plane, dir); yield break; }
            if (int.TryParse(Arg("-form"), out int form)) PreviewForm = form;
            if (Arg("-exp") != null) { yield return Expedition(mm, plane, dir, Arg("-exp"), int.Parse(Arg("-stars") ?? "1"), Shot); yield break; }
            int mode = int.Parse(Arg("-mode") ?? "0"); NetGame.I.SetMode((GameMode)mode); yield return null;
            HUD.I.Pick(plane);
            yield return new WaitForSeconds(1);
            if (Arg("-kitdemo") != null && view)
            {
                var ui=HUD.I.GetComponent<Canvas>();
                ui.renderMode=RenderMode.ScreenSpaceCamera; ui.worldCamera=Camera.main; ui.planeDistance=Camera.main.nearClipPlane+.02f;
                mm.StartMatch(plane);
                yield return new WaitForSeconds(mode==0?2.6f:.65f);
                if(mode==0)
                {
                    var pilot=mm.Player;
                    Shot($"ready{plane}"); pilot.UseSkill(0); pilot.command=1; pilot.UseSkill(2);
                    yield return new WaitForSeconds(.19f); Shot($"hud{plane}");
                    pilot.UseSkill(3,true);
                    yield return new WaitForSeconds(.22f); Shot($"ult{plane}");
                }
                else
                {
                    RaceManager.I.Me.bot=true; Time.timeScale=3;
                    yield return new WaitForSeconds(11); Shot($"racekit{mode}");
                }
                Application.Quit(); yield break;
            }
            if (Arg("-flightkeys") != null)
            {
                mm.StartMatch(plane);
                yield return CheckFlightKeys(mm);
                yield break;
            }
            if (mode > 0) { Shot($"race{mode}_menu"); yield return new WaitForSeconds(.5f); mm.StartMatch(plane); yield return RaceRun(dir, "race" + mode, 9999); yield return new WaitForSeconds(1); Application.Quit(); yield break; }
            if (!fast) { Shot("0_menu"); yield return new WaitForSeconds(.5f); }
            mm.StartMatch(plane);
            mm.Player.GetComponent<PlayerInput>().enabled = false;
            mm.Player.gameObject.AddComponent<BotBrain>().lane = new Vector3(0, ArenaGrid.MidY, 0);
            if (Arg("-flightcheck") != null) { Time.timeScale=5; yield return FlightCheck(mm.Player); yield break; }
            if (Arg("-skills") != null)
            {
                var me0 = mm.Player; me0.GetComponent<BotBrain>().enabled = false;
                while (mm.Elapsed < 3) yield return null;
                foreach (var p in PlaneController.Planes.Where(p => p != me0)) { p.GetComponent<BotBrain>().enabled = false; p.fire = false; }
                {
                    // Bắn thẳng vào căn cứ địch trong 2 giây để đo sát thương súng.
                    var b = mm.redBase; float d0 = me0.DamageDealt; int fr = 0;
                    me0.GetComponent<Rigidbody>().position = me0.transform.position = b.Pos - Vector3.right * 120;
                    for (float t = 0; t < 2; t += Time.deltaTime) { me0.brake = true; me0.aimPoint = b.Pos; me0.fire = true; fr++; yield return null; }
                    me0.fire = false; yield return new WaitForSeconds(.6f);
                    Debug.Log($"GUN {me0.data.name} dealt={me0.DamageDealt - d0:0} expect={me0.data.damage * 2 / me0.data.fireInterval * (me0.data.alternateMuzzles ? 1 : 2):0} fps={fr / 2}");
                }
                for (int k = 0; k < 2; k++)
                {
                    var foe = PlaneController.Planes.First(p => p.team != me0.team); var ally = PlaneController.Planes.First(p => p.team == me0.team && p != me0);
                    foe.GetComponent<Rigidbody>().position = foe.transform.position = me0.Pos + me0.Forward * 70; ally.TakeDamage(ally.Hp * .5f, null); me0.aimPoint = foe.Pos; me0.lockTarget = foe;
                    float a = foe.Hp, b = ally.Hp; yield return null; yield return null; me0.UseSkill(k, true); Debug.Log($"SKILLNOW {me0.Skill(k).id} foe {a:0}->{foe.Hp:0} slow={foe.Slowed} dist={Vector3.Distance(foe.Pos, me0.Pos):0} shield={me0.Shielded}/{ally.Shielded} allydist={Vector3.Distance(ally.Pos, me0.Pos):0}");
                    for (int s = 0; s < 4; s++) { yield return new WaitForSeconds(s==0 ? .14f : .4f); Shot($"skill{plane}_{k}{s}"); }
                    yield return new WaitForSeconds(1.2f);
                    Debug.Log($"SKILL {me0.data.name} {me0.Skill(k).id} foe {a:0}->{foe.Hp:0} slow={foe.Slowed} ally {b:0}->{ally.Hp:0} cloak={me0.Cloaked} shield={me0.Shielded}/{ally.Shielded}");
                }
                Application.Quit(); yield break;
            }
            if (!fast)
                foreach (var t in new[] { 1.5f, 4, 7, 9, 12, 16, 22, 30 })
                {
                    while (mm.Elapsed < t) yield return null;
                    Shot($"play_{t:00}"); yield return null;
                }
            int stuck = 0; var last = PlaneController.Planes.ToDictionary(p => p, p => p.Pos); float nextCheck = 0;
            Time.timeScale = fast ? 4 : 5;
            while (mm.State == MatchState.Playing)
            {
                if (Time.time > nextCheck)
                {
                    nextCheck = Time.time + 2;
                    foreach (var p in PlaneController.Planes) { if (p.Alive && mm.Elapsed > 3 && Vector3.Distance(p.Pos, last[p]) < 12) { stuck++; Debug.Log($"STUCK {p.data.name} {p.Pos:0} v={p.Velocity.magnitude:0} fwd={p.Forward:0.0} brake={p.brake} slow={p.Slowed} hp={p.Hp / p.maxHp:0.0} steer={p.steer:0.0} blocked={ArenaGrid.I.blocked[ArenaGrid.Index(p.Pos)]} tgt={(p.lockTarget ? Vector3.Distance(p.lockTarget.Pos, p.Pos) : 0):0}"); } last[p] = p.Pos; }
                }
                yield return null;
            }
            Time.timeScale = 1;
            Debug.Log($"AUTOTEST stuck={stuck}");
            Debug.Log($"AUTOTEST winner={mm.Winner} reason={mm.EndReason} t={mm.Elapsed:0} kills={mm.kills[0]}-{mm.kills[1]} base={mm.blueBase.Hp:0}/{mm.redBase.Hp:0}");
            foreach (var p in PlaneController.Planes)
                Debug.Log($"AUTOTEST {p.team} {p.data.name} K{p.Kills} D{p.Deaths} dmg={p.DamageDealt:0}");
            yield return new WaitForSeconds(1);
            if (!fast) { Shot("9_end"); yield return new WaitForSeconds(1); }
            // Chơi lại rồi giả lập phím/chuột thật để kiểm tra điều khiển của người chơi.
            mm.Restart(true);
            yield return new WaitForSeconds(1);
            mm = MatchManager.I; var me = mm.Player; var from = me.Pos;
            var kb = InputSystem.AddDevice<Keyboard>(); var mouse = InputSystem.AddDevice<Mouse>();
            kb.MakeCurrent(); mouse.MakeCurrent();
            var aim = new Vector2(Screen.width * .8f, Screen.height * .6f);
            for (float t = 0; t < 2.2f; t += Time.deltaTime)
            {
                InputSystem.QueueStateEvent(kb, t > 1.8f ? new KeyboardState(Key.W, Key.E) : new KeyboardState(Key.W));
                InputSystem.QueueStateEvent(mouse, new MouseState { position = aim }.WithButton(MouseButton.Left));
                kb.MakeCurrent(); mouse.MakeCurrent();
                yield return null;
            }
            Debug.Log($"AUTOTEST input state={mm.State} moved={me.Pos - from} forward={me.Forward} boosting={me.Boosting} energy={me.Energy:0.00} fire={me.fire} skill2cd={me.CooldownLeft(1):0.0} bullets={FindObjectsByType<Projectile>(FindObjectsSortMode.None).Length}");
            mm.TogglePause(); yield return null; bool paused = mm.State == MatchState.Paused && Time.timeScale == 0; mm.TogglePause();
            Debug.Log($"AUTOTEST pause={paused} resumed={mm.State == MatchState.Playing}");
            Application.Quit();
        }
    }
}
#endif
