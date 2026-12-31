using InputField = TMPro.TMP_InputField;
using Text = TMPro.TextMeshProUGUI;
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
        static readonly Color Panel = FlightUI.Surface, Glass = new Color32(12,27,44,236), Edge = FlightUI.Line,
            Lime = FlightUI.Success, Gold = FlightUI.Primary, Dim = FlightUI.Muted;
        static readonly Vector2 Mid = new(.5f, .5f), Top = new(.5f, 1), Bottom = new(.5f, 0);

        class Bar { public RectTransform root; public Image fill; public Text label; public Damageable target; }
        class Pop { public Text text; public Vector3 pos; public float t; }
        class StatRow { public GameObject root; public Text label, value; public Image fill; public Slant grad; }
        class SkillCard { public Text title, cd, desc, key; }

        MatchManager mm;
        Sprite round, disc, ringSprite;
        RectTransform canvas, menu, game, world, end, pause, map;
        readonly List<Bar> bars = new();
        readonly List<Pop> pops = new();
        readonly List<(Text text, float until)> feed = new();
        readonly List<(Image img, Damageable d)> dots = new();
        readonly List<GameObject> lockedLabels=new();
        readonly List<Image> cards = new(), cardBorders = new(), cardDots = new();
        readonly List<RectTransform> cardRects = new();
        readonly List<Image> filterBgs = new();
        readonly StatRow[] statRows = new StatRow[5];
        readonly SkillCard[] skillCards = new SkillCard[4];
        Image blueFill, redFill, hpFill, boostFill, hurt;
        Text timer, blueKills, redKills, hpText, respawn, status, title, role, desc;
        float hurtA, lastHp, lockSize;
        RectTransform reticle, noseDot, bracket, leadDot;
        Text lockText;
        GameObject startBtn, readyBtn, statusBox, lockHint;
        Text lobbyCode, netStatus, lobbyHint, lobbyJetTitle, lobbyJetRole, muteBtnTxt;
        readonly Image[] seatRows = new Image[10];
        readonly Text[] teamLabels = new Text[2]; GameObject swapBtn;
        readonly Text[] seatNames = new Text[10], seatPlanes = new Text[10];
        int seen = -1, filterRole;
        bool wasJoined, muted;
        readonly List<(RectTransform root, RectTransform arrow, Text text, BaseCore core)> beacons = new();
        float MapScale => mm && mm.OpenSky ? 4.2f : 6.6f;

        void Awake()
        {
            I = this;
            FlightGraphics.Init();
            regular=Resources.Load<TMPro.TMP_FontAsset>("BeVietnamPro-Medium");
            heavy=Resources.Load<TMPro.TMP_FontAsset>("BeVietnamPro-Bold");
            regularShadow=Contrast(regular);
            heavyShadow=Contrast(heavy);
            round = MakeSprite(32, 10); disc = MakeSprite(64, 32); ringSprite = MakeRing(64, 27, 31);
            var c = gameObject.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.pixelPerfect=true;
            var s = gameObject.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.matchWidthOrHeight = .5f;
            gameObject.AddComponent<GraphicRaycaster>();
            canvas = (RectTransform)transform;
            Full("Slipstream",canvas).gameObject.AddComponent<FlightOverlay>().raycastTarget=false;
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
            var bg = Plate(parent, anchor, pos, size, FlightUI.Night);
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

        TMPro.TMP_FontAsset regular,heavy;
        Material regularShadow,heavyShadow;
        static Material Contrast(TMPro.TMP_FontAsset face)
        {
            var mat=new Material(face.material);
            mat.EnableKeyword("UNDERLAY_ON");
            mat.SetColor("_UnderlayColor",new Color(0,0,0,.65f));
            mat.SetFloat("_UnderlayOffsetY",-.65f);
            mat.SetFloat("_UnderlaySoftness",.15f);
            return mat;
        }
        void OnDestroy()
        {
            Destroy(regularShadow);
            Destroy(heavyShadow);
        }

        Text Txt(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string s, int fs, Color c, TextAnchor al = TextAnchor.MiddleCenter, bool bold = false)
        {
            var t=Rect("Text",parent,anchor,pos,size).gameObject.AddComponent<Text>();
            t.font=bold?heavy:regular;
            t.fontSharedMaterial=bold?heavyShadow:regularShadow;
            t.color=c;
            t.raycastTarget=false;
            t.extraPadding=true;
            t.alignment=al switch {
                TextAnchor.UpperLeft=>TMPro.TextAlignmentOptions.TopLeft,
                TextAnchor.UpperCenter=>TMPro.TextAlignmentOptions.Top,
                TextAnchor.UpperRight=>TMPro.TextAlignmentOptions.TopRight,
                TextAnchor.MiddleLeft=>TMPro.TextAlignmentOptions.Left,
                TextAnchor.MiddleRight=>TMPro.TextAlignmentOptions.Right,
                TextAnchor.LowerLeft=>TMPro.TextAlignmentOptions.BottomLeft,
                TextAnchor.LowerCenter=>TMPro.TextAlignmentOptions.Bottom,
                TextAnchor.LowerRight=>TMPro.TextAlignmentOptions.BottomRight,
                _=>TMPro.TextAlignmentOptions.Center
            };
            bool multi=size.y>=fs*2.2f || (s!=null && s.Contains("\n"));
            t.textWrappingMode=multi?TMPro.TextWrappingModes.Normal:TMPro.TextWrappingModes.NoWrap;
            if(multi)t.lineSpacing=-7;
            t.text=s;
            t.fontSize=fs;
            if(size.y>0) FitLabel(t,Mathf.RoundToInt(.68f*fs),fs);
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
            return ActionButton(parent,anchor,pos,size,s,c,act,FlightUI.Action);
        }

        void BuildHangar()
        {
            var tl = Vector2.up; var tr = Vector2.one;
            Txt(hangarScreen,tl,new Vector2(64,-150),new Vector2(292,52),"VAI TRÒ",28,FlightUI.Cyan,TextAnchor.MiddleLeft,true);
            var spec=Sheet(hangarScreen,tr,new Vector2(-52,-116),new Vector2(558,730)).transform;
            title = Txt(spec, tl, new Vector2(28, -22), new Vector2(310, 48), "", 36, Color.white, TextAnchor.MiddleLeft, true);
            FitLabel(title,21,36);
            rolePill = Img(spec, tr, new Vector2(-24, -28), new Vector2(180, 32), new Color(1, .76f, .25f, .18f));
            role = Txt(rolePill.transform, Mid, Vector2.zero, new Vector2(170, 30), "", 17, Gold, TextAnchor.MiddleCenter, true);
            desc = Txt(spec, tl, new Vector2(28, -76), new Vector2(502, 68), "", 19, Dim, TextAnchor.UpperLeft);

            FitLabel(desc,16,19);
            Txt(spec, tl, new Vector2(28, -148), new Vector2(240, 22), "CHỈ SỐ", 18, Dim, TextAnchor.MiddleLeft, true);
            for (int r = 0; r < 5; r++)
            {
                var row = Rect("Stat_" + r, spec, tl, new Vector2(28, -178 - r * 38), new Vector2(502, 30));
                var lb = Txt(row, new Vector2(0, .5f), Vector2.zero, new Vector2(108, 28), "", 19, Color.white, TextAnchor.MiddleLeft);
                var track = Img(row, new Vector2(0, .5f), new Vector2(114, 0), new Vector2(282, 10), new Color(1, 1, 1, .12f));
                var fill = Img(track.transform, Vector2.zero, Vector2.zero, Vector2.zero, Color.white);
                fill.sprite = null; fill.type = Image.Type.Simple; fill.rectTransform.anchorMax = Vector2.one;
                var grad = fill.gameObject.AddComponent<Slant>(); grad.skew = 0;
                var val = Txt(row, new Vector2(1, .5f), Vector2.zero, new Vector2(88, 28), "", 18, Color.white, TextAnchor.MiddleRight, true);
                statRows[r] = new StatRow { root = row.gameObject, label = lb, value = val, fill = fill, grad = grad };
            }

            var div = Img(spec, tl, new Vector2(28, -378), new Vector2(502, 1), new Color(.6f, .57f, 1f, .35f)); div.sprite = null; div.type = Image.Type.Simple;
            Txt(spec, tl, new Vector2(28, -392), new Vector2(240, 22), "KỸ NĂNG", 18, Dim, TextAnchor.MiddleLeft, true);
            for (int s = 0; s < 4; s++)
            {
                var card = Img(spec, tl, new Vector2(28, -416 - s * 54), new Vector2(502, 51), new Color(1, 1, 1, .05f));
                var keyBg = Img(card.transform, tl, new Vector2(8, -4), new Vector2(60, 42), s == 0 ? new Color(1, .76f, .25f, .22f) : new Color(.22f, .74f, .97f, .22f));
                var keyLabel=Txt(keyBg.transform, Mid, Vector2.zero, new Vector2(59, 44), s == 3 ? (MatchManager.Mode==GameMode.Battle?"Space":"V") : bindings[s], s==3?17:22, s == 0 ? Gold : new Color(.4f, .91f, .98f), TextAnchor.MiddleCenter, true);
                var st = Txt(card.transform, tl, new Vector2(78, -1), new Vector2(342, 25), "", 20, Color.white, TextAnchor.MiddleLeft, true);
                var cdBg = Img(card.transform, tr, new Vector2(-10, -1), new Vector2(58, 24), new Color(1, 1, 1, .1f));
                var cd = Txt(cdBg.transform, Mid, Vector2.zero, new Vector2(54, 24), "", 17, Dim, TextAnchor.MiddleCenter, true);
                var sd = Txt(card.transform, tl, new Vector2(78, -25), new Vector2(415, 25), "", 18, new Color(.79f,.86f,.95f), TextAnchor.MiddleLeft);
                skillCards[s] = new SkillCard { key = keyLabel, title = st, cd = cd, desc = sd };
            }

            confirm = BtnSmall(spec, Bottom, new Vector2(0, 22), new Vector2(502, 66), "", Gold, ConfirmAircraft, 25);
            confirmLabel = confirm.GetComponentInChildren<Text>();
            var drag = Img(hangarScreen, Bottom, new Vector2(-100, 246), new Vector2(336, 44), Glass);
            Txt(drag.transform, Mid, Vector2.zero, new Vector2(328, 40), "Kéo chuột để xoay phi cơ", 19, Color.white);

            int count=mm.config.planes.Length;
            const float step=FleetStep;
            var strip=Img(hangarScreen,Bottom,Vector2.zero,new Vector2(1920,218),Glass);
            Flat(Img(strip.transform,Top,Vector2.zero,new Vector2(1920,3),Edge));
            for(int dir=-1;dir<=1;dir+=2)
            {
                int delta=dir;
                var arrow=WBox(strip.transform,dir*893,0,76,142,Slate);
                WArrow(arrow.transform,0,0,dir,FlightUI.Cyan,29);
                var button=Wire(arrow,dir<0?"Previous aircraft":"Next aircraft",()=>LayoutFleet(fleetPage+delta));
                if(dir<0)fleetPrev=button;else fleetNext=button;
            }
            fleetCount=WText(strip.transform,892,-88,96,"",18,Dim);
            for (int i = 0; i < count; i++)
            {
                int k = i; var p = mm.config.planes[i];
                var border = Img(hangarScreen, Bottom, new Vector2((i - (count - 1) / 2f) * step, 24), new Vector2(step - 12, 176), Edge);
                border.raycastTarget = true;
                var select = FlightUI.Connect(border); select.targetGraphic = border;
                select.onClick.AddListener(() => { Sfx.PlayUI("Select"); ChooseCard(k); });
                var inner = Img(border.transform, Mid, Vector2.zero, new Vector2(step - 18, 170), Panel);
                border.sprite=inner.sprite=FlightUI.Trim;
                var ic = Img(inner.transform, Top, new Vector2(0, -10), new Vector2(step - 30, 117), Color.white);
                ic.sprite = p.icon; ic.type = Image.Type.Simple; ic.preserveAspect = true;
                var name=Txt(inner.transform,Bottom,new Vector2(0,8),new Vector2(step-28,38),p.title,24,Color.white,TextAnchor.MiddleCenter,true);
                FitLabel(name,17,24);
                var dot=Img(inner.transform,tr,new Vector2(-10,-10),Vector2.one*29,FlightUI.Cyan);
                CheckMark(dot);
                var locked=Img(inner.transform,Mid,new Vector2(0,13),new Vector2(step-18,31),new Color(.05f,.04f,.12f,.92f));
                Txt(locked.transform,Mid,Vector2.zero,new Vector2(step-20,29),"CHƯA MỞ",18,Gold,TextAnchor.MiddleCenter,true);
                lockedLabels.Add(locked.gameObject);
                cards.Add(inner); cardBorders.Add(border); cardDots.Add(dot); cardRects.Add(border.rectTransform);
            }

        }

        RectTransform roomPanel;
        void ArrangeSeats(bool racing)
        {
            int count=NetGame.I.Room.Length;
            float dy=count>6 ? 46 : 68;
            roomPanel.sizeDelta=new Vector2(520,Mathf.Max(460,250+count*dy+(racing?0:48)));
            teamLabels[1].rectTransform.anchoredPosition=new Vector2(0,-228-count/2*dy);
            for(int i=0;i<seatRows.Length;i++)
            {
                var row=seatRows[i];
                row.gameObject.SetActive(i<count);
                row.rectTransform.anchoredPosition=new Vector2(0,-222-i*dy-(i>=count/2 && !racing?48:0));
                row.rectTransform.sizeDelta=new Vector2(468,dy-6);
            }
        }

        void BuildLobby()
        {
            var tl = Vector2.up; var br = Vector2.right;
            var primary = Gold;
            var blue = FlightUI.Selected;
            var grey = Slate;
            roomPanel=Sheet(lobbyScreen,tl,new Vector2(48,-132),new Vector2(520,804)).rectTransform;
            var roomBox=roomPanel;
            Flat(Img(lobbyScreen,Bottom,Vector2.zero,new Vector2(1920,138),Glass));
            Flat(Img(lobbyScreen,Bottom,new Vector2(0,136),new Vector2(1920,2),Edge));
            Txt(roomBox, Top, new Vector2(0, -18), new Vector2(440, 28), "MÃ PHÒNG", FlightUI.Label, Dim, TextAnchor.MiddleCenter, true);
            lobbyCode = Txt(roomBox, Top, new Vector2(0, -44), new Vector2(440, 92), "", 82, Gold, TextAnchor.MiddleCenter, true);
            lobbyModeText = Txt(roomBox, Top, new Vector2(0, -138), new Vector2(480, 28), "", 18, new Color(.65f, .88f, 1f), TextAnchor.MiddleCenter, true);
            for (int i = 0; i < seatRows.Length; i++)
            {
                float y = -222 - i * 56 - (i > 2 ? 48 : 0); var team = i < 3 ? Team.Blue : Team.Red;
                if (i == 0 || i == 3) teamLabels[i / 3] = Txt(roomBox, Top, new Vector2(0, y + 40), new Vector2(468, 28), i == 0 ? "Đội Xanh" : "Đội Đỏ", 20, GameConfig.TeamColor(team), TextAnchor.MiddleLeft, true);
                var row = seatRows[i] = Img(roomBox, Top, new Vector2(0, y), new Vector2(468, 48), Color.clear);
                seatNames[i] = Txt(row.transform, new Vector2(0, .5f), new Vector2(14, 0), new Vector2(251, 44), "", 22, Color.white, TextAnchor.MiddleLeft);
                seatNames[i].richText=false;
                FitLabel(seatNames[i],15,22);
                seatPlanes[i] = Txt(row.transform, new Vector2(1, .5f), new Vector2(-14, 0), new Vector2(185, 44), "", 19, Dim, TextAnchor.MiddleRight);
                FitLabel(seatPlanes[i],14,19);
            }

            var lobbyPlaneCard = Img(lobbyScreen, br, new Vector2(-48, 163), new Vector2(400, 96), Glass).transform;
            roomPlaneCard=lobbyPlaneCard.gameObject;
            Txt(lobbyPlaneCard, tl, new Vector2(22, -16), new Vector2(200, 20), "PHI CƠ CỦA BẠN", 12, Dim, TextAnchor.MiddleLeft, true);
            lobbyJetTitle = Txt(lobbyPlaneCard, tl, new Vector2(22, -36), new Vector2(220, 30), "", 26, Color.white, TextAnchor.MiddleLeft, true);
            lobbyJetRole = Txt(lobbyPlaneCard, tl, new Vector2(22, -68), new Vector2(220, 22), "", 15, Gold, TextAnchor.MiddleLeft);
            BtnSmall(lobbyPlaneCard, new Vector2(1, .5f), new Vector2(-16, 0), new Vector2(138, 48), "Đổi phi cơ", Slate, ChangeAircraft, 18);

            lobbyHint = Txt(lobbyScreen, Vector2.zero, new Vector2(54, 29), new Vector2(890, 80), "", 24, Color.white, TextAnchor.MiddleLeft,true);
            startBtn = Btn(lobbyScreen, br, new Vector2(-48, 32), new Vector2(360, 78), "BẮT ĐẦU", primary, () => NetGame.I.StartMatch()).gameObject;
            readyBtn = Btn(lobbyScreen, br, new Vector2(-48, 32), new Vector2(360, 78), "SẴN SÀNG", primary, () => NetGame.I.SetReady(!NetGame.I.Ready)).gameObject;
            swapBtn = Btn(lobbyScreen, br, new Vector2(-426, 32), new Vector2(210, 78), "Đổi đội", blue, () => NetGame.I.Swap()).gameObject;
            Btn(lobbyScreen, br, new Vector2(-654, 32), new Vector2(210, 78), "Rời phòng", grey, () => NetGame.I.Leave());

        }

        Button BtnSmall(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string s, Color c, System.Action act, int fs)
        {
            return ActionButton(parent,anchor,pos,size,s,c,act,fs);
        }

        public void Pick(int i, bool spawn = true)
        {
            if(spawn && (equipping || !mm.CanFly(i)))return;
            if (spawn) { mm.ShowPlane(i); NetGame.I.Pick(i); }
            if (step==MenuStep.Aircraft && !previewOnly && !equipping) SetConfirm(true);
            DisplayPlane(i);
        }

        void DisplayPlane(int i)
        {
            if(step==MenuStep.Aircraft)RevealAircraft(i);
            for (int k = 0; k < cards.Count; k++)
            {
                bool unlocked=mm.CanFly(k);
                lockedLabels[k].SetActive(!unlocked);
                cardBorders[k].GetComponent<Button>().interactable=true;
                bool on = k == i;
                cards[k].color = on ? FlightUI.Selected : Panel;
                cardBorders[k].color = on ? FlightUI.Cyan : Edge;
                cardDots[k].gameObject.SetActive(on);
            }
            var p = mm.config.planes[i]; bool racing = MatchManager.Mode != GameMode.Battle;
            var info=AircraftCatalogSync.Role(p.roleId);
            var accent=info?.Accent??Gold;
            if (!previewOnly && lobbyJetTitle) lobbyJetTitle.text = p.title;
            if (!previewOnly && lobbyJetRole) lobbyJetRole.text = AircraftCatalogSync.RoleName(p);
            if (!title) return;
            skillCards[3].key.text=racing?"V":"Space";
            title.text=p.title;
            role.text=AircraftCatalogSync.RoleName(p).ToUpperInvariant();
            role.color=Color.Lerp(accent,Color.white,.24f);
            rolePill.color=new Color(accent.r,accent.g,accent.b,.19f);
            var grade=p.grade switch { AirGrade.Legend=>"HUYỀN THOẠI", AirGrade.Premium=>"CAO CẤP", _=>"TIÊU CHUẨN" };
            desc.text = racing ? grade+"  •  "+p.role : grade+"  •  "+p.passive+"\n"+p.trait;

            void SetStat(int idx, string lb, float ratio, string val, Color a, Color b)
            {
                var row = statRows[idx]; row.root.SetActive(true);
                row.label.text = lb; row.value.text = val;
                row.fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1);
                row.grad.left = a; row.grad.right = b; row.fill.SetVerticesDirty();
            }
            if (racing)
            {
                var rRows = RaceStatRows(p);
                for (int r = 0; r < 5; r++) { if (r < rRows.Length) SetStat(r, rRows[r].label, rRows[r].ratio, rRows[r].value, rRows[r].a, rRows[r].b); else statRows[r].root.SetActive(false); }
                for (int s = 0; s < 4; s++)
                {
                    var sk = p.Slot(s); var (cd, note) = RaceManager.SkillInfo[sk.id];
                    skillCards[s].title.text = sk.title; skillCards[s].cd.text = (s==3?Mathf.Max(36,cd):cd) + "s"; skillCards[s].desc.text = note;
                }
                return;
            }
            float dps = p.DPS;
            SetStat(0, "Máu", p.maxHp / 1900f, p.maxHp.ToString("0"), new Color(.06f, .73f, .51f), new Color(.2f, .83f, .6f));
            SetStat(1, "Tốc độ", Mathf.InverseLerp(30, 58, p.speed), p.speed.ToString("0"), new Color(.05f, .65f, .91f), new Color(.4f, .91f, .98f));
            SetStat(2, "Linh hoạt", Mathf.InverseLerp(55, 125, p.turn), p.turn.ToString("0"), new Color(.39f, .4f, .95f), new Color(.65f, .55f, .98f));
            SetStat(3, "Tầm bắn", Mathf.InverseLerp(140, 360, p.range), p.range.ToString("0"), new Color(.96f, .62f, .04f), new Color(.99f, .88f, .28f));
            SetStat(4, "Sát thương", dps / 315f, $"{dps:0} DPS", new Color(.94f, .27f, .27f), new Color(.98f, .57f, .24f));
            for (int s = 0; s < 4; s++)
            {
                var sk = p.Slot(s);
                skillCards[s].title.text = sk.title; skillCards[s].cd.text = s==3?"100%":sk.cooldown + "s"; skillCards[s].desc.text = sk.description;
            }
        }

        /// Ô nhập chữ.
        InputField Field(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string hint, int fs, int limit, bool digits)
        {
            var bg = Img(parent, anchor, pos, size, new Color(.06f, .04f, .18f, .95f)); bg.raycastTarget = true;
            return Entry(bg,hint,fs,limit,digits?InputField.ContentType.IntegerNumber:InputField.ContentType.Standard,14,14);
        }

        InputField Entry(Image bg,string hint,int fs,int limit,InputField.ContentType type,float left,float right)
        {
            bg.gameObject.SetActive(false);
            var vp=Full("Viewport",bg.transform);
            vp.offsetMin=new Vector2(left,3);
            vp.offsetMax=new Vector2(-right,-3);
            vp.gameObject.AddComponent<RectMask2D>();
            bool digits=type==InputField.ContentType.IntegerNumber;
            Text Line(string value,Color color)
            {
                var label=Txt(vp,Mid,Vector2.zero,Vector2.zero,value,fs,color,digits?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft,digits);
                label.richText=false;
                NoShadow(label);
                var r=label.rectTransform;
                r.anchorMin=Vector2.zero; r.anchorMax=Vector2.one;
                r.offsetMin=r.offsetMax=Vector2.zero;
                return label;
            }
            var text=Line("",Color.white);
            var placeholder=Line(hint,new Color(.7f,.78f,.88f,.7f));
            var f=bg.gameObject.AddComponent<InputField>();
            f.targetGraphic=bg; f.textViewport=vp; f.textComponent=text; f.placeholder=placeholder;
            f.characterLimit=limit; f.contentType=type; f.richText=false;
            f.caretWidth=2; f.customCaretColor=true; f.caretColor=FlightUI.Cyan;
            bg.gameObject.SetActive(true);
            return f;
        }

        /// Link có đuôi ?phong=1234 thì vào thẳng phòng đó.
        static bool linkUsed;
        void JoinFromLink()
        {
            if (linkUsed) return; linkUsed = true;
            var m = System.Text.RegularExpressions.Regex.Match(Application.absoluteURL ?? "", @"[?&]phong=(\d{4})\b");
            if (m.Success) { codeInput.text = m.Groups[1].Value; JoinRoom(); }
        }

        int typedAt = -9;
        void Update()
        {
            RefreshDisplay();
            TickSummon();
            TickBosses();
            var net = NetGame.I;
            if (!net) return;
            if (net.Searching || net.Phase==ArenaPhase.Loading || arenaWait) RefreshArenaWait();
            if (!menu || mm.State != MatchState.Menu) return;
            FitMenu();
            // Esc lúc đang gõ chỉ để thôi gõ (ô nhập có thể đã nhả ngay trong khung hình này).
            if (codeInput.isFocused || pilotInput.isFocused || (arenaCode && arenaCode.isFocused)) typedAt = Time.frameCount;
            if (UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true && Time.frameCount - typedAt > 2) Back();
            if (!net.Busy && statusBox.activeSelf && Time.unscaledTime > dismissStatusAt) statusBox.SetActive(false);
            if (seen == net.Revision) return;
            seen = net.Revision;
            if (net.Searching) return;
            modeActions.interactable = !net.Busy;
            if (net.Joined != wasJoined)
            {
                wasJoined = net.Joined;
                editingPlane = false;
                if (net.Joined)
                {
                    arenaEntry |= net.Arena.Active;
                    SetStep(net.Arena.Active && !net.Picking ? MenuStep.Room : MenuStep.Aircraft);
                }
                else if (arenaEntry) OpenArena();
                else SetStep(MenuStep.Modes);
            }
            else if (net.Joined && net.Arena.Active && !net.InMatch &&
                ((net.Picking && step!=MenuStep.Aircraft) || (!net.Picking && step!=MenuStep.Room)))
            {
                editingPlane=false;
                SetStep(net.Picking ? MenuStep.Aircraft : MenuStep.Room);
            }
            else if (modeSeen != (int)MatchManager.Mode) ShowMode();
            if (!net.Joined)
            {
                if (step == MenuStep.Arena) ArenaStatus(net.Status);
                if (step == MenuStep.Modes)
                {
                    netStatus.text = net.Status;
                    statusBox.SetActive(net.Status != "");
                    dismissStatusAt = Time.unscaledTime + 5;
                }
                return;
            }
            ArrangeSeats(MatchManager.Mode != GameMode.Battle);
            roomPlaneCard.SetActive(!net.Arena.Active);
            lobbyCode.text = net.Code;
            if (net.Picking)
                context.text=net.Arena.Summary.Replace("   /   "," • ")+"\nĐã chọn phi cơ  "+net.Confirmed+"/"+net.Humans;
            // Chủ phòng chỉ bấm được khi mọi khách đã sẵn sàng.
            startBtn.SetActive(NetGame.IsHost); readyBtn.SetActive(!NetGame.IsHost);
            Color primary = Gold, green = Lime, grey = Slate;
            void Look(GameObject b, bool on, Color c, string s) { b.GetComponent<Button>().interactable = on; b.GetComponent<Image>().color = c; var label=b.GetComponentInChildren<Text>(); label.text=s; label.color=on?Ink:Color.white; }
            Look(startBtn, net.AllReady, net.AllReady ? primary : grey, net.AllReady ? "BẮT ĐẦU" : $"SẴN SÀNG {net.ReadyGuests}/{net.Guests}");
            Look(readyBtn, !net.InMatch, net.InMatch ? grey : net.Ready ? green : primary, net.Ready ? "ĐÃ SẴN SÀNG" : "SẴN SÀNG");
            lobbyHint.text = NetGame.IsHost ? net.AllReady ? net.Guests > 0 ? "Mọi người đã sẵn sàng, bấm BẮT ĐẦU" : "Gửi mã phòng cho bạn bè, hoặc bắt đầu với bot" : "Chờ mọi người bấm sẵn sàng..."
                : net.InMatch ? "Chờ chủ phòng quay lại phòng..." : net.Ready ? "Chờ chủ phòng bắt đầu..." : "Bấm SẴN SÀNG để báo cho chủ phòng.";
            for (int i = 0; i < net.Room.Length; i++)
            {
                var s = net.Room[i]; bool me = i == net.MySeat;
                seatRows[i].color = me ? FlightUI.Selected : new Color(1, 1, 1, .06f);
                seatNames[i].text = s.Human ? s.name + (me ? "  • Bạn" : s.peer == 0 && !net.Arena.Active ? "  • Chủ" : "") : "Trống"; seatNames[i].color = s.Human ? Color.white : Dim;
                if(net.Arena.Active)
                {
                    seatPlanes[i].text=!s.Human?"bot":s.peer==0?"Chủ phòng":s.ready?"<color=#59FF8C>Sẵn sàng</color>":"<color=#FFC740>Chưa sẵn sàng</color>";
                    continue;
                }
                seatPlanes[i].text = !s.Human ? "bot" : mm.config.planes[s.plane].title + (s.peer == 0 ? "" : s.ready ? "\n<color=#59FF8C>Sẵn sàng</color>" : "\n<color=#FFC740>Chưa sẵn sàng</color>");
            }
        }

        // ---------------- HUD trong trận ----------------
        public void OnMatchStart()
        {
            if (!TrialFlight.Active) TrackSupply(true);
            mm = MatchManager.I;
            if (menu) Destroy(menu.gameObject);
            world = Full("World", canvas); game = Full("Game", canvas);
            hurt = Full("Hurt", game).gameObject.AddComponent<Image>(); hurt.raycastTarget = false; hurt.color = Color.clear;

            // Góc trái: chân dung máy bay, máu, năng lượng tăng tốc, kỹ năng
            var tl = new Vector2(0, 1);
            var hpPlate = SlantBar(game, tl, new Vector2(150, -44), new Vector2(430, 46), new Color(.05f,.6f,.39f), FlightUI.Success); hpFill = hpPlate;
            hpText = Txt(hpFill.transform.parent.parent, Mid, Vector2.zero, new Vector2(400, 40), "", 22, Color.white, TextAnchor.MiddleCenter, true);
            boostFill = SlantBar(game, tl, new Vector2(142, -94), new Vector2(300, 26), new Color(.12f,.47f,.89f), FlightUI.Cyan);
            var face = Plate(game, tl, new Vector2(34, -26), new Vector2(124, 116), FlightUI.Selected, .12f);
            var ic = Img(face.transform, Mid, Vector2.zero, new Vector2(130, 98), Color.white); ic.sprite = mm.Player.data.icon; ic.type = Image.Type.Simple; ic.preserveAspect = true;
            BuildKit(mm.Player,false);
            if (TrialFlight.Active) BuildTrialBanner();
            else BuildBattleScore();

            status = Txt(game, Bottom, new Vector2(0, 186), new Vector2(700, 40), "", 28, Gold, TextAnchor.MiddleCenter, true);
            respawn = Txt(game, Mid, new Vector2(0, 90), new Vector2(900, 120), "", 48, Color.white, TextAnchor.MiddleCenter, true);
            BuildLockHint(); BuildAim();
            if (!TrialFlight.Active) BuildBattleMarkers();
            BuildPause();
            lastHp = mm.Player.Hp;
        }

        void BuildBattleScore()
        {
            Img(game,Top,new Vector2(0,-12),new Vector2(710,mm.Deathmatch?100:81),Glass);
            if (mm.Deathmatch)
            {
                Txt(game, Top, new Vector2(0,-74), new Vector2(630,30), "SINH TỬ   •   " + mm.FieldName.ToUpperInvariant(), 22, Gold, TextAnchor.MiddleCenter, true);
            }
            else
            {
                // Giữa: máu hai căn cứ và đồng hồ
                blueFill = SlantBar(game, Top, new Vector2(-205, -26), new Vector2(270, 26), new Color(.2f, .5f, 1), new Color(.4f, .8f, 1));
                redFill = SlantBar(game, Top, new Vector2(205, -26), new Vector2(270, 26), new Color(1, .5f, .3f), new Color(1, .25f, .25f));
                Txt(game, Top, new Vector2(-205, -56), new Vector2(270, 26), mm.Player.team == Team.Blue ? "Căn cứ ta" : "Căn cứ địch", 18, Color.white); Txt(game, Top, new Vector2(205, -56), new Vector2(270, 26), mm.Player.team == Team.Red ? "Căn cứ ta" : "Căn cứ địch", 18, Color.white);
            }
            timer = Txt(Plate(game, Top, new Vector2(0, -16), new Vector2(124, 50), Panel, 0).transform, Mid, Vector2.zero, new Vector2(120, 46), "", 32, Color.white, TextAnchor.MiddleCenter, true);

            // Góc phải: tỉ số hạ gục
            var score = Plate(game, Vector2.one, new Vector2(-34, -26), new Vector2(250, 92), FlightUI.Selected, .12f).transform;
            blueKills = Txt(score, Mid, new Vector2(-62, 0), new Vector2(110, 86), "0", 62, new Color(.55f, .85f, 1), TextAnchor.MiddleCenter, true);
            redKills = Txt(score, Mid, new Vector2(62, 0), new Vector2(110, 86), "0", 62, new Color(1, .55f, .45f), TextAnchor.MiddleCenter, true);
            Txt(score, Mid, new Vector2(0, 2), new Vector2(40, 86), ":", 54, Color.white, TextAnchor.MiddleCenter, true);

        }

        void BuildBattleMarkers()
        {
            foreach (var p in PlaneController.Planes) if (!p.IsPlayer) AddBar(p, 74, p.DisplayName);
            if (!mm.Deathmatch) foreach (var c in new[] { mm.redBase, mm.blueBase })
            {
                var root = Rect("Beacon", world, Mid, Vector2.zero, new Vector2(40, 40)); var col = GameConfig.TeamColor(c.team);
                var a = Img(root, Mid, Vector2.zero, new Vector2(20, 20), col); a.sprite = null; a.type = Image.Type.Simple; a.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
                beacons.Add((root, a.rectTransform, Txt(root, Mid, new Vector2(0, 26), new Vector2(220, 26), "", 18, Color.white, TextAnchor.MiddleCenter, true), c));
            }
            BuildMap();
            Feed(mm.Deathmatch ? "Hạ nhiều phi cơ nhất trong 5 phút. Hòa sẽ đấu hiệp phụ." :
                mm.FieldName + "   •   Phá căn cứ địch!", Gold);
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
            reticle.gameObject.SetActive(on);
            reticle.anchoredPosition = Vector2.Scale(PlayerInput.Reticle / new Vector2(Screen.width, Screen.height) - Vector2.one * .5f, canvas.rect.size);
            noseDot.gameObject.SetActive(on && Place(noseDot, p.Pos + p.Forward * 160));
            var t = p.lockTarget; bool locked = on && t && t.Alive;
            if (!locked) { bracket.gameObject.SetActive(false); leadDot.gameObject.SetActive(false); lockSize = 0; return; }
            float dist = Vector3.Distance(t.Pos, Camera.main.transform.position);
            float px = canvas.rect.height * t.radius * 1.7f / (dist * Mathf.Tan(Camera.main.fieldOfView * .5f * Mathf.Deg2Rad));
            lockSize = lockSize == 0 ? 260 : Mathf.Lerp(lockSize, Mathf.Clamp(px, 54, 300), 1 - Mathf.Exp(-12 * Time.deltaTime));
            bool inFront = Place(bracket, t.Pos);
            bracket.gameObject.SetActive(locked && inFront);
            leadDot.gameObject.SetActive(locked && t is PlaneController && Place(leadDot, PlayerInput.Lead(p, t)));
            bracket.sizeDelta = new Vector2(lockSize * 1.25f, lockSize);
            lockText.text = $"{(PlayerInput.Pinned ? "KHÓA  •  " : "")}{Mathf.RoundToInt(Vector3.Distance(t.Pos, p.Pos))} m";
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
            float s = MapScale;
            map = Img(game, new Vector2(1, 0), new Vector2(-22, 22), new Vector2(ArenaGrid.W * s + 16, ArenaGrid.H * s + 16), Panel).rectTransform;
            var t = new Texture2D(ArenaGrid.W, ArenaGrid.H) { filterMode = FilterMode.Point };
            for (int i = 0; i < ArenaGrid.W * ArenaGrid.H; i++)
                t.SetPixel(i % ArenaGrid.W, i / ArenaGrid.W, ArenaGrid.I.blocked[i] ? new Color(.62f, .5f, .85f, .85f) : CloudZone.Contains(ArenaGrid.Center(i)) ? new Color(1, 1, 1, .25f) : Color.clear);
            t.Apply();
            var raw = Rect("Map", map, Mid, Vector2.zero, new Vector2(ArenaGrid.W * s, ArenaGrid.H * s)).gameObject.AddComponent<RawImage>();
            raw.texture = t; raw.raycastTarget = false;
            foreach (var d in (mm.Deathmatch ? System.Array.Empty<Damageable>() : new Damageable[] { mm.blueBase, mm.redBase }).Concat(PlaneController.Planes))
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
            if (race) { RaceFrame(); if (ExpeditionRace.I) ExpRaceFrame(); return; }
            if (exp) { ExpeditionFrame(); return; }
            var p = mm.Player;
            foreach (var b in bars)
            {
                var pl = b.target as PlaneController;
                bool on = pl ? pl.Shown && (!p.Jammed || pl.team==p.team) : b.target.Alive;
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

            if (TrialFlight.Active) TrialFrame(p);
            else
            {
                if (!mm.Deathmatch)
                {
                    SetBar(blueFill, mm.blueBase.Hp / mm.blueBase.maxHp);
                    SetBar(redFill, mm.redBase.Hp / mm.redBase.maxHp);
                }
                int sec = Mathf.CeilToInt(mm.TimeLeft); timer.text = sec==0 && mm.Rules.Active ? "OT" : $"{sec / 60}:{sec % 60:00}";
                blueKills.text = mm.kills[0].ToString(); redKills.text = mm.kills[1].ToString();
            }
            float hp = p.Hp / p.maxHp; SetBar(hpFill, hp);
            hpFill.color = hp > .28f || Time.unscaledTime % .4f < .2f ? Color.white : new Color(1, .3f, .3f);
            SetBar(boostFill, p.Energy);
            hpText.text = $"{Mathf.CeilToInt(p.Hp)} / {p.maxHp}";
            KitFrame(p);
            bool playing = mm.State == MatchState.Playing;
            UpdateAim(p, playing); if (!TrialFlight.Active) UpdateBeacons(p);
            lockHint.SetActive(MouseLock.Supported && playing && !mm.MenuOpen && !MouseLock.Locked);
            status.text = !p.Alive || !playing ? "" : PlayerInput.FreeLooking ? "NHÌN TỰ DO (giữ Alt)" : p.Slowed ? "BỊ LÀM CHẬM" : p.Cloaked ? "ĐANG TÀNG HÌNH" : p.InCloud ? "ẨN TRONG MÂY" : p.Shielded ? "KHIÊN" : "";
            respawn.text = p.Alive || !playing ? "" : $"Bị bắn hạ\n<size=32>Hồi sinh sau {Mathf.CeilToInt(Mathf.Max(0, p.RespawnAt - Time.time))}</size>";
            if (p.Hp < lastHp - 1) hurtA = Mathf.Min(.28f, hurtA + .1f);
            lastHp = p.Hp; hurtA = Mathf.MoveTowards(hurtA, 0, Time.deltaTime * .5f); hurt.color = new Color(1, .1f, .05f, hurtA);
            foreach (var (img, d) in dots)
            {
                img.enabled = d.Alive && (d is not PlaneController q || q.team==p.team || (!p.Jammed && q.VisibleTo(p.team)));
                img.rectTransform.anchoredPosition = new Vector2(d.Pos.x, d.Pos.z) * (MapScale / ArenaGrid.Cell);
            }
            pause.gameObject.SetActive(mm.State == MatchState.Paused || mm.MenuOpen);
        }

        public void OnMatchEnd(bool win)
        {
            TrackSupply(false);
            game.gameObject.SetActive(false); world.gameObject.SetActive(false);
            end = Full("End", canvas); end.gameObject.AddComponent<Image>().color = FlightUI.Scrim;
            Txt(end, Mid, new Vector2(0, 360), new Vector2(1000, 120), win ? "CHIẾN THẮNG" : "THẤT BẠI", 96, win ? Gold : FlightUI.Danger, TextAnchor.MiddleCenter, true);
            Txt(end, Mid, new Vector2(0, 280), new Vector2(1000, 40), mm.EndReason, 28, Color.white);
            var t=Sheet(end,Mid,new Vector2(0,22),new Vector2(1180,436),true).transform;
            string[] heads={"Đội","Phi công","Phi cơ","Hạ","Rơi","Sát thương"};
            int[] widths={112,320,276,96,96,208};
            void Cell(int column,float y,string value,Color tint,bool bold=false)
            {
                int x=30;
                for(int i=0;i<column;i++)x+=widths[i];
                var label=Txt(t,Vector2.up,new Vector2(x,y),new Vector2(widths[column]-10,36),value,23,tint,
                    column>=3?TextAnchor.MiddleRight:TextAnchor.MiddleLeft,bold);
                label.richText=false;
                FitLabel(label,16,23);
            }
            for(int i=0;i<heads.Length;i++)Cell(i,-10,heads[i],Dim,true);
            int row=0;
            float height=PlaneController.Planes.Count>6?37:57;
            foreach(var p in PlaneController.Planes.OrderBy(q=>q.team).ThenByDescending(q=>q.DamageDealt))
            {
                float y=-51-row*height;
                var color=p.IsPlayer?Gold:Color.white;
                var team=p.team==Team.Blue?FlightUI.Cyan:FlightUI.Danger;
                Img(t,Top,new Vector2(0,y),new Vector2(1152,height-2),p.IsPlayer?FlightUI.Selected:row%2==0?Glass:Slate);
                Flat(Img(t,Vector2.up,new Vector2(12,y),new Vector2(5,height-2),team));
                y-=(height-36)*.5f;
                Cell(0,y,p.team==Team.Blue?"Xanh":"Đỏ",team,true);
                Cell(1,y,p.DisplayName+(p.IsPlayer?" • Bạn":""),color,p.IsPlayer);
                Cell(2,y,p.data.title,color);
                Cell(3,y,p.Kills.ToString(),color);
                Cell(4,y,p.Deaths.ToString(),color);
                Cell(5,y,Mathf.RoundToInt(p.DamageDealt).ToString("N0"),color,true);
                row++;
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
            pause=Full("Pause",canvas);
            pause.gameObject.AddComponent<Image>().color=FlightUI.Scrim;
            var box=Sheet(pause,Mid,Vector2.zero,new Vector2(730,476),true).transform;
            var caption=Txt(box,Mid,new Vector2(0,144),new Vector2(682,84),NetGame.Online?"PHÒNG "+NetGame.I.Code:"TẠM DỪNG",52,Color.white,TextAnchor.MiddleCenter,true);
            caption.fontStyle=TMPro.FontStyles.Italic;
            var note=NetGame.Online?(NetGame.IsHost?"Trận vẫn đang chạy. Nếu chủ phòng rời đi, trận sẽ kết thúc.":"Trận vẫn đang chạy."):"Nhấn Esc hoặc chọn Tiếp tục để quay lại.";
            Txt(box,Mid,new Vector2(0,54),new Vector2(620,84),note,23,NetGame.Online?Gold:Dim);
            Btn(box,Mid,new Vector2(0,-48),new Vector2(478,78),"TIẾP TỤC",Gold,()=>mm.TogglePause());
            Btn(box,Mid,new Vector2(0,-146),new Vector2(478,74),NetGame.Online?"Rời phòng":TrialFlight.Active?"Đổi bản đồ":"Về màn chọn",Slate,()=>{if(NetGame.Online)NetGame.I.Leave();else mm.Restart(false);});
            pause.gameObject.SetActive(false);
        }

        void FeedFrame(float top)
        {
            for (int i = feed.Count - 1; i >= 0; i--) if (Time.unscaledTime > feed[i].until || feed.Count > 6 && i == 0) { Destroy(feed[i].text.gameObject); feed.RemoveAt(i); }
            for (int i = 0; i < feed.Count; i++) feed[i].text.rectTransform.anchoredPosition = new Vector2(-34, top - i * 34);
        }

        void EndButtons()
        {
            if (NetGame.Online && NetGame.I.MatchedRoom)
            {
                Btn(end, Mid, new Vector2(0,-276), new Vector2(420,80), "Về Đấu trường", new Color(.95f,.5f,.08f), ()=>NetGame.I.Leave());
                return;
            }
            if (NetGame.Online)
            {
                Btn(end, Mid, new Vector2(-200, -276), new Vector2(360, 80), "Về phòng", Gold, () => { if (NetGame.Online) NetGame.I.BackToRoom(); else mm.Restart(false); });
                Btn(end, Mid, new Vector2(200, -276), new Vector2(360, 80), "Rời phòng", Slate, () => NetGame.I.Leave());
                return;
            }
            Btn(end, Mid, new Vector2(-200, -276), new Vector2(360, 80), "Chơi lại", Gold, () => mm.Restart(true));
            Btn(end, Mid, new Vector2(200, -276), new Vector2(360, 80), "Chọn chế độ", FlightUI.Selected, () => mm.Restart(false));
        }
    }
}
