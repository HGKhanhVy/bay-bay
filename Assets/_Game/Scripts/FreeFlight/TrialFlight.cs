using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BayBay
{
    internal enum TrialMap { None, Volcano, Islands, Arctic }

    public partial class MatchManager
    {
        internal void StartTrial(int index, TrialMap map)
        {
            if (State != MatchState.Menu || NetGame.Online || NetGame.I.Joined ||
                map == TrialMap.None || !CanFly(index)) return;
            Selected = index;
            if (showroom) Destroy(showroom);
            var flight = new GameObject("Free flight").AddComponent<TrialFlight>();
            var spawn = flight.Prepare(map);
            State = MatchState.Playing;
            Player = Instantiate(config.planes[index].prefab).GetComponent<PlaneController>();
            Player.Setup(Team.Blue, spawn, NetGame.PlayerName, true);
            Player.gameObject.AddComponent<PlayerInput>();
            HUD.I.OnMatchStart();
            MouseLock.Set(true);
        }
    }

    public partial class PlaneController
    {
        internal void RideRift()
        {
            Energy = 1;
            exhausted = false;
            lightUntil = Mathf.Max(lightUntil,Time.time+2.4f);
        }

        internal void ResetTrial()
        {
            if (!TrialFlight.Active || !IsPlayer || !Alive) return;
            // Reset the aim on the next input frame too.
            var input = GetComponent<PlayerInput>();
            input.enabled = false;
            Spawn();
            input.enabled = true;
        }
    }

    internal sealed class TrialFlight : MonoBehaviour
    {
        internal static TrialFlight Active { get; private set; }
        internal static bool ReturnToMaps;
        internal TrialMap Map { get; private set; }
        internal float Yaw => Map == TrialMap.Volcano ? 13.5f : Map == TrialMap.Arctic ? 0 : 90;
        internal bool Defense => environment && environment.Defense;
        internal string Alert { get; private set; }
        internal bool Danger { get; private set; }
        internal static string Title(TrialMap m) => m == TrialMap.Volcano ? "Lò Lửa" : m == TrialMap.Arctic ? "Khe Băng Bắc Cực" : "Quần đảo bầu trời";
        TrialTerrain environment;
        float limit;

        internal Vector3 Prepare(TrialMap map)
        {
            Active = this;
            Map = map;
            if (map == TrialMap.Islands)
            {
                ArenaGrid.FloorY = ExpeditionRun.Floor;
                ArenaGrid.CeilY = ExpeditionRun.Ceil;
                limit = ExpeditionRun.Radius;
                ExpeditionRun.BuildIslands(32,false,new List<Vector3>());
                return new Vector3(-90,ExpeditionRun.MidY,0);
            }
            ExpeditionRun.ClearBattleMap();
            bool ice = map == TrialMap.Arctic;
            limit = ice ? 490 : 430;
            ArenaGrid.FloorY = ice ? 12 : 28;
            ArenaGrid.CeilY = 304;
            environment = ice ? gameObject.AddComponent<PolarRift>() : gameObject.AddComponent<Caldera>();
            environment.Load();
            FlightLimits(transform,limit);
            Physics.SyncTransforms();
            return ice ? new Vector3(0,223,-267) : new Vector3(-88,166.5f,-227);
        }

        internal static void FlightLimits(Transform transform,float limit)
        {
            for (int i=0;i<4;i++)
            {
                var normal = Quaternion.Euler(0,i*90,0)*Vector3.forward;
                var wall = new GameObject("Flight limit") { layer=Damageable.ObstacleLayer };
                wall.transform.SetParent(transform,false);
                wall.transform.position = normal*(limit+5) + Vector3.up*160;
                wall.AddComponent<BoxCollider>().size = i%2==0 ? new Vector3(2*limit+20,700,10) : new Vector3(10,700,2*limit+20);
            }
        }

        internal void HandleInput(FlightKeys keys, PlaneController p)
        {
            if (keys.Pressed(Key.R))
            {
                if (environment) environment.ClearShot();
                p.ResetTrial();
            }
            if (environment && keys.Pressed(Key.F)) environment.ToggleDefense();
        }

        void Update()
        {
            if (!MatchManager.Playing) return;
            var p = MatchManager.I.Player;
            if (environment) environment.Tick(p);
            float edge = Mathf.Max(Mathf.Abs(p.Pos.x), Mathf.Abs(p.Pos.z));
            if (edge>limit+10 || p.Pos.y>ArenaGrid.CeilY+12 || p.Pos.y<ArenaGrid.FloorY-12) p.ResetTrial();
            Danger = environment && environment.Hazard;
            Alert = Danger ? environment.Message : edge>limit-62 ? "Sắp hết vùng bay  •  Quay lại" :
                environment ? environment.Message : "";
        }

        void OnDestroy()
        {
            if (Active!=this) return;
            Active = null;
            ArenaGrid.FloorY = ArenaGrid.LowY;
            ArenaGrid.CeilY = ArenaGrid.HighY;
        }
    }
}
