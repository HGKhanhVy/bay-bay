#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BayBay
{
    public partial class PlaneController
    {
        internal void LevelFlightTest() { pitch = pitchRate = 0; steer = Vector2.zero; }
        internal void BeginDiveTest()
        {
            GetComponent<PlayerInput>().enabled=false;
            pitch=-48;
            steer=Vector2.down;
            Energy=.12f;
        }
    }

    // -autotest <dir> -camera 1 -trial Volcano|Islands|Arctic
    internal static class TrialFlightTest
    {
        static void Button(string id) => GameObject.Find(id).GetComponent<Button>().onClick.Invoke();
        // Blender Clearance.json centerlines, transformed to Unity X,Z+140,Y.
        static bool ClearPassage(params Vector3[] points)
        {
            for(int i=1;i<points.Length;i++)
            {
                var delta = points[i]-points[i-1];
                if(Physics.SphereCast(points[i-1],10,delta.normalized,out var hit,delta.magnitude,Damageable.ObstacleMask))
                {
                    Debug.Log($"TRIAL blocked by {hit.collider.name} at {hit.point}");
                    return false;
                }
            }
            return true;
        }

        static void Canvas()
        {
            var ui=HUD.I.GetComponent<Canvas>();
            ui.renderMode=RenderMode.ScreenSpaceCamera;ui.worldCamera=Camera.main;
            ui.planeDistance=Camera.main.nearClipPlane+.02f;
        }
        public static IEnumerator Run(string map,int plane,Action<string> shot)
        {
            yield return new WaitForSeconds(.75f);
            Canvas();
            yield return null;
            shot("modes");
            Button("FreeFlight");
            yield return new WaitForSeconds(.3f);
            shot("maps");
            Button("Trial"+map);
            yield return new WaitForSeconds(.3f);
            HUD.I.Pick(plane);
            yield return new WaitForSeconds(.3f);
            shot("aircraft");
            HUD.I.SendMessage("ConfirmAircraft");
            yield return new WaitForSeconds(.45f);
            shot("spawn");
            var game=MatchManager.I;
            bool ok=TrialFlight.Active && game.Player && !ExpeditionRun.I && !game.Racing;
            Debug.Log($"TRIAL {map} active={ok} pos={game.Player.Pos}");
            if(map=="Arctic")
            {
                var ice = TrialFlight.Active.GetComponent<PolarRift>();
                var rb = game.Player.GetComponent<Rigidbody>();
                void Place(Vector3 point)
                {
                    rb.position = game.Player.transform.position = point;
                    Physics.SyncTransforms();
                }
                bool opening=ClearPassage(new(0,223,-44),new(0,98,44));
                bool cover=Physics.Linecast(new Vector3(185,251,172),new Vector3(185,90,172),Damageable.ObstacleMask);
                Debug.Log($"TRIAL rift clear={opening} deck blocks={cover}");
                ok &= opening && cover;
                ice.ToggleDefense();
                yield return new WaitForSeconds(2.35f);
                shot("radar");
                Debug.Log($"TRIAL radar={ice.Hazard} message={ice.Message}");
                ok &= ice.Hazard;
                yield return new WaitForSeconds(2.81f);
                var shotMissile=UnityEngine.Object.FindFirstObjectByType<HuntMissile>();
                ok &= shotMissile!=null;
                Place(new Vector3(185,96,172));
                yield return new WaitForSeconds(.32f);
                shot("shelter");
                Debug.Log($"TRIAL shelter={ice.Sheltered} lost={!shotMissile} message={ice.Message}");
                ok &= ice.Sheltered && !shotMissile;
                ice.ToggleDefense();
                game.Player.ResetTrial();
                yield return new WaitForSeconds(.35f);
                Place(new Vector3(0,215,-45));
                game.Player.BeginDiveTest();
                yield return new WaitForSeconds(1.55f);
                shot("rift");
                yield return new WaitForSeconds(1.72f);
                shot("current");
                Debug.Log($"TRIAL dives={ice.Passes} position={game.Player.Pos} speed={game.Player.Velocity.magnitude} energy={game.Player.Energy}");
                ok &= ice.Passes==1 && game.Player.Energy>.98f && game.Player.Velocity.magnitude>game.Player.CruiseSpeed*1.05f;
                game.Player.GetComponent<PlayerInput>().enabled = true;
                Place(new Vector3(0,107,53));
                game.Player.LevelFlightTest();
                yield return new WaitForSeconds(.9f);
                shot("exit");
                game.Player.ResetTrial();
                yield return new WaitForSeconds(.3f);
                ok &= game.Player.Pos.z < -240;
            }
            if(map=="Volcano")
            {
                var env=TrialFlight.Active.GetComponent<Caldera>();
                bool south = ClearPassage(new(-88,173,-227),new(-50,173,-69),new(-37,167,-14),new(-21.6f,154.55f,49.7f),new(13.35f,152,195));
                bool west = ClearPassage(new(-245,160.6f,62),new(-192.76f,154.91f,11.36f),new(-161.52f,151.7f,1.56f),new(0,151.7f,20.94f),new(142,151.7f,38),new(227.2f,153.13f,71));
                Debug.Log($"TRIAL clearance south={south} west={west}");
                ok &= south && west;
                env.ToggleDefense();
                yield return new WaitForSeconds(2);
                shot("approach");
                Debug.Log($"TRIAL defense={env.Defense} message={env.Message}");
                var missile=UnityEngine.Object.FindFirstObjectByType<HuntMissile>();
                ok &= missile != null;
                if(missile)
                {
                    missile.transform.position = new Vector3(35,224,45);
                    Physics.SyncTransforms();
                    yield return null;
                    yield return null;
                    yield return null;
                    Debug.Log($"TRIAL cover lost={!missile} message={env.Message}");
                    ok &= !missile && env.Message.Contains("cắt khóa");
                }
                yield return new WaitForSeconds(2);
                shot("tunnel");
                Debug.Log($"TRIAL tunnel={game.Player.Pos} hp={game.Player.Hp}");
                var rb=game.Player.GetComponent<Rigidbody>();
                rb.position=game.Player.transform.position=new Vector3(35,206,45);
                Physics.SyncTransforms();
                float hp=game.Player.Hp;
                yield return new WaitForSeconds(.46f);
                shot("heat");
                Debug.Log($"TRIAL heat hp={game.Player.Hp} before={hp} state={env.Message}");
                ok &= game.Player.Hp<hp;
                game.Player.ResetTrial();
                yield return new WaitForSeconds(.35f);
                shot("reset");
                yield return new WaitForSeconds(2.2f);
                var curtain=env.transform.Find("Fall0");
                bool stopped=curtain && !curtain.gameObject.activeSelf;
                yield return new WaitForSeconds(6.2f);
                bool resumed=curtain && curtain.gameObject.activeSelf;
                Debug.Log($"TRIAL waterfall stopped={stopped} resumed={resumed}");
                ok &= stopped && resumed;
                rb.position=game.Player.transform.position=new Vector3(1,252,-96);
                Physics.SyncTransforms();
                yield return new WaitForSeconds(.15f);
                shot("warning");
                yield return new WaitForSeconds(2.9f);
                shot("blast");
                int rocks=env.GetComponentsInChildren<MeshFilter>().Length;
                Debug.Log($"TRIAL meshes during blast={rocks}");
                ok &= rocks>12;
            }
            game.TogglePause();
            yield return new WaitForSecondsRealtime(.25f);
            shot("pause");
            game.Restart(false);
            yield return new WaitForSecondsRealtime(1);
            ok &= GameObject.Find("TrialMaps") && !TrialFlight.Active && ArenaGrid.FloorY==ArenaGrid.LowY;
            Debug.Log("TRIAL RESULT "+ok);
            Application.Quit(ok?0:1);
        }
    }
}
#endif
