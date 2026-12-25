using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BayBay
{
    /// Toàn bộ giao diện, dựng bằng code: chọn máy bay, HUD trong trận, bản đồ nhỏ, kết quả.
    public partial class HUD : MonoBehaviour
    {
        public static HUD I;
        static readonly Color Panel = new(.16f, .13f, .36f, .88f), Edge = new(.55f, .52f, .95f), Lime = new(.35f, 1, .55f), Gold = new(1, .78f, .25f), Dim = new(.7f, .78f, .88f);
        static readonly Vector2 Mid = new(.5f, .5f), Top = new(.5f, 1), Bottom = new(.5f, 0);

        class Bar { public RectTransform root; public Image fill; public Text label; public Damageable target; }
        class Pop { public Text text; public Vector3 pos; public float t; }

        MatchManager mm;
        Sprite round, disc, ringSprite;
        RectTransform canvas, menu, game, world, end, pause, map;
        readonly List<Bar> bars = new();
        readonly List<Pop> pops = new();
        readonly List<(Text text, float until)> feed = new();
        readonly List<(Image img, Damageable d)> dots = new();
        readonly Image[] skillFill = new Image[2];
        readonly Text[] skillCd = new Text[2], skillKey = new Text[2];
        readonly List<Image> cards = new();
        Image blueFill, redFill, hpFill, boostFill, hurt;
        Text timer, blueKills, redKills, hpText, respawn, status, title, role, desc, skills, stats;
        float hurtA, lastHp, lockSize;
        RectTransform reticle, noseDot, bracket, leadDot;
        Text lockText;
        RectTransform solo, lobby;
        InputField codeInput;
        GameObject startBtn, readyBtn, statusBox, dragHint, lockHint;
        Text lobbyCode, netStatus;
        readonly Image[] seatRows = new Image[6];
        readonly Text[] seatNames = new Text[6], seatPlanes = new Text[6];
        int seen = -1;
        readonly List<(RectTransform root, RectTransform arrow, Text text, BaseCore core)> beacons = new();
        const float MapScale = 6.6f;

        void Awake()
        {
            I = this;
            round = MakeSprite(32, 10); disc = MakeSprite(64, 32); ringSprite = MakeRing(64, 27, 31);
            var c = gameObject.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay;
            var s = gameObject.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.matchWidthOrHeight = .5f;
            gameObject.AddComponent<GraphicRaycaster>();
            canvas = (RectTransform)transform;
            if (!FindAnyObjectByType<EventSystem>())
                new GameObject("EventSystem", typeof(EventSystem)).AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        void Start() { mm = MatchManager.I; if (mm.State == MatchState.Menu) BuildMenu(); }

        // ---------------- Hàm dựng UI ----------------
        static Sprite MakeSprite(int size, float r)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float h = size / 2f;
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                var q = new Vector2(Mathf.Max(0, Mathf.Abs(x + .5f - h) - h + r), Mathf.Max(0, Mathf.Abs(y + .5f - h) - h + r));
                t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(r - q.magnitude + .5f)));
            }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, size, size), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect, Vector4.one * (r - .5f));
        }

        static Sprite MakeRing(int size, float r0, float r1)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                float d = new Vector2(x + .5f - size / 2f, y + .5f - size / 2f).magnitude;
                t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(d - r0 + .5f) * Mathf.Clamp01(r1 - d + .5f)));
            }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, size, size), Vector2.one * .5f);
        }

        /// Ô xiên có viền sáng.
        Image Plate(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color fill, float skew = .3f)
        {
            var e = Img(parent, anchor, pos, size, Edge); e.sprite = null; e.type = Image.Type.Simple; e.gameObject.AddComponent<Slant>().skew = skew;
            var b = Img(e.transform, Mid, Vector2.zero, size - Vector2.one * 8, fill); b.sprite = null; b.type = Image.Type.Simple; b.gameObject.AddComponent<Slant>().skew = skew;
            return b;
        }
        Image SlantBar(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color a, Color b)
        {
            var bg = Plate(parent, anchor, pos, size, new Color(.07f, .05f, .18f, 1));
            var hold = Full("Fill", bg.transform); hold.offsetMin = Vector2.one * 3; hold.offsetMax = Vector2.one * -3;
            var f = Img(hold, Vector2.zero, Vector2.zero, Vector2.zero, Color.white); f.sprite = null; f.type = Image.Type.Simple;
            f.rectTransform.pivot = Mid; f.rectTransform.anchorMax = Vector2.one; f.rectTransform.offsetMin = f.rectTransform.offsetMax = Vector2.zero;
            var g = f.gameObject.AddComponent<Slant>(); g.skew = .3f; g.left = a; g.right = b;
            return f;
        }

        static RectTransform Rect(string n, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var r = new GameObject(n, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false); r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = pos; r.sizeDelta = size;
            return r;
        }

        static RectTransform Full(string n, Transform parent)
        {
            var r = Rect(n, parent, Vector2.zero, Vector2.zero, Vector2.zero); r.anchorMax = Vector2.one; r.pivot = Mid;
            return r;
        }

        Image Img(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color c, bool circle = false)
        {
            var i = Rect("Image", parent, anchor, pos, size).gameObject.AddComponent<Image>();
            i.sprite = circle ? disc : round; i.type = circle ? Image.Type.Simple : Image.Type.Sliced; i.color = c; i.raycastTarget = false;
            return i;
        }

        Text Txt(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string s, int fs, Color c, TextAnchor al = TextAnchor.MiddleCenter, bool bold = false)
        {
            var t = Rect("Text", parent, anchor, pos, size).gameObject.AddComponent<Text>();
            t.font = bold ? mm.config.fontBold : mm.config.font; t.text = s; t.fontSize = fs; t.color = c; t.alignment = al; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            var o = t.gameObject.AddComponent<Shadow>(); o.effectColor = new Color(0, 0, 0, .6f); o.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        /// Thanh có nền; trả về phần ruột, co giãn bằng anchorMax.x.
        Image MakeBar(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color c)
        {
            var bg = Img(parent, anchor, pos, size, new Color(0, 0, 0, .65f));
            var f = Img(bg.transform, Vector2.zero, Vector2.zero, Vector2.zero, c);
            f.sprite = null; f.type = Image.Type.Simple;
            f.rectTransform.anchorMax = Vector2.one; f.rectTransform.offsetMin = Vector2.one * 2; f.rectTransform.offsetMax = Vector2.one * -2;
            return f;
        }
        static void SetBar(Image f, float v) => f.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(v), 1);

        Button Btn(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string s, Color c, System.Action act)
        {
            var i = Img(parent, anchor, pos, size, c); i.raycastTarget = true;
            var b = i.gameObject.AddComponent<Button>(); b.onClick.AddListener(() => { Sfx.PlayUI(Sfx.Click); act(); });
            Txt(i.transform, Mid, Vector2.zero, size, s, 30, Color.white, TextAnchor.MiddleCenter, true);
            return b;
        }

        // ---------------- Màn chọn máy bay ----------------
        void BuildMenu()
        {
            menu = Full("Menu", canvas);
            Txt(menu, Top, new Vector2(0, -22), new Vector2(1200, 110), "BAY BAY", 92, Color.white, TextAnchor.MiddleCenter, true);
            modeNote = Txt(menu, Top, new Vector2(0, -126), new Vector2(1200, 40), "Không chiến hẻm núi 3 đấu 3  -  phá căn cứ địch để thắng", 27, Color.white);

            var info = Img(menu, new Vector2(1, .5f), new Vector2(-40, 75), new Vector2(500, 570), Panel).transform;
            title = Txt(info, Top, new Vector2(0, -20), new Vector2(440, 50), "", 42, Color.white, TextAnchor.MiddleLeft, true);
            role = Txt(info, Top, new Vector2(0, -72), new Vector2(440, 34), "", 25, Gold, TextAnchor.MiddleLeft);
            desc = Txt(info, Top, new Vector2(0, -114), new Vector2(440, 80), "", 23, Dim, TextAnchor.UpperLeft);
            stats = Txt(info, Top, new Vector2(0, -204), new Vector2(440, 120), "", 23, Color.white, TextAnchor.UpperLeft);
            skills = Txt(info, Top, new Vector2(0, -330), new Vector2(440, 230), "", 22, Color.white, TextAnchor.UpperLeft);

            var help = Img(solo = Full("Solo", menu), new Vector2(0, .5f), new Vector2(40, 75), new Vector2(430, 430), Panel).transform;
            helpText = Txt(help, Top, new Vector2(0, -18), new Vector2(385, 400),
                "<size=30><b>Điều khiển</b></size>\n\n<b>Chuột</b>   lái và ngắm\n<b>Chuột trái</b>   bắn\n<b>W</b> / Shift   tăng tốc\n<b>S</b>   phanh, quay đầu gắt\n<b>A D</b>   lướt ngang\n<b>Q</b> / chuột phải   kỹ năng 1\n<b>E</b> / Space   kỹ năng 2\n<b>Esc</b>   tạm dừng\n\nBay vào mây để ẩn mình.", 23, Color.white, TextAnchor.UpperLeft);

            int count = mm.config.planes.Length; float step = Mathf.Min(226, 1840f / count);
            for (int i = 0; i < count; i++)
            {
                int k = i; var p = mm.config.planes[i];
                var b = Btn(menu, Bottom, new Vector2((i - (count - 1) / 2f) * step, 136), new Vector2(step - 12, 158), "", Panel, () => Pick(k));
                var ic = Img(b.transform, Top, new Vector2(0, -2), new Vector2(150, 112), Color.white); ic.sprite = p.icon; ic.type = Image.Type.Simple; ic.preserveAspect = true;
                Txt(b.transform, Bottom, new Vector2(0, 6), new Vector2(step - 14, 36), p.title, 26, Color.white, TextAnchor.MiddleCenter, true);
                cards.Add(b.GetComponent<Image>());
            }
            var orange = new Color(.95f, .5f, .08f); var blue = new Color(.12f, .42f, .85f); var grey = new Color(.3f, .35f, .45f);
            Btn(solo, Bottom, new Vector2(-440, 34), new Vector2(360, 80), "CHƠI VỚI BOT", orange, () => { if (!NetGame.I.Busy) mm.StartMatch(MatchManager.Selected); });
            Btn(solo, Bottom, new Vector2(-90, 34), new Vector2(300, 80), "TẠO PHÒNG", blue, () => NetGame.I.Create());
            codeInput = Field(solo, Bottom, new Vector2(205, 34), new Vector2(250, 80), "Mã 4 số", 40, 4, true);
            codeInput.onSubmit.AddListener(_ => NetGame.I.Join(codeInput.text));
            Btn(solo, Bottom, new Vector2(450, 34), new Vector2(220, 80), "VÀO", blue, () => NetGame.I.Join(codeInput.text));
            Txt(solo, new Vector2(0, 1), new Vector2(40, -34), new Vector2(120, 56), "Tên bạn", 24, Color.white, TextAnchor.MiddleLeft, true);
            var nameInput = Field(solo, new Vector2(0, 1), new Vector2(150, -34), new Vector2(300, 56), "Tên", 26, 14, false);
            nameInput.text = NetGame.PlayerName; nameInput.onEndEdit.AddListener(s => { NetGame.PlayerName = s; nameInput.text = NetGame.PlayerName; });

            lobby = Full("Lobby", menu);
            var box = Img(lobby, new Vector2(0, .5f), new Vector2(40, 75), new Vector2(480, 620), Panel).transform;
            Txt(box, Top, new Vector2(0, -12), new Vector2(440, 34), "Mã phòng", 24, Dim);
            lobbyCode = Txt(box, Top, new Vector2(0, -38), new Vector2(440, 96), "", 84, Gold, TextAnchor.MiddleCenter, true);
            for (int i = 0; i < 6; i++)
            {
                float y = -186 - i * 54 - (i > 2 ? 46 : 0); var team = i < 3 ? Team.Blue : Team.Red;
                if (i % 3 == 0) Txt(box, Top, new Vector2(0, y + 40), new Vector2(430, 32), i == 0 ? "Đội Xanh" : "Đội Đỏ", 24, GameConfig.TeamColor(team), TextAnchor.MiddleLeft, true);
                var row = seatRows[i] = Img(box, Top, new Vector2(0, y), new Vector2(440, 48), Color.clear);
                seatNames[i] = Txt(row.transform, new Vector2(0, .5f), new Vector2(12, 0), new Vector2(270, 44), "", 25, Color.white, TextAnchor.MiddleLeft);
                seatPlanes[i] = Txt(row.transform, new Vector2(1, .5f), new Vector2(-12, 0), new Vector2(170, 46), "", 18, Dim, TextAnchor.MiddleRight);
            }
            Txt(box, Bottom, new Vector2(0, 10), new Vector2(440, 60), "Gửi mã này cho bạn bè. Chỗ trống sẽ do bot bay.", 21, Dim);
            startBtn = Btn(lobby, Bottom, new Vector2(-330, 34), new Vector2(380, 80), "BẮT ĐẦU", orange, () => NetGame.I.StartMatch()).gameObject;
            readyBtn = Btn(lobby, Bottom, new Vector2(-330, 34), new Vector2(380, 80), "SẴN SÀNG", orange, () => { MouseLock.Fullscreen(); NetGame.I.SetReady(!NetGame.I.Ready); }).gameObject;
            Btn(lobby, Bottom, new Vector2(20, 34), new Vector2(260, 80), "Đổi đội", blue, () => NetGame.I.Swap());
            Btn(lobby, Bottom, new Vector2(320, 34), new Vector2(280, 80), "Rời phòng", grey, () => NetGame.I.Leave());
            statusBox = Img(menu, Bottom, new Vector2(0, 302), new Vector2(1000, 52), Panel).gameObject;
            dragHint = Txt(menu, Bottom, new Vector2(0, 310), new Vector2(760, 36), "Kéo chuột để xoay máy bay", 22, Color.white).gameObject;
            netStatus = Txt(statusBox.transform, Mid, Vector2.zero, new Vector2(980, 48), "", 28, Gold, TextAnchor.MiddleCenter, true);
            BuildModeTabs();
            seen = -1;
            JoinFromLink();
            Pick(MatchManager.Selected, false);
        }

        public void Pick(int i, bool spawn = true)
        {
            if (spawn) { mm.ShowPlane(i); NetGame.I.Pick(i); }
            for (int k = 0; k < cards.Count; k++) cards[k].color = k == i ? new Color(.45f, .36f, .95f, .95f) : Panel;
            var p = mm.config.planes[i]; bool racing = MatchManager.Mode != GameMode.Battle;
            title.text = p.title; role.text = p.role; desc.text = p.description;
            stats.text = $"Máu  <b>{p.maxHp}</b>        Tốc độ  <b>{p.speed}</b>\nLinh hoạt  <b>{p.turn}</b>        Tầm bắn  <b>{p.range}</b>\nSát thương  <b>{p.damage}</b>  mỗi {p.fireInterval:0.##}s";
            if (racing) { stats.text = RaceStats(p); skills.text = "Khi đua, súng và kỹ năng không chiến được tắt."; return; }
            skills.text = $"<color=#FFC740><b>[Q] {p.skill1.title}</b></color>  ({p.skill1.cooldown}s)\n{p.skill1.description}\n\n<color=#FFC740><b>[E] {p.skill2.title}</b></color>  ({p.skill2.cooldown}s)\n{p.skill2.description}";
        }

        /// Ô nhập chữ.
        InputField Field(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string hint, int fs, int limit, bool digits)
        {
            var bg = Img(parent, anchor, pos, size, new Color(.06f, .04f, .18f, .95f)); bg.raycastTarget = true;
            var inner = size - new Vector2(28, 8);
            var t = Txt(bg.transform, Mid, Vector2.zero, inner, "", fs, Color.white, digits ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft, true); t.supportRichText = false;
            var h = Txt(bg.transform, Mid, Vector2.zero, inner, hint, Mathf.Min(fs, 30), new Color(.7f, .78f, .88f, .6f), digits ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft);
            var f = bg.gameObject.AddComponent<InputField>(); f.textComponent = t; f.placeholder = h; f.characterLimit = limit; f.caretWidth = 3; f.customCaretColor = true; f.caretColor = Color.white;
            if (digits) f.contentType = InputField.ContentType.IntegerNumber;
            return f;
        }

        /// Link có đuôi ?phong=1234 thì vào thẳng phòng đó.
        static bool linkUsed;
        void JoinFromLink()
        {
            if (linkUsed) return; linkUsed = true;
            var m = System.Text.RegularExpressions.Regex.Match(Application.absoluteURL ?? "", @"[?&]phong=(\d{4})\b");
            if (m.Success) { codeInput.text = m.Groups[1].Value; NetGame.I.Join(codeInput.text); }
        }

        void Update()
        {
            var net = NetGame.I;
            if (!menu || !net || seen == net.Revision) return;
            seen = net.Revision; ShowMode();
            netStatus.text = net.Status; statusBox.SetActive(net.Status != ""); dragHint.SetActive(net.Status == "");
            solo.gameObject.SetActive(!net.Joined); lobby.gameObject.SetActive(net.Joined);
            var hint = dragHint.GetComponent<Text>(); hint.text = "Kéo chuột để xoay máy bay";
            if (!net.Joined) return;
            lobbyCode.text = net.Code;
            // Chủ phòng chỉ bấm được khi mọi khách đã sẵn sàng.
            startBtn.SetActive(NetGame.IsHost); readyBtn.SetActive(!NetGame.IsHost);
            Color orange = new(.95f, .5f, .08f), green = new(.13f, .6f, .3f), grey = new(.3f, .35f, .45f);
            void Look(GameObject b, bool on, Color c, string s) { b.GetComponent<Button>().interactable = on; b.GetComponent<Image>().color = c; b.GetComponentInChildren<Text>().text = s; }
            Look(startBtn, net.AllReady, net.AllReady ? orange : grey, net.AllReady ? "BẮT ĐẦU" : $"SẴN SÀNG {net.ReadyGuests}/{net.Guests}");
            Look(readyBtn, !net.InMatch, net.InMatch ? grey : net.Ready ? green : orange, net.Ready ? "ĐÃ SẴN SÀNG" : "SẴN SÀNG");
            hint.text = NetGame.IsHost ? net.AllReady ? net.Guests > 0 ? "Mọi người đã sẵn sàng, bấm BẮT ĐẦU" : "Gửi mã phòng cho bạn bè, hoặc bắt đầu với bot" : "Chờ mọi người bấm sẵn sàng..."
                : net.InMatch ? "Chờ chủ phòng quay lại phòng..." : net.Ready ? "Chờ chủ phòng bắt đầu..." : "Chọn máy bay xong thì bấm SẴN SÀNG";
            for (int i = 0; i < 6; i++)
            {
                var s = net.Room[i]; bool me = i == net.MySeat;
                seatRows[i].color = me ? new Color(.45f, .36f, .95f, .8f) : new Color(1, 1, 1, .06f);
                seatNames[i].text = s.Human ? s.name + (s.peer == 0 ? "  (chủ)" : "") : "Trống"; seatNames[i].color = s.Human ? Color.white : Dim;
                seatPlanes[i].text = !s.Human ? "bot" : mm.config.planes[s.plane].title + (s.peer == 0 ? "" : s.ready ? "\n<color=#59FF8C>Sẵn sàng</color>" : "\n<color=#FFC740>Chưa sẵn sàng</color>");
            }
        }

        // ---------------- HUD trong trận ----------------
        public void OnMatchStart()
        {
            mm = MatchManager.I;
            if (menu) Destroy(menu.gameObject);
            world = Full("World", canvas); game = Full("Game", canvas);
            hurt = Full("Hurt", game).gameObject.AddComponent<Image>(); hurt.raycastTarget = false; hurt.color = Color.clear;

            // Góc trái: chân dung máy bay, máu, năng lượng tăng tốc, kỹ năng
            var tl = new Vector2(0, 1);
            var hpPlate = SlantBar(game, tl, new Vector2(150, -44), new Vector2(430, 46), new Color(1, .42f, .55f), new Color(1, .82f, .28f)); hpFill = hpPlate;
            hpText = Txt(hpFill.transform.parent.parent, Mid, Vector2.zero, new Vector2(400, 40), "", 22, Color.white, TextAnchor.MiddleCenter, true);
            boostFill = SlantBar(game, tl, new Vector2(142, -94), new Vector2(300, 26), new Color(.25f, .85f, .85f), new Color(.45f, 1, .9f));
            var face = Plate(game, tl, new Vector2(34, -26), new Vector2(124, 116), new Color(.24f, .19f, .5f, 1), .12f);
            var ic = Img(face.transform, Mid, Vector2.zero, new Vector2(130, 98), Color.white); ic.sprite = mm.Player.data.icon; ic.type = Image.Type.Simple; ic.preserveAspect = true;
            for (int i = 0; i < 2; i++)
            {
                var b = Img(game, tl, new Vector2(40 + i * 200, -156), new Vector2(190, 48), new Color(.36f, .29f, .8f, .95f)).transform;
                skillKey[i] = Txt(b, new Vector2(0, .5f), new Vector2(6, 0), new Vector2(40, 44), i == 0 ? "Q" : "E", 28, Gold, TextAnchor.MiddleCenter, true);
                Txt(b, new Vector2(1, .5f), new Vector2(-8, 0), new Vector2(136, 44), mm.Player.Skill(i).title, 20, Color.white, TextAnchor.MiddleLeft, true);
                skillFill[i] = Img(b, Vector2.zero, Vector2.zero, Vector2.zero, new Color(.05f, .03f, .14f, .8f));
                skillFill[i].rectTransform.anchorMax = Vector2.one; skillFill[i].rectTransform.sizeDelta = Vector2.zero;
                skillFill[i].sprite = null; skillFill[i].type = Image.Type.Simple;
                skillCd[i] = Txt(b, new Vector2(0, .5f), new Vector2(6, 0), new Vector2(40, 44), "", 26, Color.white, TextAnchor.MiddleCenter, true);
            }

            // Giữa: máu hai căn cứ và đồng hồ
            blueFill = SlantBar(game, Top, new Vector2(-205, -26), new Vector2(270, 26), new Color(.2f, .5f, 1), new Color(.4f, .8f, 1));
            redFill = SlantBar(game, Top, new Vector2(205, -26), new Vector2(270, 26), new Color(1, .5f, .3f), new Color(1, .25f, .25f));
            Txt(game, Top, new Vector2(-205, -56), new Vector2(270, 26), mm.Player.team == Team.Blue ? "Căn cứ ta" : "Căn cứ địch", 18, Color.white); Txt(game, Top, new Vector2(205, -56), new Vector2(270, 26), mm.Player.team == Team.Red ? "Căn cứ ta" : "Căn cứ địch", 18, Color.white);
            timer = Txt(Plate(game, Top, new Vector2(0, -16), new Vector2(124, 50), Panel, 0).transform, Mid, Vector2.zero, new Vector2(120, 46), "", 32, Color.white, TextAnchor.MiddleCenter, true);

            // Góc phải: tỉ số hạ gục
            var score = Plate(game, Vector2.one, new Vector2(-34, -26), new Vector2(250, 92), new Color(.24f, .19f, .5f, 1), .12f).transform;
            blueKills = Txt(score, Mid, new Vector2(-62, 0), new Vector2(110, 86), "0", 62, new Color(.55f, .85f, 1), TextAnchor.MiddleCenter, true);
            redKills = Txt(score, Mid, new Vector2(62, 0), new Vector2(110, 86), "0", 62, new Color(1, .55f, .45f), TextAnchor.MiddleCenter, true);
            Txt(score, Mid, new Vector2(0, 2), new Vector2(40, 86), ":", 54, Color.white, TextAnchor.MiddleCenter, true);

            status = Txt(game, Bottom, new Vector2(0, 60), new Vector2(700, 40), "", 28, Gold, TextAnchor.MiddleCenter, true);
            respawn = Txt(game, Mid, new Vector2(0, 90), new Vector2(900, 120), "", 48, Color.white, TextAnchor.MiddleCenter, true);
            BuildLockHint();
            BuildAim();

            foreach (var p in PlaneController.Planes) if (!p.IsPlayer) AddBar(p, 74, p.DisplayName);
            foreach (var c in new[] { mm.redBase, mm.blueBase })
            {
                var root = Rect("Beacon", world, Mid, Vector2.zero, new Vector2(40, 40)); var col = GameConfig.TeamColor(c.team);
                var a = Img(root, Mid, Vector2.zero, new Vector2(20, 20), col); a.sprite = null; a.type = Image.Type.Simple; a.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
                beacons.Add((root, a.rectTransform, Txt(root, Mid, new Vector2(0, 26), new Vector2(220, 26), "", 18, Color.white, TextAnchor.MiddleCenter, true), c));
            }
            BuildMap();

            BuildPause();
            lastHp = mm.Player.Hp;
            Feed("Phá căn cứ địch ở cuối hẻm núi!", Gold);
        }

        void AddBar(Damageable d, float w, string label)
        {
            var root = Rect("Bar", world, Mid, Vector2.zero, new Vector2(w, 9));
            var col = d == mm.Player ? new Color(.35f, .95f, .4f) : GameConfig.TeamColor(d.team);
            var b = new Bar { root = root, target = d, fill = MakeBar(root, Mid, Vector2.zero, new Vector2(w, 9), col) };
            b.label = Txt(root, Mid, new Vector2(0, 17), new Vector2(200, 24), label, 17, Color.white);
            bars.Add(b);
        }

        void BuildAim()
        {
            RectTransform Line(Transform parent, Vector2 pos, Vector2 size, float rot = 0, Vector2? anchor = null)
            {
                var i = Img(parent, anchor ?? Mid, pos, size, Lime); i.sprite = null; i.type = Image.Type.Simple; i.rectTransform.pivot = Mid; i.rectTransform.localRotation = Quaternion.Euler(0, 0, rot);
                return i.rectTransform;
            }
            // Khung khóa mục tiêu: hình chữ nhật xanh với bốn râu ở góc
            bracket = Rect("Lock", world, Mid, Vector2.zero, new Vector2(90, 70));
            foreach (float y in new[] { 0f, 1 }) { var l = Line(bracket, Vector2.zero, new Vector2(0, 4)); l.anchorMin = new Vector2(0, y); l.anchorMax = new Vector2(1, y); l.sizeDelta = new Vector2(4, 4); }
            foreach (float x in new[] { 0f, 1 }) { var l = Line(bracket, Vector2.zero, new Vector2(4, 0)); l.anchorMin = new Vector2(x, 0); l.anchorMax = new Vector2(x, 1); l.sizeDelta = new Vector2(4, 4); }
            foreach (var (x, y) in new[] { (0, 0), (0, 1), (1, 0), (1, 1) }) Line(bracket, new Vector2(x * 2 - 1, y * 2 - 1) * 12, new Vector2(18, 4), x == y ? 45 : -45, new Vector2(x, y));
            lockText = Txt(bracket, Bottom, new Vector2(0, -36), new Vector2(200, 26), "", 18, Lime, TextAnchor.MiddleCenter, true);
            var ld = Img(world, Mid, Vector2.zero, Vector2.one * 20, Lime); ld.sprite = ringSprite; ld.type = Image.Type.Simple; leadDot = ld.rectTransform;
            var nd = Img(world, Mid, Vector2.zero, Vector2.one * 26, new Color(1, 1, 1, .5f)); nd.sprite = ringSprite; nd.type = Image.Type.Simple; noseDot = nd.rectTransform;
            reticle = Rect("Reticle", game, Mid, Vector2.zero, Vector2.one * 52);
            var ri = Img(reticle, Mid, Vector2.zero, Vector2.one * 52, Color.white); ri.sprite = ringSprite; ri.type = Image.Type.Simple;
            Img(reticle, Mid, Vector2.zero, Vector2.one * 7, Color.white, true);
            foreach (var (x, y) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) { var l = Line(reticle, new Vector2(x, y) * 32, new Vector2(12, 4), y != 0 ? 90 : 0); l.GetComponent<Image>().color = Color.white; }
        }

        void UpdateAim(PlaneController p, bool playing)
        {
            bool on = playing && p.Alive;
            reticle.gameObject.SetActive(on); noseDot.gameObject.SetActive(on);
            reticle.anchoredPosition = Vector2.Scale(PlayerInput.Reticle / new Vector2(Screen.width, Screen.height) - Vector2.one * .5f, canvas.rect.size);
            Place(noseDot, p.Pos + p.Forward * 160);
            var t = p.lockTarget; bool locked = on && t && t.Alive;
            bracket.gameObject.SetActive(locked);
            leadDot.gameObject.SetActive(locked && t is PlaneController);
            if (!locked) { lockSize = 0; return; }
            float dist = Vector3.Distance(t.Pos, Camera.main.transform.position);
            float px = canvas.rect.height * t.radius * 1.7f / (dist * Mathf.Tan(Camera.main.fieldOfView * .5f * Mathf.Deg2Rad));
            lockSize = lockSize == 0 ? 260 : Mathf.Lerp(lockSize, Mathf.Clamp(px, 54, 300), 1 - Mathf.Exp(-12 * Time.deltaTime));
            Place(bracket, t.Pos); bracket.sizeDelta = new Vector2(lockSize * 1.25f, lockSize);
            Place(leadDot, PlayerInput.Lead(p, t));
            lockText.text = $"{Mathf.RoundToInt(Vector3.Distance(t.Pos, p.Pos))} m";
        }

        void UpdateBeacons(PlaneController p)
        {
            var half = canvas.rect.size * .5f - new Vector2(90, 90);
            foreach (var (root, arrow, text, core) in beacons)
            {
                var v = Camera.main.transform.InverseTransformPoint(core.Pos + Vector3.up * 34);
                float h = Mathf.Tan(Camera.main.fieldOfView * .5f * Mathf.Deg2Rad);
                var s = new Vector2(v.x, v.y) / (Mathf.Max(1, Mathf.Abs(v.z)) * h) * canvas.rect.height * .5f;
                if (v.z < 0) s = new Vector2(Mathf.Sign(v.x) * half.x, Mathf.Clamp(s.y, -half.y * .5f, half.y * .5f)); // ở sau lưng: ghim vào mép
                root.anchoredPosition = new Vector2(Mathf.Clamp(s.x, -half.x, half.x), Mathf.Clamp(s.y, -half.y + 60, half.y - 130));
                text.text = $"{(core.team == p.team ? "Nhà" : "Căn cứ địch")}  {Mathf.RoundToInt(Vector3.Distance(core.Pos, p.Pos))} m";
            }
        }

        void BuildMap()
        {
            const float s = MapScale;
            map = Img(game, new Vector2(1, 0), new Vector2(-22, 22), new Vector2(ArenaGrid.W * s + 16, ArenaGrid.H * s + 16), Panel).rectTransform;
            var t = new Texture2D(ArenaGrid.W, ArenaGrid.H) { filterMode = FilterMode.Point };
            for (int i = 0; i < ArenaGrid.W * ArenaGrid.H; i++)
                t.SetPixel(i % ArenaGrid.W, i / ArenaGrid.W, ArenaGrid.I.blocked[i] ? new Color(.62f, .5f, .85f, .85f) : CloudZone.Contains(ArenaGrid.Center(i)) ? new Color(1, 1, 1, .25f) : Color.clear);
            t.Apply();
            var raw = Rect("Map", map, Mid, Vector2.zero, new Vector2(ArenaGrid.W * s, ArenaGrid.H * s)).gameObject.AddComponent<RawImage>();
            raw.texture = t; raw.raycastTarget = false;
            foreach (var d in new Damageable[] { mm.blueBase, mm.redBase }.Concat(PlaneController.Planes))
                dots.Add((Img(raw.transform, Mid, Vector2.zero, Vector2.one * (d is BaseCore ? 22 : 12), d == mm.Player ? new Color(.4f, 1, .45f) : GameConfig.TeamColor(d.team), true), d));
        }

        public void Popup(Vector3 pos, string s, Color c)
        {
            if (!world) return;
            pops.Add(new Pop { text = Txt(world, Mid, Vector2.zero, new Vector2(160, 40), s, 26, c, TextAnchor.MiddleCenter, true), pos = pos + Random.insideUnitSphere * 3 + Vector3.up * 3 });
        }

        public void Feed(string s, Color c)
        {
            if (!game) return;
            feed.Add((Txt(game, new Vector2(1, 1), Vector2.zero, new Vector2(520, 34), s, 24, c, TextAnchor.MiddleRight, true), Time.unscaledTime + 5));
        }

        bool Place(RectTransform r, Vector3 worldPos)
        {
            var v = Camera.main.WorldToViewportPoint(worldPos);
            r.anchoredPosition = Vector2.Scale(new Vector2(v.x - .5f, v.y - .5f), canvas.rect.size);
            return v.z > 0;
        }

        void LateUpdate()
        {
            if (!game || !game.gameObject.activeSelf) return;
            if (race) { RaceFrame(); return; }
            var p = mm.Player;
            foreach (var b in bars)
            {
                var pl = b.target as PlaneController;
                bool on = pl ? pl.Shown : b.target.Alive;
                on = on && Vector3.Distance(b.target.Pos, Camera.main.transform.position) < 330 && Place(b.root, b.target.Pos + Vector3.up * 5.5f);
                b.root.gameObject.SetActive(on);
                if (!on) continue;
                SetBar(b.fill, b.target.Hp / b.target.maxHp);
            }
            for (int i = pops.Count - 1; i >= 0; i--)
            {
                var o = pops[i]; o.t += Time.deltaTime * 1.5f;
                if (o.t >= 1) { Destroy(o.text.gameObject); pops.RemoveAt(i); continue; }
                o.text.enabled = Place(o.text.rectTransform, o.pos + Vector3.up * o.t * 6);
                var c = o.text.color; c.a = 1 - o.t * o.t; o.text.color = c;
            }
            FeedFrame(-136);

            SetBar(blueFill, mm.blueBase.Hp / mm.blueBase.maxHp); SetBar(redFill, mm.redBase.Hp / mm.redBase.maxHp);
            int sec = Mathf.CeilToInt(mm.TimeLeft); timer.text = $"{sec / 60}:{sec % 60:00}";
            blueKills.text = mm.kills[0].ToString(); redKills.text = mm.kills[1].ToString();
            float hp = p.Hp / p.maxHp; SetBar(hpFill, hp);
            hpFill.color = hp > .28f || Time.unscaledTime % .4f < .2f ? Color.white : new Color(1, .3f, .3f);
            SetBar(boostFill, p.Energy);
            hpText.text = $"{Mathf.CeilToInt(p.Hp)} / {p.maxHp}";
            for (int i = 0; i < 2; i++)
            {
                float cd = p.CooldownLeft(i); skillFill[i].rectTransform.anchorMin = new Vector2(1 - cd / p.Skill(i).cooldown, 0);
                skillKey[i].enabled = cd <= 0;
                skillCd[i].text = cd > 0 ? Mathf.CeilToInt(cd).ToString() : "";
            }
            bool playing = mm.State == MatchState.Playing;
            UpdateAim(p, playing); UpdateBeacons(p);
            lockHint.SetActive(MouseLock.Supported && playing && !mm.MenuOpen && !MouseLock.Locked);
            status.text = !p.Alive || !playing ? "" : p.Slowed ? "BỊ LÀM CHẬM" : p.Cloaked ? "ĐANG TÀNG HÌNH" : p.InCloud ? "ẨN TRONG MÂY" : p.Shielded ? "KHIÊN" : "";
            respawn.text = p.Alive || !playing ? "" : $"Bị bắn hạ\n<size=32>Hồi sinh sau {Mathf.CeilToInt(Mathf.Max(0, p.RespawnAt - Time.time))}</size>";
            if (p.Hp < lastHp - 1) hurtA = Mathf.Min(.28f, hurtA + .1f);
            lastHp = p.Hp; hurtA = Mathf.MoveTowards(hurtA, 0, Time.deltaTime * .5f); hurt.color = new Color(1, .1f, .05f, hurtA);
            foreach (var (img, d) in dots)
            {
                img.enabled = d.Alive && (d is not PlaneController q || q.VisibleTo(p.team));
                img.rectTransform.anchoredPosition = new Vector2(d.Pos.x, d.Pos.z) * (MapScale / ArenaGrid.Cell);
            }
            pause.gameObject.SetActive(mm.State == MatchState.Paused || mm.MenuOpen);
        }

        public void OnMatchEnd(bool win)
        {
            game.gameObject.SetActive(false); world.gameObject.SetActive(false);
            end = Full("End", canvas); end.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .55f);
            Txt(end, Mid, new Vector2(0, 360), new Vector2(1000, 120), win ? "CHIẾN THẮNG" : "THẤT BẠI", 96, win ? Gold : new Color(1, .4f, .35f), TextAnchor.MiddleCenter, true);
            Txt(end, Mid, new Vector2(0, 280), new Vector2(1000, 40), mm.EndReason, 28, Color.white);
            var t = Img(end, Mid, new Vector2(0, 40), new Vector2(980, 400), Panel).transform;
            string[] heads = { "Phi công", "Máy bay", "Hạ", "Rơi", "Sát thương" }; float[] xs = { 40, 300, 540, 650, 760 };
            void Cell(int c, float y, string s, Color col) => Txt(t, new Vector2(0, 1), new Vector2(xs[c], y), new Vector2(250, 40), s, 26, col, TextAnchor.MiddleLeft, col == Dim);
            for (int c = 0; c < 5; c++) Cell(c, -14, heads[c], Dim);
            int row = 0;
            foreach (var p in PlaneController.Planes.OrderBy(q => q.team).ThenByDescending(q => q.DamageDealt))
            {
                float y = -66 - row++ * 52; var col = p.IsPlayer ? Gold : GameConfig.TeamColor(p.team);
                Cell(0, y, p.DisplayName, col); Cell(1, y, p.data.title, col); Cell(2, y, p.Kills.ToString(), col); Cell(3, y, p.Deaths.ToString(), col); Cell(4, y, Mathf.RoundToInt(p.DamageDealt).ToString("N0"), col);
            }
            EndButtons();
        }

        void BuildLockHint()
        {
            var lh = Img(game, Mid, new Vector2(0, -190), new Vector2(520, 52), Panel);
            Txt(lh.transform, Mid, Vector2.zero, new Vector2(510, 48), "Bấm chuột để tiếp tục chơi", 26, Gold, TextAnchor.MiddleCenter, true);
            lockHint = lh.gameObject; lockHint.SetActive(false);
        }

        void BuildPause()
        {
            pause = Full("Pause", canvas); pause.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .6f);
            Txt(pause, Mid, new Vector2(0, 150), new Vector2(600, 90), NetGame.Online ? "PHÒNG " + NetGame.I.Code : "TẠM DỪNG", 64, Color.white, TextAnchor.MiddleCenter, true);
            Btn(pause, Mid, new Vector2(0, 30), new Vector2(360, 76), "Tiếp tục", new Color(.12f, .42f, .85f), () => mm.TogglePause());
            if (NetGame.Online) Txt(pause, Mid, new Vector2(0, 90), new Vector2(900, 36), NetGame.IsHost ? "Trận vẫn đang chạy. Bạn là chủ phòng, rời đi thì cả phòng kết thúc." : "Trận vẫn đang chạy.", 24, Color.white);
            Btn(pause, Mid, new Vector2(0, -65), new Vector2(360, 76), NetGame.Online ? "Rời phòng" : "Về màn chọn", new Color(.3f, .35f, .45f), () => { if (NetGame.Online) NetGame.I.Leave(); else mm.Restart(false); });
            pause.gameObject.SetActive(false);
        }

        void FeedFrame(float top)
        {
            for (int i = feed.Count - 1; i >= 0; i--) if (Time.unscaledTime > feed[i].until || feed.Count > 6 && i == 0) { Destroy(feed[i].text.gameObject); feed.RemoveAt(i); }
            for (int i = 0; i < feed.Count; i++) feed[i].text.rectTransform.anchoredPosition = new Vector2(-34, top - i * 34);
        }

        void EndButtons()
        {
            if (NetGame.Online)
            {
                Btn(end, Mid, new Vector2(-200, -230), new Vector2(360, 80), "Về phòng", new Color(.95f, .5f, .08f), () => { if (NetGame.Online) NetGame.I.BackToRoom(); else mm.Restart(false); });
                Btn(end, Mid, new Vector2(200, -230), new Vector2(360, 80), "Rời phòng", new Color(.3f, .35f, .45f), () => NetGame.I.Leave());
                return;
            }
            Btn(end, Mid, new Vector2(-200, -230), new Vector2(360, 80), "Chơi lại", new Color(.95f, .5f, .08f), () => mm.Restart(true));
            Btn(end, Mid, new Vector2(200, -230), new Vector2(360, 80), "Đổi máy bay", new Color(.12f, .42f, .85f), () => mm.Restart(false));
        }
    }
}
