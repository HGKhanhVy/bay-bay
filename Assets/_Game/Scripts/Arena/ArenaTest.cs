using InputField = TMPro.TMP_InputField;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BayBay
{
    public partial class MatchManager
    {
        internal void TestArenaEnd()
        {
            if(Deathmatch)
            {
                Elapsed=config.matchSeconds;
                CheckTimeResult();
                Debug.Log("ARENA overtime="+Playing);
                kills[0]++;
                CheckTimeResult();
            }
            else redBase.TakeDamage(redBase.maxHp+1,null);
        }
    }

    // Extra loopback clients exercise full 6/10-seat barriers without running ten renderers.
    public partial class NetGame
    {
        internal IEnumerator TestRoster(Action<string> shot)
        {
            int plane=Array.FindIndex(MatchManager.I.config.planes,p=>MatchManager.Starter(p.name));
            var links=new System.Collections.Generic.List<NetLink>();
            int launched=0;
            void Connect(int i)
            {
                var test=NetLink.JoinLocal((ushort)(20000+int.Parse(Code)));
                links.Add(test);
                test.Connected=_=>test.Send(0,Pack(Msg.Hello,w=>{
                    w.Write(Version); w.Write("Pilot "+i); w.Write((byte)plane);
                    w.Write(100+i); w.Write(QueueKey);
                }),true);
                test.Received=(_,data)=>{
                    switch((Msg)data[0])
                    {
                        case Msg.Start:
                            test.Send(0,Pack(Msg.Loaded,w=>w.Write(round)),true);
                            break;
                        case Msg.Launch: launched++; break;
                    }
                };
            }
            try
            {
                for (int i=0; i<Seats-3; i++) Connect(i);
                bool last=false;
                while (Searching)
                {
                    foreach(var c in links)c.Tick();
                    if (Humans==Seats-1 && !last)
                    {
                        last=true;
                        yield return new WaitForSecondsRealtime(.5f);
                        Debug.Log($"ARENA short {Humans}/{Seats} blocked={Searching && !InMatch && !Picking}");
                        shot("short");
                        Connect(Seats-3);
                    }
                    yield return null;
                }
                foreach(var c in links)
                    c.Send(0,Pack(Msg.LockPlane,w=>{
                        w.Write(round); w.Write((byte)plane); w.Write(""); w.Write((byte)1);
                    }),true);
                while (launched<links.Count && Joined)
                {
                    foreach(var c in links)c.Tick();
                    yield return null;
                }
                Debug.Log($"ARENA released {launched}/{links.Count} simulated clients");
                while (Joined && MatchManager.Playing)
                {
                    foreach(var c in links)c.Tick();
                    yield return null;
                }
            }
            finally { foreach(var c in links)c.Dispose(); }
        }
    }

    public partial class AutoTest
    {
        IEnumerator ArenaTest(string scenario,bool guest,string code,Action<string> shot)
        {
            RoomService.Local=true;
            RoomService.LocalCode=code;
            var net=NetGame.I;
            var game=MatchManager.I;
            var hud=HUD.I;
            void Click(string id)
            {
                var b=GameObject.Find(id).GetComponent<Button>();
                if(!b.IsInteractable()) throw new InvalidOperationException(id);
                b.onClick.Invoke();
            }
            IEnumerator Wait(Func<bool> predicate,float seconds)
            {
                float limit=Time.unscaledTime+seconds;
                while (!predicate() && Time.unscaledTime<limit) yield return null;
                if (!predicate()) {Debug.LogError("ARENA timeout "+net.Status); Application.Quit(2);}
            }
            yield return new WaitForSeconds(.6f);
            var canvas=hud.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceCamera;
            canvas.worldCamera=Camera.main;
            canvas.planeDistance=Camera.main.nearClipPlane+.02f;
            hud.SendMessage("OpenArena");
            yield return new WaitForSeconds(.25f);
            shot("menu");
            int n=scenario[0]-'0';
            bool queue=scenario.EndsWith("q");
            bool pair=Arg("-pair")!=null;
            bool ok=true;
            net.TestLoadDelay=guest ? 2f : .3f;
            if(guest && !queue)
            {
                GameObject.Find("ArenaCode").GetComponent<InputField>().text=code;
                Click("ArenaJoin");
            }
            else
            {
                if(n!=6 && scenario.Length>2 && char.IsDigit(scenario[2])) net.ForcedField=(ArenaField)(scenario[2]-'0');
                if(n==6) Click("Option"+(6+scenario[1]-'0'));
                else
                {
                    if(n==5) Click("Option1");
                    Click("Option"+((n==1?4:2)+(scenario[1]=='d'?0:1)));
                }
                yield return null;
                shot("selection");
                if (queue && guest)
                    RoomService.TestQueue=net.QueueKeyFor(n==6?new ArenaRules(-1,false,(RaceChoice)(scenario[1]-'0')):new ArenaRules(n,scenario[1]=='d'));
                Click(queue?"ArenaRandom":"ArenaCreate");
            }
            yield return Wait(()=>net.Joined,25);
            yield return new WaitForSecondsRealtime(.22f);
            if(queue)
            {
                shot("queue");
                if (!guest && pair && net.Room.Length>2)
                {
                    yield return Wait(()=>net.Humans==2,25);
                    net.StartCoroutine(net.TestRoster(shot));
                }
                if(!pair)
                {
                    yield return new WaitForSecondsRealtime(.45f);
                    Click("ArenaCancel");
                    yield return null;
                    ok=!net.Joined && !net.Searching && !net.Busy && !NetGame.Online;
                    Debug.Log("ARENA cancel "+ok);
                    Application.Quit(ok?0:1);yield break;
                }
            }
            else
            {
                if(!guest && pair) yield return Wait(()=>net.Humans==2,24);
                ok &= !net.Picking && !MatchManager.Playing;
                if(guest)
                {
                    yield return new WaitForSecondsRealtime(.65f);
                    net.SetReady(true);
                }
                else
                {
                    if(pair && !net.AllReady) { net.StartMatch(); ok &= !net.Picking; }
                    yield return Wait(()=>net.AllReady,20);
                    yield return new WaitForSecondsRealtime(.25f);
                    shot("seats");
                    net.StartMatch();
                }
            }
            yield return Wait(()=>net.Picking,45);
            yield return new WaitForSecondsRealtime(.35f);
            ok &= !net.Ready && (!queue || net.Humans==net.Room.Length);
            shot("pick");
            Debug.Log($"ARENA joined seat={net.MySeat} size={net.Room.Length} humans={net.Humans} rules={net.Arena.Summary} random={net.MatchedRoom}");
            if(guest) yield return new WaitForSecondsRealtime(1.1f);
            hud.SendMessage("ConfirmAircraft");
            if(!guest && pair)
            {
                yield return new WaitForSecondsRealtime(.42f);
                shot("locked");
                ok &= net.Picking && !MatchManager.Playing;
            }
            yield return Wait(()=>net.Phase==ArenaPhase.Loading,25);
            yield return new WaitForSecondsRealtime(.12f);
            shot("loading");
            ok &= !MatchManager.Playing && game.Elapsed==0 && Time.timeScale==0;
            if(!guest && pair) {
                yield return new WaitForSecondsRealtime(.8f);
                ok &= !MatchManager.Playing && game.Elapsed==0 && net.Confirmed<net.Humans;
                Debug.Log($"ARENA load barrier {ok} {net.Confirmed}/{net.Humans}");
            }
            yield return Wait(()=>MatchManager.Playing,20);
            yield return new WaitForSeconds(.75f);
            shot("match");
            ok &= Time.timeScale==1 && game.Slots.Length==(n==6?6:n*2) && game.Racing==(n==6);
            if(n!=6)
            {
                ok &= game.Slots.Count(p=>p.team==Team.Blue)==n && game.Deathmatch==(scenario[1]=='d');
                ok &= game.blueBase.gameObject.activeSelf!=game.Deathmatch;
                if(scenario.Length>2 && char.IsDigit(scenario[2]))ok &= (int)game.Field==scenario[2]-'0';
                ok &= game.Slots.All(p=>p.Alive);
                Debug.Log($"ARENA map={game.FieldName} death={game.Deathmatch} players={game.Slots.Length} pos={game.Player.Pos}");
                if(!guest) { yield return new WaitForSeconds(1.5f); game.TestArenaEnd(); }
                yield return Wait(()=>game.State==MatchState.Ended,9);
                yield return new WaitForSeconds(.4f);
                shot("result");
                ok &= game.Winner==Team.Blue;
            }
            else
            {
                Debug.Log($"ARENA race={MatchManager.Mode} size={game.Slots.Length}");
                ok &= scenario[1]=='0' || RaceManager.Items==(scenario[1]=='1');
                yield return new WaitForSeconds(3);
                shot("race");
            }
            if(!guest && pair)yield return new WaitForSeconds(1);
            Debug.Log($"ARENA RESULT {ok}");
            Application.Quit(ok?0:1);
        }
    }
}
#endif
