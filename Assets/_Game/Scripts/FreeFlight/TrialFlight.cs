using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BayBay
{
    internal enum TrialMap { None, Volcano, Islands }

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
        internal float Yaw => Map == TrialMap.Volcano ? 13.5f : 90;
        internal bool Defense => caldera && caldera.Defense;
        internal string Alert { get; private set; }
        internal bool Danger { get; private set; }
        internal static string Title(TrialMap m) => m == TrialMap.Volcano ? "Lò Lửa" : "Quần đảo bầu trời";
        Caldera caldera;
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
            limit = 430;
            ArenaGrid.FloorY = 28;
            ArenaGrid.CeilY = 304;
            caldera = gameObject.AddComponent<Caldera>();
            caldera.Load();
            for (int i=0;i<4;i++)
            {
                var normal = Quaternion.Euler(0,i*90,0)*Vector3.forward;
                var wall = new GameObject("Flight limit") { layer=Damageable.ObstacleLayer };
                wall.transform.SetParent(transform,false);
                wall.transform.position = normal*(limit+5) + Vector3.up*160;
                wall.AddComponent<BoxCollider>().size = i%2==0 ? new Vector3(900,700,10) : new Vector3(10,700,900);
            }
            Physics.SyncTransforms();
            return new Vector3(-88,166.5f,-227);
        }

        internal void HandleInput(FlightKeys keys, PlaneController p)
        {
            if (keys.Pressed(Key.R))
            {
                if (caldera) caldera.ClearShot();
                p.ResetTrial();
            }
            if (caldera && keys.Pressed(Key.F)) caldera.ToggleDefense();
        }

        void Update()
        {
            if (!MatchManager.Playing) return;
            var p = MatchManager.I.Player;
            if (caldera) caldera.Tick(p);
            float edge = Mathf.Max(Mathf.Abs(p.Pos.x), Mathf.Abs(p.Pos.z));
            if (edge>limit+10 || p.Pos.y>ArenaGrid.CeilY+12 || p.Pos.y<ArenaGrid.FloorY-12) p.ResetTrial();
            Danger = caldera && caldera.Hazard;
            Alert = Danger ? caldera.Message : edge>limit-62 ? "Sắp hết vùng bay  •  Quay lại" :
                caldera ? caldera.Message : "";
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
