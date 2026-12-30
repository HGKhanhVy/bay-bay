using System.IO;
using UnityEngine;

namespace BayBay
{
    internal enum ArenaField : byte { Canyon, Islands, Volcano, Arctic }
    internal enum RaceChoice : byte { Random, Items, Speed }

    // Unconfigured rooms keep the original practice rules. Only the host rolls a round.
    internal readonly struct ArenaRules
    {
        public readonly int Size;
        public readonly bool Deathmatch;
        public readonly RaceChoice Race;
        public bool Active => Size != 0;
        public bool Racing => Size == -1;
        public int Capacity => Size > 0 ? Size * 2 : 6;
        public string Category => Racing ? "Đua phi cơ" : Size==1 ? "Đấu đơn" : "Đấu đội";
        public string Format => $"{Size} vs {Size}";
        public string Rule => Racing ? Race switch
        {
            RaceChoice.Items => "Có đạo cụ",
            RaceChoice.Speed => "Không đạo cụ",
            _ => "Ngẫu nhiên"
        } : Deathmatch ? "Sinh tử" : "Phá nhà";
        public string Summary => Racing ? $"{Category}   /   {Rule}" : $"{Category}   /   {Format}   /   {Rule}";

        public ArenaRules(int size, bool deathmatch=false, RaceChoice race=RaceChoice.Random)
        {
            Size=size; Deathmatch=deathmatch; Race=race;
        }

        public GameMode RollRace() => Race == RaceChoice.Items || (Race == RaceChoice.Random && Random.Range(0,2)==1)
            ? GameMode.RaceItem : GameMode.RaceSpeed;

        internal void Write(BinaryWriter w)
        {
            w.Write((sbyte)Size);
            w.Write(Deathmatch);
            w.Write((byte)Race);
        }

        internal static ArenaRules Read(BinaryReader r)
        {
            int size=r.ReadSByte();
            bool death=r.ReadBoolean();
            var race=(RaceChoice)r.ReadByte();
            if (size is not (-1 or 0 or 1 or 3 or 5) || (byte)race>2 || (size<=0 && death) || (size!=-1 && race!=0))
                throw new InvalidDataException("Invalid arena format");
            return new ArenaRules(size,death,race);
        }
    }

    public partial class NetGame
    {
        internal ArenaRules Arena { get; private set; }
        internal ArenaField Field { get; private set; }
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        internal ArenaField? ForcedField;
#endif
        internal void RollArena()
        {
            if (!Arena.Active) return;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (ForcedField.HasValue && !Arena.Racing) { Field=ForcedField.Value; return; }
#endif
            if (Arena.Racing) MatchManager.Mode = Arena.RollRace();
            else Field = (ArenaField)Random.Range(0,4);
        }
    }
}
