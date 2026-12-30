using UnityEngine;

namespace BayBay
{
    public partial class MatchManager
    {
        internal ArenaRules Rules { get; private set; }
        internal ArenaField Field { get; private set; }
        internal bool Deathmatch => Rules.Deathmatch;
        internal bool OpenSky => Field != ArenaField.Canyon;
        internal string FieldName => Field switch
        {
            ArenaField.Arctic => "Khe Băng Bắc Cực",
            ArenaField.Islands => "Quần đảo bầu trời",
            ArenaField.Volcano => "Lò Lửa",
            _ => "Hẻm Núi"
        };

        void SetupArena(NetGame net)
        {
            Rules = net.Arena;
            if (!Rules.Active) return;
            Field = net.Field;
            if (OpenSky)
            {
                ExpeditionRun.ClearBattleMap();
                crates = System.Array.Empty<Crate>();
                kits = System.Array.Empty<RepairKit>();
                float x, y;
                if (Field == ArenaField.Islands)
                {
                    ExpeditionRun.BuildIslands(32,false,new System.Collections.Generic.List<Vector3>());
                    ArenaGrid.FloorY = ExpeditionRun.Floor;
                    ArenaGrid.CeilY = ExpeditionRun.Ceil;
                    x = 322; y = ExpeditionRun.MidY;
                }
                else
                {
                    bool ice = Field == ArenaField.Arctic;
                    var go = new GameObject(FieldName);
                    TrialTerrain scenery = ice ? go.AddComponent<PolarRift>() : go.AddComponent<Caldera>();
                    scenery.Load();
                    ArenaGrid.FloorY = ice ? 12 : 28;
                    ArenaGrid.CeilY = 304;
                    TrialFlight.FlightLimits(go.transform,ice ? 490 : 430);
                    x = ice ? 417 : 376;
                    y = ice ? 221 : 224;
                }
                blueBase.transform.position = new Vector3(-x,y,0);
                redBase.transform.position = new Vector3(x,y,0);
                ArenaGrid.NavigationY = y;
                ArenaGrid.Rows = 60;
            }
            blueBase.gameObject.SetActive(!Deathmatch);
            redBase.gameObject.SetActive(!Deathmatch);
            new ArenaGrid();
        }

        Vector3 SeatSpawn(Team team,int index)
        {
            if (!OpenSky && index<3) return (team==Team.Blue?blueSpawns:redSpawns)[index].position;
            if (!OpenSky) return new Vector3(team==Team.Blue?-ArenaGrid.SpawnX:ArenaGrid.SpawnX,34,index==3?60:-60);
            var origin = BaseOf(team).Pos;
            float offset = index==0 ? 0 : ((index+1)/2)*(index%2==0?-30:30);
            return origin+new Vector3(team==Team.Blue?54:-54,0,offset);
        }

        internal void CheckTimeResult()
        {
            if (TimeLeft>0 || NetGame.IsClient) return;
            if (Deathmatch)
            {
                if (kills[0]==kills[1]) return;
                End(kills[0]>kills[1]?Team.Blue:Team.Red,$"Sinh tử    •    {kills[0]} – {kills[1]}");
                return;
            }
            float b=blueBase.Hp/blueBase.maxHp, r=redBase.Hp/redBase.maxHp;
            if (Rules.Active && Mathf.Abs(b-r)<=.001f && kills[0]==kills[1]) return;
            bool blue = Mathf.Abs(b-r)>.001f ? b>r : kills[0]>=kills[1];
            End(blue?Team.Blue:Team.Red,"Hết giờ");
        }
    }
}
