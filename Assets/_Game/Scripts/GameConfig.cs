using UnityEngine;

namespace BayBay
{
    /// Tập hợp prefab, vật liệu và luật trận đấu.
    [CreateAssetMenu(menuName = "BayBay/Game Config")]
    public class GameConfig : ScriptableObject
    {
        public PlaneData[] planes;
        public GameObject missileModel;
        public Material teamBlue, teamRed, glowBlue, glowRed;
        public Material fxGlow, fxSmoke, fxRing, fxLine;
        public Font font, fontBold;
        [Header("Luật trận")]
        public int teamSize = 3;
        public float matchSeconds = 300;
        public float baseHp = 7500;
        public float respawnSeconds = 5;

        public Material TeamMat(Team t) => t == Team.Blue ? teamBlue : teamRed;
        public Material GlowMat(Team t) => t == Team.Blue ? glowBlue : glowRed;
        public static Color TeamColor(Team t) => t == Team.Blue ? new Color(.25f, .65f, 1) : new Color(1, .32f, .25f);
    }
}
