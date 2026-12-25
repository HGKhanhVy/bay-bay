using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BayBay
{
    /// Giao diện chế độ đua: chọn chế độ ở màn chờ, HUD lúc đua, bảng xếp hạng.
    public partial class HUD
    {
        static readonly string[] ModeNames = { "KHÔNG CHIẾN", "ĐUA TỐC ĐỘ", "ĐUA ĐẠO CỤ" };
        static readonly string[] ModeNotes =
        {
            "Không chiến hẻm núi 3 đấu 3  -  phá căn cứ địch để thắng",
            "Drift qua cua để nạp N2O, xả ở đoạn thẳng, về đích đầu tiên",
            "Bay qua hộp quà lấy đạo cụ, phá đối thủ và về đích đầu tiên",
        };
        const string RaceKeys = "<b>W</b>   ga\n<b>A D</b>   bẻ lái\n<b>Shift</b> / <b>K</b> / chuột phải   drift\n<b>S</b>   phanh\n<b>R</b>   quay về giữa đường\n<b>Q</b> / <b>E</b>   kỹ năng của máy bay\n<b>Esc</b>   tạm dừng\n";
        static string HelpFor(GameMode m) => "<size=30><b>Điều khiển</b></size>\n\n" + (m == GameMode.RaceSpeed
            ? RaceKeys + "<b>Space</b>   xả N2O (tối đa 2 bình)\n\nThả drift rồi nhấn lại <b>W</b> để phụt thêm một nhịp. Nhấn <b>W</b> đúng lúc \"BAY!\" để xuất phát nhanh."
            : RaceKeys + "<b>Space</b>   dùng đạo cụ\n<b>F</b>   đổi chỗ hai đạo cụ\n\nThả drift rồi nhấn lại <b>W</b> để phụt thêm một nhịp.");

        readonly Image[] modeTabs = new Image[3];
        Text modeNote, helpText; string battleHelp; int modeSeen = -1;

        void BuildModeTabs()
        {
            for (int i = 0; i < 3; i++)
            {
                int k = i; var b = Btn(menu, Top, new Vector2((i - 1) * 252, -174), new Vector2(242, 54), "", Panel, () => NetGame.I.SetMode((GameMode)k));
                Txt(b.transform, Mid, Vector2.zero, new Vector2(238, 50), ModeNames[i], 23, Color.white, TextAnchor.MiddleCenter, true); modeTabs[i] = b.GetComponent<Image>();
            }
            battleHelp = helpText.text; modeSeen = -1; ShowMode();
        }

        void ShowMode()
        {
            int m = (int)MatchManager.Mode; if (m == modeSeen) return; modeSeen = m;
            for (int i = 0; i < 3; i++) modeTabs[i].color = i == m ? new Color(.95f, .5f, .08f) : Panel;
            modeNote.text = ModeNotes[m]; helpText.text = m == 0 ? battleHelp : HelpFor(MatchManager.Mode); Pick(MatchManager.Selected, false);
        }

        static string RaceStats(PlaneData p)
        {
            var (top, turn, charge) = Racer.StatsOf(p); string Bar(float v) => Mathf.RoundToInt(Mathf.Lerp(5, 10, v)) + " / 10";
            return $"Tốc độ     <b>{Bar(top)}</b>\nBẻ lái       <b>{Bar(turn)}</b>\nNạp N2O  <b>{Bar(charge)}</b>";
        }

        static string RaceSkillNotes(PlaneData p)
        {
            string One(string key, SkillData s) { var (cd, note) = RaceManager.SkillInfo[s.id]; return $"<color=#FFC740><b>[{key}] {s.title}</b></color>  ({cd}s)\n{note}"; }
            return One("Q", p.skill1) + "\n\n" + One("E", p.skill2);
        }

        // ---------------- HUD lúc đua ----------------
        readonly Image[] raceSkillFill = new Image[2]; readonly Text[] raceSkillKey = new Text[2];
        RectTransform race; Text rankText, lapText, clockText, speedText, bigText, toastText, tipText, closeText;
        Image gaugeFill, inkPane, nitroGlow; readonly Image[] slots = new Image[2], slotIcons = new Image[2]; Text slotName;
        readonly Text[] orderRows = new Text[6]; readonly Image[] orderBack = new Image[6];
        readonly List<(Racer r, RectTransform tag)> tags = new(); readonly List<(Racer r, RectTransform dot)> raceDots = new();
        float toastUntil, inkA, mapScale; Vector2 mapMid;

        public void OnRaceStart()
        {
            mm = MatchManager.I; var rm = RaceManager.I; if (menu) Destroy(menu.gameObject);
            world = Full("World", canvas); game = Full("Game", canvas); race = game; var tl = new Vector2(0, 1);

            inkPane = Full("Ink", game).gameObject.AddComponent<Image>(); inkPane.color = Color.clear; inkPane.raycastTarget = false;
            var rnd = new System.Random(4);
            for (int i = 0; i < 16; i++) { var b = Img(inkPane.transform, Mid, new Vector2(rnd.Next(-760, 760), rnd.Next(-330, 400)), Vector2.one * rnd.Next(180, 460), Color.black, true); b.rectTransform.pivot = Mid; }

            var plate = Plate(game, tl, new Vector2(40, -26), new Vector2(210, 128), Panel, .12f).transform;
            rankText = Txt(plate, Mid, Vector2.zero, new Vector2(200, 120), "", 84, Gold, TextAnchor.MiddleCenter, true);
            lapText = Txt(game, tl, new Vector2(280, -30), new Vector2(300, 50), "", 36, Color.white, TextAnchor.MiddleLeft, true);
            clockText = Txt(game, tl, new Vector2(280, -80), new Vector2(300, 44), "", 32, Color.white, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < 6; i++)
            {
                orderBack[i] = Img(game, tl, new Vector2(34, -184 - i * 42), new Vector2(270, 38), Panel);
                orderRows[i] = Txt(orderBack[i].transform, new Vector2(0, .5f), new Vector2(12, 0), new Vector2(250, 36), "", 22, Color.white, TextAnchor.MiddleLeft, true);
            }

            speedText = Txt(game, new Vector2(1, 0), new Vector2(-40, 292), new Vector2(320, 90), "", 66, Color.white, TextAnchor.MiddleRight, true);
            if (RaceManager.Items)
            {
                for (int i = 0; i < 2; i++)
                {
                    float sz = i == 0 ? 116 : 84; slots[i] = Img(game, Vector2.zero, new Vector2(i == 0 ? 40 : 168, 40), Vector2.one * sz, Panel);
                    slotIcons[i] = Img(slots[i].transform, Mid, Vector2.zero, Vector2.one * (sz - 18), Color.white); slotIcons[i].type = Image.Type.Simple; slotIcons[i].preserveAspect = true;
                }
                slotName = Txt(game, Vector2.zero, new Vector2(42, 170), new Vector2(800, 40), "", 26, Color.white, TextAnchor.MiddleLeft, true);
            }
            else
            {
                gaugeFill = SlantBar(game, Bottom, new Vector2(-50, 44), new Vector2(460, 36), new Color(.2f, .6f, 1), new Color(.4f, 1, .95f));
                nitroGlow = Img(game, Bottom, new Vector2(-50, 88), new Vector2(460, 10), new Color(1, .7f, .2f)); nitroGlow.sprite = null; nitroGlow.type = Image.Type.Simple;
                for (int i = 0; i < 2; i++)
                {
                    slots[i] = Img(game, Bottom, new Vector2(230 + i * 74, 28), Vector2.one * 66, Panel);
                    slotIcons[i] = Img(slots[i].transform, Mid, Vector2.zero, Vector2.one * 56, Color.white); slotIcons[i].type = Image.Type.Simple; slotIcons[i].sprite = RaceManager.Icon(RaceItem.N2O);
                }
            }
            for (int i = 0; i < 2; i++)
            {
                float x = RaceManager.Items ? 280 : 40, y = 104 - i * 64;
                raceSkillFill[i] = SlantBar(game, Vector2.zero, new Vector2(x, y), new Vector2(270, 54), new Color(.38f, .3f, .85f), new Color(.5f, .4f, 1));
                raceSkillKey[i] = Txt(game, Vector2.zero, new Vector2(x + 22, y + 5), new Vector2(240, 44), "", 25, Color.white, TextAnchor.MiddleLeft, true);
            }
            bigText = Txt(game, Mid, new Vector2(0, 190), new Vector2(1200, 220), "", 170, Gold, TextAnchor.MiddleCenter, true);
            toastText = Txt(game, Mid, new Vector2(0, 290), new Vector2(1200, 60), "", 36, Color.white, TextAnchor.MiddleCenter, true);
            tipText = Txt(game, Bottom, new Vector2(0, 210), new Vector2(1200, 90), "", 28, Color.white, TextAnchor.MiddleCenter, true);
            closeText = Txt(game, Top, new Vector2(0, -30), new Vector2(900, 60), "", 38, Gold, TextAnchor.MiddleCenter, true);

            foreach (var r in rm.Racers)
            {
                if (r == rm.Me) continue; var tag = Rect("Tag", world, Mid, Vector2.zero, new Vector2(220, 30));
                Txt(tag, Mid, Vector2.zero, new Vector2(220, 28), r.plane.DisplayName, 20, GameConfig.TeamColor(r.plane.team), TextAnchor.MiddleCenter, true); tags.Add((r, tag));
            }
            BuildRaceMap(rm); BuildPause(); BuildLockHint();
        }

        void BuildRaceMap(RaceManager rm)
        {
            const int px = 260; var pts = Enumerable.Range(0, 400).Select(i => rm.Track.Point(rm.Track.Length * i / 400, 0)).ToArray();
            float x0 = pts.Min(p => p.x), x1 = pts.Max(p => p.x), z0 = pts.Min(p => p.z), z1 = pts.Max(p => p.z);
            mapMid = new Vector2(x0 + x1, z0 + z1) / 2; mapScale = (px - 24) / Mathf.Max(x1 - x0, z1 - z0);
            var root = Img(game, new Vector2(1, 0), new Vector2(-24, 24), new Vector2(px, px), new Color(Panel.r, Panel.g, Panel.b, .6f)).transform;
            for (int i = 0; i < pts.Length; i++)
            {
                Vector2 a = OnMap(pts[i]), b = OnMap(pts[(i + 1) % pts.Length]), d = b - a;
                var l = Img(root, Mid, (a + b) / 2, new Vector2(d.magnitude + 2, 7), new Color(.75f, .72f, 1, .9f)); l.sprite = null; l.type = Image.Type.Simple; l.rectTransform.pivot = Mid; l.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            }
            var st = Img(root, Mid, OnMap(pts[0]), new Vector2(6, 20), Color.white); st.sprite = null; st.type = Image.Type.Simple; st.rectTransform.pivot = Mid; st.rectTransform.localRotation = Quaternion.Euler(0, 0, -rm.Track.Yaw(0) + 90);
            foreach (var r in rm.Racers.OrderBy(r => r == rm.Me)) { var d = Img(root, Mid, Vector2.zero, Vector2.one * (r == rm.Me ? 20 : 14), r == rm.Me ? new Color(.4f, 1, .45f) : GameConfig.TeamColor(r.plane.team), true); d.rectTransform.pivot = Mid; raceDots.Add((r, d.rectTransform)); }
        }
        Vector2 OnMap(Vector3 p) => (new Vector2(p.x, p.z) - mapMid) * mapScale;

        public void RaceToast(string s) { if (!toastText) return; toastText.text = s; toastUntil = Time.time + 1.8f; }

        static string Clock(float t) { t = Mathf.Max(0, t); return $"{(int)t / 60}:{t % 60:00.00}".Replace(',', '.'); }

        void RaceFrame()
        {
            var rm = RaceManager.I; var me = rm.Me; bool playing = mm.State == MatchState.Playing;
            rankText.text = $"{me.rank}<size=40>/{rm.Racers.Count}</size>"; rankText.color = me.rank == 1 ? Gold : Color.white;
            lapText.text = $"Vòng {me.Lap}/{RaceManager.Laps}"; clockText.text = Clock(me.Finished ? me.finish : rm.Clock);
            for (int i = 0; i < 6; i++)
            {
                var r = rm.Order[i]; orderRows[i].text = $"{i + 1}   {r.plane.DisplayName}{(r.Finished ? "   về đích" : "")}"; orderRows[i].color = r == me ? Gold : GameConfig.TeamColor(r.plane.team);
                orderBack[i].color = r == me ? new Color(.45f, .36f, .95f, .85f) : Panel;
            }
            speedText.text = $"{Mathf.RoundToInt(me.speed * 4)}<size=28> km/h</size>";
            if (RaceManager.Items)
            {
                for (int i = 0; i < 2; i++) { slotIcons[i].enabled = me.items[i] != RaceItem.None; slotIcons[i].sprite = RaceManager.Icon(me.items[i]); }
                var it = RaceManager.Info[(int)me.items[0]]; slotName.text = me.items[0] == RaceItem.None ? "" : $"<color=#FFC740>[Space] {it.name}</color>   {it.note}";
            }
            else
            {
                SetBar(gaugeFill, me.gauge); nitroGlow.rectTransform.sizeDelta = new Vector2(460 * me.NitroLeft, 10);
                for (int i = 0; i < 2; i++) { slotIcons[i].enabled = i < me.nitros; slots[i].color = i < me.nitros && Time.time % .6f < .3f && !me.Nitro ? new Color(.95f, .5f, .08f) : Panel; }
            }

            for (int i = 0; i < 2; i++)
            {
                var s = me.plane.Skill(i); float wait = rm.SkillWait(me, i), full = RaceManager.SkillInfo[s.id].cooldown;
                SetBar(raceSkillFill[i], me.CooldownLeft(i) > 0 ? 1 - wait / full : wait > 0 ? 0 : 1);
                raceSkillKey[i].text = $"<color=#FFC740>{(wait > 0 ? Mathf.CeilToInt(wait).ToString() : i == 0 ? "Q" : "E")}</color>   {s.title}"; raceSkillKey[i].color = wait > 0 ? new Color(1, 1, 1, .55f) : Color.white;
            }

            float c = rm.Clock; int n = Mathf.CeilToInt(-c);
            bigText.text = me.Finished ? $"HẠNG {me.rank}" : c < 0 ? (n <= 3 ? n.ToString() : "") : c < .9f ? "BAY!" : me.WrongWay ? "SAI CHIỀU" : "";
            bigText.fontSize = me.Finished || me.WrongWay ? 110 : 170;
            toastText.text = Time.time < toastUntil ? toastText.text : "";
            tipText.text = !playing || me.Finished ? "" : c < 0 ? "W ga    A D bẻ lái    Shift, K hoặc chuột phải drift    Space " + (RaceManager.Items ? "đạo cụ" : "N2O") + "    Q E kỹ năng" + "\nNhấn W đúng lúc \"BAY!\" để xuất phát nhanh"
                : me.Spinning ? "TRÚNG ĐÒN!" : me.MiniReady ? "<color=#FFC740>Nhấn W!</color>" : me.Ufo ? "BỊ UFO KÉO" : me.Cloaked ? "ĐANG TÀNG HÌNH" : !RaceManager.Items && me.nitros > 0 && !me.Nitro && c < 60 ? "Nhấn Space để xả N2O" : "";
            lockHint.SetActive(MouseLock.Supported && playing && !mm.MenuOpen && !MouseLock.Locked);
            closeText.text = NetGame.I.Rejoining ? "Mất kết nối, đang nối lại..." : rm.CloseAt > 0 && playing ? $"Kết thúc sau {Mathf.CeilToInt(Mathf.Max(0, rm.CloseAt - c))}" : "";
            inkA = Mathf.MoveTowards(inkA, me.Inked ? 1 : 0, Time.deltaTime * (me.Inked ? 6 : 1)); if (inkPane.gameObject.activeSelf != inkA > 0) inkPane.gameObject.SetActive(inkA > 0);
            if (inkA > 0) foreach (Transform t in inkPane.transform) t.GetComponent<Image>().color = new Color(.03f, .01f, .06f, inkA * .93f);

            foreach (var (r, tag) in tags) tag.gameObject.SetActive(!rm.HiddenFromMe(r) && Vector3.Distance(r.Pos, Camera.main.transform.position) < 260 && Place(tag, r.Pos + Vector3.up * 5));
            foreach (var (r, dot) in raceDots) { dot.anchoredPosition = OnMap(r.Pos); dot.gameObject.SetActive(!rm.HiddenFromMe(r)); }
            FeedFrame(-30);
            pause.gameObject.SetActive(mm.State == MatchState.Paused || mm.MenuOpen);
        }

        public void OnRaceEnd(bool win)
        {
            var rm = RaceManager.I; game.gameObject.SetActive(false); world.gameObject.SetActive(false); pause.gameObject.SetActive(false);
            end = Full("End", canvas); end.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .55f);
            string head = RaceManager.Teams ? (win ? "ĐỘI BẠN THẮNG" : "ĐỘI BẠN THUA") : rm.Me.Finished ? (win ? "VỀ NHẤT!" : $"HẠNG {rm.Me.rank}") : "CHƯA VỀ ĐÍCH";
            Txt(end, Mid, new Vector2(0, 360), new Vector2(1200, 120), head, 96, win ? Gold : Color.white, TextAnchor.MiddleCenter, true);
            var (b, r0) = rm.TeamPoints();
            Txt(end, Mid, new Vector2(0, 280), new Vector2(1200, 40), !RaceManager.Teams ? ModeNames[(int)MatchManager.Mode] : RaceManager.Items ? "Đội có người về nhất thắng" : $"Đội Xanh  {b}  -  {r0}  Đội Đỏ", 28, Color.white);
            bool pts = RaceManager.Teams && !RaceManager.Items;
            var t = Img(end, Mid, new Vector2(0, 40), new Vector2(940, 400), Panel).transform; string[] heads = { "Hạng", "Phi công", "Máy bay", "Thời gian", pts ? "Điểm" : "" }; float[] xs = { 40, 150, 430, 640, 830 };
            void Cell(int c, float y, string s, Color col) => Txt(t, new Vector2(0, 1), new Vector2(xs[c], y), new Vector2(270, 40), s, 26, col, TextAnchor.MiddleLeft, col == Dim);
            for (int c = 0; c < 5; c++) Cell(c, -14, heads[c], Dim);
            for (int i = 0; i < rm.Order.Length; i++)
            {
                var r = rm.Order[i]; float y = -66 - i * 52; var col = r == rm.Me ? Gold : GameConfig.TeamColor(r.plane.team);
                Cell(0, y, (i + 1).ToString(), col); Cell(1, y, r.plane.DisplayName, col); Cell(2, y, r.plane.data.title, col); Cell(3, y, r.Finished ? Clock(r.finish) : "Chưa về", col); if (pts) Cell(4, y, r.Finished ? RaceManager.Points[i].ToString() : "0", col);
            }
            EndButtons();
        }
    }
}
