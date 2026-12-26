using System;
using UnityEngine;

namespace BayBay
{
    public enum Team { Blue, Red }
    public enum SkillId { Dash, Missiles, Shield, BombRun, RailShot, Cloak, HealPulse, Emp, Barrage, Mines, PhaseShift, Disrupt, RepairLink, Sanctuary, Volley, Apocalypse, SideSlip, BladeNet, TwinWave, Gravity, Echo, Corridor }

    [Serializable]
    public class SkillData
    {
        public SkillId id;
        public string title;
        [TextArea] public string description;
        public float cooldown = 8;
    }
}
