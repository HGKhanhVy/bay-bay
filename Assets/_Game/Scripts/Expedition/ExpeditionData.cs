using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BayBay
{
    public enum ExpType { Normal, Elite, Race }
    public enum Mission
    {
        Destroy, Survive, Escort, Defend, Demolish, Pursuit, Rescue, Capture, Intercept, MiniBoss, Boss,
        RaceWin, RaceTime, RaceItems, RaceGates, RaceDrift, RaceEnergy, RaceSurvive, RaceChase, RaceEscape, RaceBoss
    }
    [System.Flags] public enum ExpMod { None = 0, Storm = 1, Armor = 2, Meteor = 4, Jam = 8, Reinforce = 16, Rage = 32, NoFly = 64 }

    /// Một ải: loại, chương, số thứ tự và luật thắng. Ba độ khó dùng chung một bản ghi (Docs/Expedition.md mục 3, 17.3).
    public sealed class ExpStage
    {
        public ExpType type; public int chapter, index; public string name; public Mission mission;
        public int goal; public float limit; public ExpMod mods;
        public string Id => $"{type.ToString().ToUpperInvariant()}_{chapter:00}_{index:00}";
        public string Code => $"{chapter}-{index}";
        public bool IsBoss => index == 7;
        public bool IsRace => type == ExpType.Race;
        public int Slot => ((int)type * ExpCatalog.Chapters + chapter - 1) * 7 + index - 1;
    }

    /// Danh mục 1.470 vị trí ải. Mới có nội dung chơi được cho 5 chương đầu mỗi nhánh (mục 21).
    public static class ExpCatalog
    {
        public const int Chapters = 70, Ready = 5;
        public static readonly string[] TypeNames = { "ẢI THƯỜNG", "ẢI TINH ANH", "ẢI ĐUA XE" };
        public static readonly string[] TypeNotes = { "Chiến dịch không chiến", "Thử thách chiến thuật", "Viễn chinh tốc độ" };
        public static readonly Color[] TypeColors = { new(.25f, .62f, 1), new(1, .42f, .2f), new(.75f, .45f, 1) };
        public static readonly string[] Regions =
        {
            "Quần đảo bầu trời", "Đại dương vô tận", "Sa mạc đỏ", "Vùng trời giông bão", "Thành phố tương lai", "Rừng nguyên sinh", "Bắc cực",
            "Thành phố hoang tàn", "Vùng không gian méo", "Núi lửa", "Thánh địa trên không", "Vực thẳm", "Pháo đài vũ trụ", "Trung tâm tận thế"
        };
        public static readonly string[] Forms = { "Goliath MK-I", "Goliath MK-II", "Goliath MK-III", "Goliath MK-IV", "Goliath Overlord" };
        public static readonly string[] FormNotes =
        {
            "Pháo liên thanh, tên lửa truy đuổi và vòng đạn năng lượng.", "Thêm đài laser quét ngang bầu trời.", "Thêm khoang thả tàu con và drone sửa chữa.",
            "Thêm hai máy tạo khiên bao bọc thân tàu.", "Đủ mọi vũ khí, cuối trận tung pháo tận diệt."
        };
        public static string Region(int chapter) => Regions[(chapter - 1) / 5];
        public static BossCatalog.Entry BossOf(int chapter) => BossCatalog.All[(chapter - 1) / 5];

        // --- Hệ số độ khó, theo sao 1..3 ---
        static readonly float[] hp = { 1, 1.35f, 1.8f }, dmg = { 1, 1.2f, 1.45f }, rate = { 1, 1.15f, 1.3f };
        public static float Hp(ExpStage s, int stars) => hp[stars - 1] * (1 + .12f * (s.chapter - 1)) * (s.type == ExpType.Elite ? 1.3f : 1);
        public static float Damage(ExpStage s, int stars) => dmg[stars - 1] * (1 + .06f * (s.chapter - 1)) * (s.type == ExpType.Elite ? 1.12f : 1);
        public static float Rate(int stars) => rate[stars - 1];
        public static int Revives(ExpStage s) => s.type == ExpType.Elite ? 1 : 2;
        public static readonly string[] StarNames = { "Dễ", "Trung bình", "Khó" };

        static ExpStage S(string name, Mission m, int goal, float limit, ExpMod mods = 0) => new() { name = name, mission = m, goal = goal, limit = limit, mods = mods };
        static readonly ExpStage[][][] table =
        {
            new[]
            {
                new[] { S("Xuất kích", Mission.Destroy, 8, 240), S("Đội hình đột kích", Mission.Destroy, 12, 300), S("Chuyến hàng cuối", Mission.Escort, 1, 180), S("Vùng trời đỏ", Mission.Demolish, 4, 270), S("Phòng tuyến cuối", Mission.Defend, 120, 120), S("Đội trưởng tiên phong", Mission.MiniBoss, 1, 270), S("Pháo đài trên không", Mission.Boss, 1, 480) },
                new[] { S("Trụ vững", Mission.Survive, 90, 90), S("Kẻ đào tẩu", Mission.Pursuit, 1, 110), S("Mắt thần mù lòa", Mission.Demolish, 5, 270), S("Cứ điểm mây trắng", Mission.Capture, 40, 240), S("Chặn đoàn tiếp tế", Mission.Intercept, 4, 180), S("Song đao bầu trời", Mission.MiniBoss, 1, 270), S("Ánh sáng chết chóc", Mission.Boss, 1, 480) },
                new[] { S("Phá vòng vây", Mission.Rescue, 8, 240), S("Bốn đợt sóng", Mission.Destroy, 16, 330), S("Đường bay hiểm", Mission.Escort, 1, 180), S("Giành lại bầu trời", Mission.Capture, 50, 270), S("Lá chắn quần đảo", Mission.Defend, 135, 135), S("Kẻ gác cổng", Mission.MiniBoss, 1, 270), S("Tổ của bầy tàu con", Mission.Boss, 1, 480) },
                new[] { S("Cắt đường vận tải", Mission.Intercept, 5, 200), S("Trạm năng lượng", Mission.Demolish, 6, 300), S("Bão đạn", Mission.Survive, 120, 120), S("Truy lùng", Mission.Pursuit, 1, 110), S("Đồng đội lâm nguy", Mission.Rescue, 10, 260), S("Thiết giáp hạm", Mission.MiniBoss, 1, 300), S("Bức tường bất khả", Mission.Boss, 1, 480) },
                new[] { S("Tổng tấn công", Mission.Destroy, 20, 390), S("Chuyến tàu định mệnh", Mission.Escort, 1, 190), S("Tâm bão", Mission.Capture, 60, 300), S("Đoàn tàu bọc thép", Mission.Intercept, 6, 220), S("Phòng tuyến máu", Mission.Defend, 150, 150), S("Cánh tay phải", Mission.MiniBoss, 1, 300), S("Bạo chúa Goliath", Mission.Boss, 1, 540) },
            },
            new[]
            {
                new[] { S("Lính gác tinh nhuệ", Mission.Destroy, 10, 270, ExpMod.Armor), S("Mưa thiên thạch", Mission.Survive, 100, 100, ExpMod.Meteor), S("Hộ tống trong nhiễu", Mission.Escort, 1, 180, ExpMod.Jam), S("Ổ radar", Mission.Demolish, 5, 270, ExpMod.Reinforce), S("Cứ điểm sấm sét", Mission.Capture, 40, 240, ExpMod.Storm), S("Đội trưởng cuồng nộ", Mission.MiniBoss, 1, 270, ExpMod.Rage), S("Goliath thức tỉnh", Mission.Boss, 1, 540, ExpMod.Meteor) },
                new[] { S("Bầy sói", Mission.Destroy, 14, 330, ExpMod.Rage), S("Đuổi theo bóng sét", Mission.Pursuit, 1, 110, ExpMod.Storm), S("Pháo đài thép", Mission.Demolish, 5, 270, ExpMod.Armor), S("Giữ trời", Mission.Defend, 130, 130, ExpMod.Reinforce), S("Vùng cấm bay", Mission.Survive, 110, 110, ExpMod.NoFly), S("Bóng ma radar", Mission.MiniBoss, 1, 270, ExpMod.Jam), S("Lưới laser", Mission.Boss, 1, 540, ExpMod.Storm) },
                new[] { S("Giải cứu dưới mưa đá", Mission.Rescue, 10, 260, ExpMod.Meteor), S("Đoàn tàu bọc giáp", Mission.Intercept, 5, 200, ExpMod.Armor), S("Sóng tiếp viện", Mission.Destroy, 16, 340, ExpMod.Reinforce), S("Điểm mù", Mission.Capture, 50, 270, ExpMod.Jam), S("Chuyến bay sấm", Mission.Escort, 1, 180, ExpMod.Storm), S("Song trùng", Mission.MiniBoss, 1, 300, ExpMod.Reinforce), S("Mẹ của bầy đàn", Mission.Boss, 1, 540, ExpMod.Reinforce) },
                new[] { S("Vành đai hẹp", Mission.Destroy, 16, 340, ExpMod.NoFly | ExpMod.Rage), S("Trạm sét", Mission.Demolish, 6, 300, ExpMod.Storm | ExpMod.Armor), S("Săn đuổi mù", Mission.Pursuit, 1, 110, ExpMod.Jam), S("Tường lửa", Mission.Defend, 140, 140, ExpMod.Meteor), S("Chặn đứng", Mission.Intercept, 6, 220, ExpMod.Reinforce), S("Chiến hạm bọc thép", Mission.MiniBoss, 1, 300, ExpMod.Armor | ExpMod.Rage), S("Khiên bất diệt", Mission.Boss, 1, 540, ExpMod.Jam) },
                new[] { S("Tận diệt", Mission.Destroy, 20, 400, ExpMod.Armor | ExpMod.Meteor), S("Đường về", Mission.Escort, 1, 190, ExpMod.Storm | ExpMod.Reinforce), S("Mắt bão", Mission.Capture, 60, 300, ExpMod.Storm | ExpMod.NoFly), S("Trụ đến cùng", Mission.Survive, 140, 140, ExpMod.Meteor | ExpMod.Rage), S("Vây hãm", Mission.Rescue, 12, 280, ExpMod.Jam | ExpMod.Armor), S("Hộ vệ Overlord", Mission.MiniBoss, 1, 300, ExpMod.Reinforce | ExpMod.Rage), S("Overlord", Mission.Boss, 1, 600, ExpMod.Meteor | ExpMod.Storm) },
            },
            new[]
            {
                new[] { S("Vạch xuất phát", Mission.RaceWin, 1, 0), S("Chạy đua đồng hồ", Mission.RaceTime, 1, 0), S("Túi đồ bí ẩn", Mission.RaceItems, 1, 0), S("Bậc thầy drift", Mission.RaceDrift, 6, 0), S("Cổng laser", Mission.RaceGates, 8, 0), S("Bám đuôi", Mission.RaceChase, 1, 0), S("Vượt mặt Goliath", Mission.RaceBoss, 3, 0) },
                new[] { S("Dòng năng lượng", Mission.RaceEnergy, 30, 0), S("Kẻ chót bị loại", Mission.RaceSurvive, 5, 0), S("Bầu trời sụp đổ", Mission.RaceEscape, 1, 0), S("Tốc độ cao", Mission.RaceWin, 1, 0), S("Hỗn chiến đạo cụ", Mission.RaceItems, 1, 0), S("Phá kỷ lục", Mission.RaceTime, 1, 0), S("Lưới lửa Goliath", Mission.RaceBoss, 3, 0) },
                new[] { S("Mê cung laser", Mission.RaceGates, 10, 0), S("Trượt trên mây", Mission.RaceDrift, 8, 0), S("Truy đuổi", Mission.RaceChase, 1, 0), S("Thu gom", Mission.RaceEnergy, 38, 0), S("Vòng loại", Mission.RaceSurvive, 5, 0), S("Đua đỉnh cao", Mission.RaceWin, 1, 0), S("Động cơ khổng lồ", Mission.RaceBoss, 3, 0) },
                new[] { S("Thoát hiểm", Mission.RaceEscape, 1, 0), S("Đấu đạo cụ", Mission.RaceItems, 1, 0), S("Từng phần giây", Mission.RaceTime, 1, 0), S("Cua gắt", Mission.RaceDrift, 10, 0), S("Bão laser", Mission.RaceGates, 12, 0), S("Đuổi bóng", Mission.RaceChase, 1, 0), S("Dưới bụng tàu mẹ", Mission.RaceBoss, 3, 0) },
                new[] { S("Tranh ngôi", Mission.RaceWin, 1, 0), S("Cạn năng lượng", Mission.RaceEnergy, 45, 0), S("Sinh tồn", Mission.RaceSurvive, 5, 0), S("Vết nứt bầu trời", Mission.RaceEscape, 1, 0), S("Siêu drift", Mission.RaceDrift, 12, 0), S("Kỷ lục cuối", Mission.RaceTime, 1, 0), S("Overlord truy sát", Mission.RaceBoss, 3, 0) },
            }
        };

        static readonly ExpStage[] all = Build();
        static ExpStage[] Build()
        {
            var a = new ExpStage[3 * Chapters * 7];
            for (int t = 0; t < 3; t++) for (int c = 1; c <= Chapters; c++) for (int i = 1; i <= 7; i++)
            {
                var src = c <= Ready ? table[t][c - 1][i - 1] : null;
                var s = src ?? new ExpStage { name = "Đang phát triển", mission = i == 7 ? Mission.Boss : Mission.Destroy };
                s.type = (ExpType)t; s.chapter = c; s.index = i; a[s.Slot] = s;
            }
            return a;
        }
        public static ExpStage Get(ExpType t, int chapter, int index) => all[((int)t * Chapters + chapter - 1) * 7 + index - 1];
        public static ExpStage ById(string id) => all.FirstOrDefault(s => s.Id == id);
        public static ExpStage Next(ExpStage s) => s.index < 7 ? Get(s.type, s.chapter, s.index + 1) : s.chapter < Ready ? Get(s.type, s.chapter + 1, 1) : null;

        public static readonly Dictionary<ExpMod, (string name, string note)> Mods = new()
        {
            [ExpMod.Storm] = ("Bão điện từ", "sét đánh theo vùng, trúng là nhiễu radar"), [ExpMod.Armor] = ("Giáp phản lực", "địch có khiên tự hồi"),
            [ExpMod.Meteor] = ("Mưa thiên thạch", "né các vùng đỏ trước khi đá rơi"), [ExpMod.Jam] = ("Nhiễu radar", "thỉnh thoảng mất khóa mục tiêu"),
            [ExpMod.Reinforce] = ("Tiếp viện", "địch gọi thêm quân"), [ExpMod.Rage] = ("Cuồng nộ", "địch mạnh dần khi sắp hết máu"), [ExpMod.NoFly] = ("Vùng cấm bay", "rìa bản đồ gây sát thương"),
        };

        /// Số lượng mục tiêu theo độ khó.
        public static int Goal(ExpStage s, int stars) => s.mission switch
        {
            Mission.Destroy or Mission.Rescue => Mathf.RoundToInt(s.goal * (1 + .15f * (stars - 1))),
            Mission.RaceDrift => s.goal + (stars - 1) * 3, Mission.RaceEnergy => s.goal + (stars - 1) * 10, Mission.RaceGates => Mathf.Max(2, s.goal - 2 - stars * 2),
            Mission.RaceItems => 4 - stars, _ => s.goal
        };

        public static string Objective(ExpStage s, int stars)
        {
            int n = Goal(s, stars);
            return s.mission switch
            {
                Mission.Destroy => $"Tiêu diệt {n} phi cơ địch", Mission.Survive => $"Sống sót {s.goal} giây", Mission.Escort => "Hộ tống tàu vận tải tới cổng phía đông",
                Mission.Defend => $"Bảo vệ căn cứ {s.goal} giây", Mission.Demolish => $"Phá hủy {n} trạm radar", Mission.Pursuit => "Hạ mục tiêu trước khi nó trốn thoát",
                Mission.Rescue => $"Hạ {n} địch đang vây tàu đồng minh", Mission.Capture => $"Giữ vùng trời đủ {s.goal} giây", Mission.Intercept => $"Bắn hạ {n} tàu tiếp tế, để lọt 2 tàu là thua",
                Mission.MiniBoss => "Hạ chiến hạm chỉ huy", Mission.Boss => "Hạ tàu mẹ " + Forms[Mathf.Min(s.chapter, 5) - 1],
                Mission.RaceWin => "Về đích ở hạng 1", Mission.RaceTime => "Về đích trước khi hết giờ", Mission.RaceItems => n == 1 ? "Về đích ở hạng 1" : $"Về đích trong top {n}",
                Mission.RaceGates => $"Về đích, chạm cổng laser dưới {n} lần", Mission.RaceDrift => $"Drift thành công {n} lần trước khi về đích", Mission.RaceEnergy => $"Thu {n} năng lượng trước khi về đích",
                Mission.RaceSurvive => "Đừng bay chót khi qua mỗi trạm loại", Mission.RaceChase => "Bắt kịp mục tiêu trước khi nó về đích", Mission.RaceEscape => "Về đích trước khi vùng sụp đổ đuổi kịp",
                Mission.RaceBoss => "Nhặt năng lượng phá 3 động cơ rồi vượt tàu mẹ", _ => ""
            };
        }

        // ---------------- Lực chiến ----------------
        /// Ước lượng từ chỉ số thật kèm nâng cấp Xưởng. Chưa phải công thức chính thức (mục 13).
        public static int Power(PlaneData p)
        {
            float h = p.maxHp, d = p.DPS, sp = p.speed, tn = p.turn;
            if (AuthClient.LoggedIn && System.Array.Find(AuthClient.OwnedAircrafts, a => a.aircraftId == p.name) is { upgrades: not null } r)
            { var w = new WorkshopStats(r); h *= w.hp; d *= w.damage; sp *= w.speed; tn *= w.turn; }
            return Mathf.RoundToInt((h * .45f + d * 2.2f + sp * 4 + tn * 1.5f) / 10) * 10;
        }
        public static int Recommended(ExpStage s, int stars) => new[] { 1000, 1250, 1550 }[stars - 1] + (s.chapter - 1) * 90 + (s.index - 1) * 20 + (s.type == ExpType.Elite ? 200 : 0);
    }

    /// Sao cao nhất từng ải, lưu trên máy theo tài khoản. Chưa đồng bộ server và chưa phát thưởng, vì chưa có bước server xác minh trận (mục 17.5).
    public static class ExpProgress
    {
        const int Size = 3 * ExpCatalog.Chapters * 7;
        static string key; static char[] stars;
        /// Mở mọi ải đã có nội dung để xem thử (link ?vienchinh=mo).
        public static bool OpenAll;
        /// Kiểm thử tự động: không ghi sao vào máy.
        public static bool Dry;

        static char[] Data
        {
            get
            {
                string k = "BB_expedition_" + (AuthClient.LoggedIn ? AuthClient.CurrentUser.id : "guest");
                if (k == key) return stars;
                key = k; string s = PlayerPrefs.GetString(k, "");
                return stars = s.Length == Size ? s.ToCharArray() : new string('0', Size).ToCharArray();
            }
        }
        public static int Best(ExpStage s) => Mathf.Clamp(Data[s.Slot] - '0', 0, 3);
        /// Ghi sao, trả về phần sao tăng thêm.
        public static int Record(ExpStage s, int n)
        {
            int old = Best(s); if (n <= old) return 0;
            Data[s.Slot] = (char)('0' + n); if (!Dry) PlayerPrefs.SetString(key, new string(stars)); if (!Dry) PlayerPrefs.Save(); return n - old;
        }
        public static int ChapterStars(ExpType t, int c) { int n = 0; for (int i = 1; i <= 7; i++) n += Best(ExpCatalog.Get(t, c, i)); return n; }
        public static int TypeStars(ExpType t) { int n = 0; for (int c = 1; c <= ExpCatalog.Ready; c++) n += ChapterStars(t, c); return n; }
        public static int ChaptersDone(ExpType t) { int n = 0; for (int c = 1; c <= ExpCatalog.Ready; c++) if (Best(ExpCatalog.Get(t, c, 7)) > 0) n++; return n; }

        /// Rỗng nghĩa là đã mở, ngược lại là lý do khóa.
        public static string Lock(ExpStage s)
        {
            if (s.chapter > ExpCatalog.Ready) return "Đang phát triển";
            if (OpenAll) return "";
            if (s.index > 1) return Best(ExpCatalog.Get(s.type, s.chapter, s.index - 1)) > 0 ? "" : $"Vượt ải {s.chapter}-{s.index - 1} để mở";
            if (s.chapter > 1 && Best(ExpCatalog.Get(s.type, s.chapter - 1, 7)) == 0) return $"Vượt ải {s.chapter - 1}-7 để mở";
            if (s.type == ExpType.Elite && Best(ExpCatalog.Get(ExpType.Normal, s.chapter, 7)) == 0) return $"Hoàn thành chương {s.chapter} Ải thường để mở";
            return "";
        }
        /// Ải mở xa nhất chưa vượt, để nút Tiếp tục đưa tới.
        public static ExpStage Current(ExpType t)
        {
            ExpStage last = ExpCatalog.Get(t, 1, 1);
            for (int c = 1; c <= ExpCatalog.Ready; c++) for (int i = 1; i <= 7; i++) { var s = ExpCatalog.Get(t, c, i); if (Lock(s) != "") return last; last = s; if (Best(s) == 0) return s; }
            return last;
        }
    }
}
