using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BayBay
{
    /// Màn Viễn chinh: chọn loại ải, bản đồ chương bảy nút và bảng chi tiết ải.
    public partial class HUD
    {
        RectTransform expScreen, expTypes, expMap, expNodes, expPanel; Text expTitle, expChapter, expRegion, expTotal; BossStage expStage3D; GameObject expPrev, expNext;
        ExpType expType; bool expReady; int expChapterNo = 1, expPick = 1, expStars = 1; MenuStep expReturn; static bool expLinkUsed; static MenuStep expHome = MenuStep.Modes;
        static Sprite[] expArt;
        static readonly Vector2[] expSpots = { new(-430, 40), new(-290, 190), new(-130, 60), new(20, -70), new(150, 90), new(290, 210), new(420, 10) };

        void BuildExpedition()
        {
            expArt ??= new Sprite[3]; for (int i = 0; i < 3; i++) if (!expArt[i]) { var t = Resources.Load<Texture2D>(i == 0 ? "ModeCards/Battle" : i == 1 ? "Expedition/Elite" : "ModeCards/RaceSpeed"); if (t) expArt[i] = Sprite.Create(t, new Rect(0, 0, t.width, t.height), Mid); }
            expScreen = Full("Expedition", layout); var sky = Full("Backdrop", expScreen); sky.offsetMin = Vector2.one * -4000; sky.offsetMax = Vector2.one * 4000; sky.gameObject.AddComponent<Image>().color = WInk;
            var bg = WBox(expScreen, 0, -40, 1920, 1000, Color.white); bg.sprite = MakeVertGradSprite(new Color(.36f, .3f, .5f), new Color(.06f, .1f, .24f)); bg.type = Image.Type.Simple; bg.rectTransform.offsetMin = new Vector2(-4000, bg.rectTransform.offsetMin.y - 2000); bg.rectTransform.offsetMax = new Vector2(4000, bg.rectTransform.offsetMax.y);
            var bar = WBox(expScreen, 0, 500, 1920, 80, WInk); Flat(bar); var back = WBox(bar.transform, -890, 0, 86, 49, WBlue); Wire(back, "Back", BackExpedition); WArrow(back.transform, 0, 0, -1, Color.white, 21);
            expTitle = WText(bar.transform, -480, 2, 660, "", 36, Color.white, true); expTotal = WText(bar.transform, 720, 0, 420, "", 26, Gold);

            expTypes = Full("Types", expScreen);
            for (int i = 0; i < 3; i++)
            {
                int k = i; var c = ExpCatalog.TypeColors[i]; var frame = WBox(expTypes, (i - 1) * 588, -20, 556, 700, c); Wire(frame, "Type " + (ExpType)i, () => OpenMap((ExpType)k, 0)); var body = WBox(frame.transform, 0, 0, 548, 692, Ink).transform;
                var pic = WBox(body, 0, 170, 548, 346, Color.white); pic.type = Image.Type.Simple; if (expArt[i]) pic.sprite = expArt[i]; else pic.color = Slate;
                WText(body, 0, -44, 490, ExpCatalog.TypeNotes[i], 22, c, true); WText(body, 0, -92, 490, ExpCatalog.TypeNames[i], 46, Color.white, true);
                var info = WText(body, 0, -160, 490, "", 24, WMuted, true); info.name = "Info"; var go = WBox(body, 0, -276, 490, 82, c); Wire(go, "Go " + (ExpType)i, () => OpenMap((ExpType)k, 0)); var l = WText(go.transform, 0, 0, 470, "Tiếp tục", 30, Ink); NoShadow(l);
            }
            WText(expTypes, 0, -428, 1500, "Mở 5 chương đầu mỗi nhánh, 105 ải. Sao lưu trên máy này. Phần thưởng và chơi đội 3 người đang phát triển.", 21, WMuted);

            expMap = Full("Map", expScreen);
            expChapter = WText(expMap, -340, 402, 900, "", 42, Color.white); expRegion = WText(expMap, -340, 350, 900, "", 24, WIce);
            for (int d = -1; d <= 1; d += 2) { int dir = d; var b = WBox(expMap, -340 + d * 500, 385, 76, 76, WBlue); Wire(b, "Chapter " + d, () => OpenMap(expType, expChapterNo + dir)); WArrow(b.transform, 0, 0, d, Color.white, 26); if (d < 0) expPrev = b.gameObject; else expNext = b.gameObject; }
            expNodes = Rect("Nodes", expMap, Mid, new Vector2(-340, 0), Vector2.zero); expPanel = Rect("Panel", expMap, Mid, new Vector2(610, -20), new Vector2(620, 900));
            expScreen.gameObject.SetActive(false);

            var modes = BtnSmall(modeScreen, Vector2.up, new Vector2(372, -112), new Vector2(230, 56), "Ải viễn chinh", new Color(.72f, .2f, .32f), OpenExpedition, 22); modes.name = "ExpeditionModes";
        }

        void ExpeditionFromLink()
        {
            // Vừa đánh xong: quay lại đúng ải trên bản đồ.
            if (ExpeditionRun.Stage != null && !NetGame.I.Joined) { var s = ExpeditionRun.Stage; expStars = ExpeditionRun.Stars; expReturn = expHome; SetStep(MenuStep.Expedition); OpenMap(s.type, s.chapter, s.index); return; }
            if (expLinkUsed) return; expLinkUsed = true;
            var m = System.Text.RegularExpressions.Regex.Match(Application.absoluteURL ?? "", @"[?&]vienchinh(?:=(\w+))?(?:[&#]|$)"); if (!m.Success) return;
            if (m.Groups[1].Value == "mo") ExpProgress.OpenAll = true; OpenExpedition();
        }

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        internal void TestMap(ExpType t, int chapter, int index) => OpenMap(t, chapter, index);
        internal void TestStage(ExpStage s, int stars) => SetExpStage(s, stars);
#endif
        void OpenExpedition()
        {
            if (NetGame.I.Busy || NetGame.I.Joined || step == MenuStep.Expedition) return;
            expReturn = expHome = step is MenuStep.LobbyHub ? MenuStep.LobbyHub : MenuStep.Modes; SetStep(MenuStep.Expedition); ShowTypes();
        }
        /// Tiến độ thật cho nhãn trên đảo nổi, thay chuỗi mẫu cũ.
        static string ExpeditionTag() { var s = ExpProgress.Current(ExpType.Normal); int n = 0; for (int i = 1; i <= 7; i++) if (ExpProgress.Best(ExpCatalog.Get(s.type, s.chapter, i)) > 0) n++; return $"CHƯƠNG {s.chapter} • {n}/7"; }
        void BackExpedition()
        {
            if (expMap.gameObject.activeSelf) { ShowTypes(); return; }
            SetExpStage(null, 1); SetStep(AuthClient.LoggedIn ? expReturn : MenuStep.Modes);
        }

        void ShowTypes()
        {
            ClosePanel(); SetExpStage(null, expStars); expTypes.gameObject.SetActive(true); expMap.gameObject.SetActive(false); expTitle.text = "ẢI VIỄN CHINH"; int all = 0;
            for (int i = 0; i < 3; i++)
            {
                var t = (ExpType)i; int n = ExpProgress.TypeStars(t); all += n; var body = expTypes.GetChild(i).GetChild(0);
                foreach (Transform c in body) if (c.name == "Info") c.GetComponent<Text>().text = $"Chương {ExpProgress.ChaptersDone(t)}/{ExpCatalog.Chapters}     {n}/{ExpCatalog.Chapters * 21} sao";
            }
            expTotal.text = $"{all}/315 sao";
        }

        void OpenMap(ExpType t, int chapter, int index = 0)
        {
            if (chapter == 0) { var s = ExpProgress.Current(t); chapter = s.chapter; index = s.index; }
            expType = t; expChapterNo = Mathf.Clamp(chapter, 1, ExpCatalog.Chapters); expTypes.gameObject.SetActive(false); expMap.gameObject.SetActive(true); expTitle.text = ExpCatalog.TypeNames[(int)t];
            if (index == 0) { index = 1; for (int i = 1; i <= 7; i++) { var s = ExpCatalog.Get(t, expChapterNo, i); if (ExpProgress.Lock(s) == "") index = i; } }
            DrawMap(); PickStage(index);
        }

        void DrawMap()
        {
            for (int i = expNodes.childCount - 1; i >= 0; i--) Destroy(expNodes.GetChild(i).gameObject);
            var accent = ExpCatalog.TypeColors[(int)expType]; int c = expChapterNo, got = ExpProgress.ChapterStars(expType, c); expChapter.text = $"CHƯƠNG {c:00}"; expRegion.text = $"{ExpCatalog.Region(c)}   •   Boss {ExpCatalog.BossOf(c).title}"; expTotal.text = $"{got}/21 sao"; expPrev.SetActive(c > 1); expNext.SetActive(c < ExpCatalog.Chapters);
            WBox(expNodes, 0, 40, 1130, 560, new Color(.03f, .05f, .13f, .55f));
            for (int i = 0; i < 6; i++) { Vector2 a = expSpots[i], b = expSpots[i + 1], d = b - a; bool open = ExpProgress.Best(ExpCatalog.Get(expType, c, i + 1)) > 0; var l = WBox(expNodes, (a.x + b.x) / 2, (a.y + b.y) / 2, d.magnitude, 7, open ? accent : new Color(1, 1, 1, .16f)); Flat(l); l.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); }
            var thumbs = Resources.Load<Texture2D>("Bosses/Thumbs");
            for (int i = 1; i <= 7; i++)
            {
                int k = i; var s = ExpCatalog.Get(expType, c, i); bool boss = i == 7, locked = ExpProgress.Lock(s) != ""; float size = boss ? 168 : 104; int best = ExpProgress.Best(s);
                var rim = Img(expNodes, Mid, expSpots[i - 1], Vector2.one * size, locked ? new Color(.35f, .4f, .52f) : best > 0 ? accent : Gold, true); rim.name = "Rim" + i; Wire(rim, "Stage " + i, () => PickStage(k));
                var core = Img(rim.transform, Mid, Vector2.zero, Vector2.one * (size - 10), locked ? new Color(.1f, .13f, .22f) : WBlue, true);
                if (boss) { BossThumb(core.transform, thumbs, (c - 1) / 5, new Vector2(0, 6), new Vector2(132, 88)); if (locked) core.GetComponentInChildren<RawImage>().color = new Color(.35f, .35f, .45f); }
                WText(core.transform, 0, boss ? -52 : 0, 100, i.ToString(), boss ? 24 : 42, locked ? new Color(1, 1, 1, .45f) : Color.white);
                if (!locked || best > 0) ExpStars(rim.transform, new Vector2(0, -size / 2 - 20), best, 27); else WText(rim.transform, 0, -size / 2 - 20, 160, "Khóa", 18, WMuted);
            }
            for (int i = 0; i < 3; i++)
            {
                int need = (i + 1) * 7; bool full = got >= need; var chest = WBox(expNodes, (i - 1) * 350, -312, 330, 92, full ? new Color(.45f, .32f, .08f, .95f) : WBlue);
                WText(chest.transform, 0, 16, 310, $"Rương {need} sao", 25, full ? Gold : Color.white); WText(chest.transform, 0, -20, 310, full ? "Đủ sao, chờ mở phần thưởng" : $"{Mathf.Min(got, need)}/{need} sao", 18, WMuted);
            }
        }

        void ClosePanel() { if (expStage3D) { Destroy(expStage3D.gameObject); expStage3D = null; } if (expPanel) for (int i = expPanel.childCount - 1; i >= 0; i--) Destroy(expPanel.GetChild(i).gameObject); }

        void PickStage(int index)
        {
            expPick = index; ClosePanel(); var s = ExpCatalog.Get(expType, expChapterNo, index); string locked = ExpProgress.Lock(s); var accent = ExpCatalog.TypeColors[(int)expType];
            foreach (Transform n in expNodes) if (n.name.StartsWith("Stage ")) n.localScale = Vector3.one * (n.name == "Stage " + index ? 1.14f : 1);
            var p = WBox(expPanel, 0, 0, 620, 900, new Color(WInk.r, WInk.g, WInk.b, .96f)).transform; WText(p, 0, 412, 570, $"ẢI {s.Code}", 24, accent, true); WText(p, 0, 372, 570, s.name, 40, Color.white, true);
            if (s.chapter > ExpCatalog.Ready)
            {
                var pic = Rect("Boss", p, Mid, new Vector2(0, 130), new Vector2(480, 320)).gameObject.AddComponent<RawImage>(); pic.texture = Resources.Load<Texture2D>("Bosses/Thumbs"); int b = (s.chapter - 1) / 5; pic.uvRect = new UnityEngine.Rect(b % 4 / 4f, 1 - (b / 4 + 1) / 4f, .25f, .25f);
                WText(p, 0, -90, 570, "Chương này đang phát triển", 28, Gold); WText(p, 0, -140, 570, "Hiện chơi được chương 1 đến 5 ở mỗi nhánh.", 21, WMuted); return;
            }
            var view = Rect("View", p, Mid, new Vector2(0, 175), new Vector2(570, 320)).gameObject.AddComponent<RawImage>();
            if (s.IsBoss) { var load = WText(p, 0, 175, 500, "", 22, Color.white); expStage3D = view.gameObject.AddComponent<BossStage>(); expStage3D.onStatus = t => { if (load) load.text = t; }; view.texture = expStage3D.Output; expStage3D.Show(ExpCatalog.BossOf(s.chapter)); }
            else { view.raycastTarget = false; if (expArt[(int)expType]) view.texture = expArt[(int)expType].texture; view.uvRect = new UnityEngine.Rect(0, .06f, 1, .88f); }
            var goal = WText(p, 0, -14, 570, "", 25, Gold, true); var info = Txt(p, Mid, new Vector2(0, -80), new Vector2(570, 84), "", 20, WMuted, TextAnchor.UpperLeft); var power = WText(p, 0, -262, 570, "", 22, Color.white, true); var tabs = new Image[3];
            for (int i = 0; i < 3; i++) { int k = i + 1; var t = tabs[i] = WBox(p, (i - 1) * 192, -186, 182, 88, WBlue); Wire(t, "Stars " + k, () => { expStars = k; Refresh(); }); WText(t.transform, 0, 18, 176, ExpCatalog.StarNames[i], 22, Color.white); ExpStars(t.transform, new Vector2(0, -20), k, 22); }
            var go = WBox(p, 0, -376, 570, 86, locked == "" ? new Color(.93f, .42f, .06f) : new Color(.25f, .3f, .4f)); WText(go.transform, 0, 0, 550, locked == "" ? "CHỌN PHI CƠ" : locked, 30, Color.white); if (locked == "") Wire(go, "Launch", () => { SetExpStage(s, expStars); editingPlane = false; SetStep(MenuStep.Aircraft); });
            Refresh();

            void Refresh()
            {
                for (int i = 0; i < 3; i++) tabs[i].color = i == expStars - 1 ? new Color(accent.r * .7f, accent.g * .7f, accent.b * .7f) : WBlue; goal.text = ExpCatalog.Objective(s, expStars); var lines = new List<string>();
                if (s.IsBoss && !s.IsRace) lines.Add(ExpCatalog.FormNotes[Mathf.Min(s.chapter, 5) - 1]);
                foreach (var m in ExpCatalog.Mods) if ((s.mods & m.Key) != 0) lines.Add($"<color=#FF9A55>{m.Value.name}</color>: {m.Value.note}");
                if (!s.IsRace) lines.Add($"Thời gian {(int)s.limit / 60}:{s.limit % 60:00}   •   Hồi sinh {ExpCatalog.Revives(s)} lượt"); else if (lines.Count == 0) lines.Add("Dùng điều khiển, drift và N2O như chế độ đua."); info.text = string.Join("\n", lines);
                if (s.IsRace) { power.text = $"Sao cao nhất: {ExpProgress.Best(s)}/3"; return; }
                int need = ExpCatalog.Recommended(s, expStars), have = ExpCatalog.Power(mm.config.planes[MatchManager.Selected]); string hex = have >= need ? "#66FF88" : have >= need * .8f ? "#FFC740" : "#FF6A5A", word = have >= need ? "đủ" : have >= need * .8f ? "hơi thiếu" : "thiếu nhiều"; power.supportRichText = true;
                power.text = $"Lực chiến đề xuất {need:N0}   •   hiện tại <color={hex}>{have:N0} ({word})</color>";
            }
        }
    }
}
