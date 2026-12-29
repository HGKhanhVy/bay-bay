using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BayBay
{
    /// HUD của Viễn chinh: mục tiêu, máu và bộ phận tàu mẹ, mũi tên chỉ địch, radar tròn, màn tổng kết.
    public partial class HUD
    {
        ExpeditionRun exp; Text expGoal, expAlert, expTime, expLives, expRaceGoal, expRaceAlert, expBossName, expBossNote; RectTransform expBoss, expRadar; Image expBossFill, expAlertBox;
        class PartRow { public Damageable d; public Image box, fill; public Text name; }
        class Pin { public RectTransform root, arrow; public Text text; public Image icon; }
        class Blip { public RectTransform rt; public Image img; }
        readonly List<PartRow> partRows = new(); readonly List<Pin> pins = new(); readonly List<Blip> blips = new();

        public void OnExpeditionStart(ExpeditionRun run)
        {
            exp = run; mm = MatchManager.I; if (menu) Destroy(menu.gameObject); var tl = new Vector2(0, 1); var s = ExpeditionRun.Stage; var p = mm.Player;
            world = Full("World", canvas); game = Full("Game", canvas);
            hurt = Full("Hurt", game).gameObject.AddComponent<Image>(); hurt.raycastTarget = false; hurt.color = Color.clear;
            hpFill = SlantBar(game, tl, new Vector2(150, -44), new Vector2(430, 46), new Color(1, .42f, .55f), new Color(1, .82f, .28f));
            hpText = Txt(hpFill.transform.parent.parent, Mid, Vector2.zero, new Vector2(400, 40), "", 22, Color.white, TextAnchor.MiddleCenter, true);
            boostFill = SlantBar(game, tl, new Vector2(142, -94), new Vector2(300, 26), new Color(.25f, .85f, .85f), new Color(.45f, 1, .9f));
            var face = Plate(game, tl, new Vector2(34, -26), new Vector2(124, 116), new Color(.24f, .19f, .5f, 1), .12f);
            var ic = Img(face.transform, Mid, Vector2.zero, new Vector2(130, 98), Color.white); ic.sprite = p.data.icon; ic.type = Image.Type.Simple; ic.preserveAspect = true;
            expLives = Txt(game, tl, new Vector2(40, -150), new Vector2(420, 34), "", 22, Color.white, TextAnchor.MiddleLeft, true);
            BuildKit(p, false);

            expTime = Txt(Plate(game, Top, new Vector2(0, -14), new Vector2(136, 52), Panel, 0).transform, Mid, Vector2.zero, new Vector2(130, 46), "", 32, Color.white, TextAnchor.MiddleCenter, true);
            expGoal = Txt(game, Top, new Vector2(0, -72), new Vector2(1000, 40), "", 27, Gold, TextAnchor.MiddleCenter, true);
            var tag = Plate(game, Vector2.one, new Vector2(-34, -26), new Vector2(300, 84), new Color(.24f, .19f, .5f, 1), .12f).transform; int t = (int)s.type;
            Txt(tag, Mid, new Vector2(0, 16), new Vector2(280, 34), $"{ExpCatalog.TypeNames[t]}  {s.Code}", 23, Color.white, TextAnchor.MiddleCenter, true); ExpStars(tag, new Vector2(0, -18), ExpeditionRun.Stars, 24);
            expAlertBox = Img(game, Mid, new Vector2(0, 250), new Vector2(1000, 64), Panel);
            expAlert = Txt(game, Mid, new Vector2(0, 250), new Vector2(1400, 60), "", 38, new Color(1, .78f, .45f), TextAnchor.MiddleCenter, true);
            status = Txt(game, Bottom, new Vector2(0, 180), new Vector2(700, 40), "", 28, Gold, TextAnchor.MiddleCenter, true);
            respawn = Txt(game, Mid, new Vector2(0, 90), new Vector2(900, 120), "", 48, Color.white, TextAnchor.MiddleCenter, true);
            BuildLockHint(); BuildAim();
            if (s.IsBoss) BuildBossBar(s);

            expRadar = Img(game, new Vector2(1, 0), new Vector2(-26, 26), new Vector2(230, 230), new Color(.04f, .06f, .14f, .8f), true).rectTransform;
            var rim = Img(expRadar, Mid, Vector2.zero, new Vector2(230, 230), new Color(.4f, .7f, 1, .8f)); rim.sprite = ringSprite; rim.type = Image.Type.Simple;
            var me = Img(expRadar, Mid, Vector2.zero, new Vector2(13, 13), new Color(.4f, 1, .45f)); me.sprite = null; me.type = Image.Type.Simple; me.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            BuildPause(); lastHp = p.Hp;
        }

        void BuildBossBar(ExpStage s)
        {
            expBoss = Rect("Boss", game, Top, new Vector2(0, -116), new Vector2(900, 90));
            expBossName = Txt(expBoss, Top, Vector2.zero, new Vector2(880, 32), ExpCatalog.Forms[Mathf.Min(s.chapter, 5) - 1].ToUpperInvariant(), 25, Color.white, TextAnchor.MiddleCenter, true);
            expBossFill = SlantBar(expBoss, Top, new Vector2(0, -34), new Vector2(820, 30), new Color(1, .25f, .12f), new Color(1, .62f, .2f));
            foreach (float k in new[] { .35f, .7f }) Flat(Img(expBossFill.transform.parent, Mid, new Vector2((k - .5f) * 800, 0), new Vector2(4, 24), Color.white));
            expBossNote = Txt(expBoss, Top, new Vector2(0, -66), new Vector2(880, 28), "", 19, Color.white, TextAnchor.MiddleCenter, true);
            expBoss.gameObject.SetActive(false);
        }

        /// Địch mới sinh giữa trận: thêm thanh máu.
        public void TrackFoe(PlaneController p) { if (world) AddBar(p, 74, p.DisplayName); }

        /// Font của game không có ký tự sao (web không mượn được font hệ thống), nên vẽ bằng hình.
        static Sprite starShape;
        static Sprite StarShape
        {
            get
            {
                if (starShape) return starShape; const int n = 96; var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "Star", wrapMode = TextureWrapMode.Clamp }; var px = new Color32[n * n];
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    int hit = 0; for (int k = 0; k < 16; k++)
                    {
                        var p = new Vector2((x + (k % 4 + .5f) / 4) / n * 2 - 1, (y + (k / 4 + .5f) / 4) / n * 2 - 1 + .06f); float a = Mathf.Repeat(Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg, 72); if (a > 36) a = 72 - a; a *= Mathf.Deg2Rad;
                        // Cạnh nối đỉnh ngoài (0°, bán kính 1) với đỉnh trong (36°, bán kính .45).
                        Vector2 q = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * p.magnitude, o = new Vector2(0, 1), e = new Vector2(Mathf.Sin(.6283f), Mathf.Cos(.6283f)) * .45f - o; if (e.x * (q.y - o.y) - e.y * (q.x - o.x) < 0) hit++;
                    }
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(hit * 255 / 16));
                }
                t.SetPixels32(px); t.Apply(true, true); return starShape = Sprite.Create(t, new Rect(0, 0, n, n), Mid);
            }
        }
        void ExpStars(Transform parent, Vector2 pos, int on, float size, float gap = 1.15f)
        {
            for (int i = 0; i < 3; i++) { var g = Img(parent, Mid, pos + new Vector2((i - 1) * size * gap, 0), Vector2.one * size, i < on ? Gold : new Color(1, 1, 1, .22f)); g.sprite = StarShape; g.type = Image.Type.Simple; g.raycastTarget = false; }
        }

        void ExpeditionFrame()
        {
            var p = mm.Player; bool playing = mm.State == MatchState.Playing;
            for (int i = bars.Count - 1; i >= 0; i--)
            {
                var b = bars[i]; if (!b.target) { Destroy(b.root.gameObject); bars.RemoveAt(i); continue; }
                var pl = b.target as PlaneController; bool on = pl && pl.Shown && !p.Jammed && Vector3.Distance(pl.Pos, Camera.main.transform.position) < 330 && Place(b.root, pl.Pos + Vector3.up * (4 + pl.radius * .6f));
                b.root.gameObject.SetActive(on); if (on) SetBar(b.fill, b.target.Hp / b.target.maxHp);
            }
            PopFrame(); FeedFrame(-136);
            int sec = Mathf.CeilToInt(exp.TimeLeft); expTime.text = $"{sec / 60}:{sec % 60:00}"; expTime.color = sec < 20 ? new Color(1, .45f, .35f) : Color.white;
            expGoal.text = exp.Goal; expAlert.text = exp.Alert; expAlertBox.enabled = exp.Alert != ""; if (exp.Alert != "") expAlertBox.rectTransform.sizeDelta = new Vector2(expAlert.preferredWidth + 60, 60); expLives.text = $"Lượt hồi sinh   {exp.Revives}";
            float hp = p.Hp / p.maxHp; SetBar(hpFill, hp); hpFill.color = hp > .28f || Time.unscaledTime % .4f < .2f ? Color.white : new Color(1, .3f, .3f);
            SetBar(boostFill, p.Energy); hpText.text = $"{Mathf.CeilToInt(p.Hp)} / {p.maxHp:0}"; KitFrame(p);
            UpdateAim(p, playing); BossFrame(); PinFrame(p, playing); RadarFrame(p);
            lockHint.SetActive(MouseLock.Supported && playing && !mm.MenuOpen && !MouseLock.Locked);
            status.text = !p.Alive || !playing ? "" : PlayerInput.FreeLooking ? "NHÌN TỰ DO (giữ Alt)" : p.Jammed ? "NHIỄU RADAR" : p.Slowed ? "BỊ LÀM CHẬM" : p.Cloaked ? "ĐANG TÀNG HÌNH" : p.Shielded ? "KHIÊN" : "";
            respawn.text = p.Alive || !playing ? "" : $"Bị bắn hạ\n<size=64>Hồi sinh sau {Mathf.CeilToInt(Mathf.Clamp(p.RespawnAt - Time.time, 0, 99))}</size>";
            if (p.Hp < lastHp - 1) hurtA = Mathf.Min(.28f, hurtA + .1f);
            lastHp = p.Hp; hurtA = Mathf.MoveTowards(hurtA, 0, Time.deltaTime * .5f); hurt.color = new Color(1, .1f, .05f, hurtA);
            pause.gameObject.SetActive(mm.State == MatchState.Paused || mm.MenuOpen);
        }

        void PopFrame()
        {
            for (int i = pops.Count - 1; i >= 0; i--)
            {
                var o = pops[i]; o.t += Time.deltaTime * 1.5f; if (o.t >= 1) { Destroy(o.text.gameObject); pops.RemoveAt(i); continue; }
                o.text.enabled = Place(o.text.rectTransform, o.pos + Vector3.up * o.t * 6); var c = o.text.color; c.a = 1 - o.t * o.t; o.text.color = c;
            }
        }

        void BossFrame()
        {
            var b = exp.Boss; if (!expBoss) return; bool on = b && !exp.Loading; if (expBoss.gameObject.activeSelf != on) expBoss.gameObject.SetActive(on); if (!on) return;
            SetBar(expBossFill, b.Hp / b.maxHp); expBossFill.color = b.ShieldUp ? new Color(.55f, .75f, 1) : Color.white;
            expBossNote.text = $"Giai đoạn {Mathf.Min(b.Phase, 4)}   •   {Mathf.CeilToInt(100 * b.Hp / b.maxHp)}%" + (b.ShieldUp ? "   •   ĐANG CÓ KHIÊN" : "");
            if (partRows.Count == 0)
            {
                int n = 0; foreach (var part in b.Parts) if (part && part.objective)
                {
                    var box = Img(game, new Vector2(0, 1), new Vector2(34, -196 - n++ * 40), new Vector2(236, 36), Panel);
                    partRows.Add(new PartRow { d = part, box = box, name = Txt(box.transform, Mid, new Vector2(0, 4), new Vector2(220, 26), part.label, 17, Color.white, TextAnchor.MiddleLeft, true), fill = MakeBar(box.transform, Bottom, new Vector2(0, 3), new Vector2(222, 7), new Color(1, .55f, .2f)) });
                }
            }
            foreach (var r in partRows) { bool up = r.d && r.d.Alive; SetBar(r.fill, up ? r.d.Hp / r.d.maxHp : 0); r.name.color = up ? Color.white : new Color(1, 1, 1, .35f); r.box.color = mm.Player.lockTarget == r.d && up ? new Color(.5f, .28f, .1f, .95f) : Panel; }
        }

        /// Dấu trên màn hình cho mục tiêu chính và địch; ra ngoài khung nhìn thì ghim vào mép.
        void PinFrame(PlaneController p, bool playing)
        {
            int n = 0; var cam = Camera.main; var half = canvas.rect.size * .5f - new Vector2(80, 90); float h = Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad);
            void Pin(Vector3 at, string text, Color c, bool always)
            {
                var v = cam.transform.InverseTransformPoint(at); var s = new Vector2(v.x, v.y) / (Mathf.Max(1, Mathf.Abs(v.z)) * h) * canvas.rect.height * .5f;
                bool outside = v.z < 0 || Mathf.Abs(s.x) > half.x || Mathf.Abs(s.y) > half.y; if (!outside && !always) return;
                if (v.z < 0) s = new Vector2(Mathf.Sign(v.x) * half.x, Mathf.Clamp(-s.y, -half.y * .5f, half.y * .5f));
                if (n == pins.Count)
                {
                    var root = Rect("Pin", world, Mid, Vector2.zero, new Vector2(40, 40)); var i = Img(root, Mid, Vector2.zero, new Vector2(16, 16), c); i.sprite = null; i.type = Image.Type.Simple; i.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
                    pins.Add(new Pin { root = root, icon = i, text = Txt(root, Mid, new Vector2(0, 24), new Vector2(240, 26), "", 17, Color.white, TextAnchor.MiddleCenter, true) });
                }
                var q = pins[n++]; q.root.gameObject.SetActive(true); q.icon.color = c; q.text.text = text; q.root.anchoredPosition = new Vector2(Mathf.Clamp(s.x, -half.x + (partRows.Count > 0 ? 270 : 0), half.x), Mathf.Clamp(s.y, -half.y + 60, half.y - 120));
            }
            if (playing)
            {
                foreach (var m in exp.Marks) Pin(m.Pos + Vector3.up * 14, $"{m.label}  {Vector3.Distance(m.Pos, p.Pos):0} m", m.team == p.team ? new Color(.35f, .75f, 1) : new Color(1, .5f, .2f), true);
                if (exp.Boss && !exp.Loading && !exp.Boss.Dying)
                {
                    Pin(exp.Boss.Pos + Vector3.up * 10, $"Tàu mẹ  {Vector3.Distance(exp.Boss.Pos, p.Pos):0} m", new Color(1, .3f, .2f), false);
                    foreach (var e in exp.Boss.Extras) Pin(e.Pos, e.label, new Color(1, .75f, .25f), true);
                    if (exp.Boss.Phase >= 3) foreach (var c in exp.Boss.Parts) if (c && c.label == "Lõi chính") Pin(c.Pos, "LÕI", Gold, true);
                }
                if (exp.Zone.w > 0) Pin(exp.Zone, $"Cứ điểm  {Vector3.Distance(exp.Zone, p.Pos):0} m", new Color(.3f, .85f, 1), true);
                if (mm.blueBase.gameObject.activeInHierarchy) Pin(mm.blueBase.Pos + Vector3.up * 26, "Căn cứ", new Color(.35f, .75f, 1), true);
                if (!p.Jammed) foreach (var e in PlaneController.Planes) if (e.team != p.team && e.Alive && e.VisibleTo(p.team)) Pin(e.Pos, "", new Color(1, .35f, .28f), false);
            }
            for (int i = n; i < pins.Count; i++) if (pins[i].root.gameObject.activeSelf) pins[i].root.gameObject.SetActive(false);
        }

        void RadarFrame(PlaneController p)
        {
            int n = 0; const float range = 330; var turn = Quaternion.Euler(0, -PlayerYaw(p), 0);
            void Dot(Vector3 at, Color c, float size)
            {
                var v = turn * Damageable.Flat(at - p.Pos) / range; var q = Vector2.ClampMagnitude(new Vector2(v.x, v.z), 1) * 104;
                if (n == blips.Count) { var i = Img(expRadar, Mid, Vector2.zero, Vector2.one, c, true); blips.Add(new Blip { rt = i.rectTransform, img = i }); }
                var b = blips[n++]; b.img.enabled = true; b.img.color = c; b.rt.sizeDelta = Vector2.one * size; b.rt.anchoredPosition = q;
            }
            if (exp.Zone.w > 0) Dot(exp.Zone, new Color(.3f, .85f, 1, .5f), 36);
            if (mm.blueBase.gameObject.activeInHierarchy) Dot(mm.blueBase.Pos, new Color(.35f, .75f, 1), 18);
            if (exp.Boss && !exp.Loading) Dot(exp.Boss.Pos, new Color(1, .3f, .15f), 30);
            foreach (var m in exp.Marks) Dot(m.Pos, m.team == p.team ? new Color(.35f, .75f, 1) : new Color(1, .65f, .2f), 15);
            if (!p.Jammed) foreach (var e in PlaneController.Planes) if (e.team != p.team && e.Alive && e.VisibleTo(p.team)) Dot(e.Pos, new Color(1, .35f, .28f), 11);
            for (int i = n; i < blips.Count; i++) blips[i].img.enabled = false;
        }
        static float PlayerYaw(PlaneController p) => PlayerInput.Active ? PlayerInput.AimYaw : p.Heading;

        // ---------------- Ải đua ----------------
        void ExpRaceFrame()
        {
            var r = ExpeditionRace.I;
            if (!expRaceGoal)
            {
                var s = ExpeditionRun.Stage; var box = Img(game, Top, new Vector2(0, -14), new Vector2(860, 84), Panel).transform;
                Txt(box, Top, new Vector2(0, -6), new Vector2(840, 28), $"{ExpCatalog.TypeNames[2]} {s.Code}   •   {s.name}", 19, Dim, TextAnchor.MiddleCenter, true); expRaceGoal = Txt(box, Top, new Vector2(0, -36), new Vector2(840, 40), "", 27, Gold, TextAnchor.MiddleCenter, true);
                expRaceAlert = Txt(game, Top, new Vector2(0, -150), new Vector2(1200, 50), "", 34, new Color(1, .55f, .3f), TextAnchor.MiddleCenter, true);
            }
            expRaceGoal.text = r.Goal; expRaceAlert.text = r.Alert != "" ? r.Alert : r.BossText != "" ? $"{r.BossText}   •   cách {Mathf.Max(0, r.BossGap):0} m" : ""; closeText.text = NetGame.I.Rejoining ? closeText.text : "";
        }

        // ---------------- Tổng kết ----------------
        public void OnExpeditionEnd()
        {
            var s = ExpeditionRun.Stage; var (win, before, after) = MatchManager.ExpResult; game.gameObject.SetActive(false); world.gameObject.SetActive(false); if (pause) pause.gameObject.SetActive(false);
            end = Full("End", canvas); end.gameObject.AddComponent<Image>().color = new Color(.01f, .02f, .06f, .72f);
            Txt(end, Mid, new Vector2(0, 372), new Vector2(1400, 40), $"{ExpCatalog.TypeNames[(int)s.type]}  {s.Code}   •   {s.name}   •   {ExpCatalog.StarNames[ExpeditionRun.Stars - 1]}", 26, Color.white, TextAnchor.MiddleCenter, true);
            Txt(end, Mid, new Vector2(0, 290), new Vector2(1200, 120), win ? "VƯỢT ẢI THÀNH CÔNG" : "THẤT BẠI", 84, win ? Gold : new Color(1, .4f, .35f), TextAnchor.MiddleCenter, true);
            Txt(end, Mid, new Vector2(0, 218), new Vector2(1200, 40), mm.EndReason, 28, Color.white);
            ExpStars(end, new Vector2(0, 122), after, 96);
            Txt(end, Mid, new Vector2(0, 38), new Vector2(1200, 40), after > before ? $"Nhận thêm {after - before} sao   •   Chương {s.chapter}: {ExpProgress.ChapterStars(s.type, s.chapter)}/21 sao" : win ? $"Sao cao nhất vẫn là {after}" : "Thua không làm mất sao đã có", 25, after > before ? new Color(.5f, 1, .6f) : Dim, TextAnchor.MiddleCenter, true);
            var p = mm.Player; var stats = s.IsRace ? $"Thời gian   {Clock(RaceManager.I.Clock)}" : $"Thời gian   {Clock(ExpeditionRun.I.Clock)}      Hạ địch   {p.Kills}      Sát thương   {p.DamageDealt:N0}      Bị hạ   {p.Deaths}";
            Txt(Img(end, Mid, new Vector2(0, -42), new Vector2(1000, 74), Panel).transform, Mid, Vector2.zero, new Vector2(980, 60), stats, 26, Color.white, TextAnchor.MiddleCenter, true);
            var next = ExpCatalog.Next(s); bool go = after > 0 && next != null && ExpProgress.Lock(next) == ""; float x = go ? -390 : -200;
            Btn(end, Mid, new Vector2(x, -170), new Vector2(360, 80), "Chơi lại", win ? new Color(.3f, .35f, .45f) : new Color(.95f, .5f, .08f), () => mm.Restart(true));
            Btn(end, Mid, new Vector2(x + (go ? 390 : 400), -170), new Vector2(360, 80), "Về bản đồ", new Color(.12f, .42f, .85f), () => mm.Restart(false));
            if (go) Btn(end, Mid, new Vector2(390, -170), new Vector2(360, 80), "Ải tiếp theo", new Color(.95f, .5f, .08f), () => { SetExpStage(next, ExpeditionRun.Stars); mm.Restart(true); });
        }

        static void SetExpStage(ExpStage s, int stars)
        {
            ExpeditionRun.Stage = s; ExpeditionRun.Stars = stars;
            NetGame.I.SetMode(s == null || !s.IsRace ? GameMode.Battle : s.mission == Mission.RaceItems ? GameMode.RaceItem : GameMode.RaceSpeed);
        }
    }
}
