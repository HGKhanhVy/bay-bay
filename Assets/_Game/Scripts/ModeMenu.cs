using UnityEngine;
using UnityEngine.UI;

namespace BayBay
{
    /// Tự động căn lại MenuLayout mỗi khi người chơi kéo thay đổi kích thước hoặc phóng to cửa sổ.
    public class ResponsiveMenuWatcher : MonoBehaviour
    {
        public System.Action onResize;
        Vector2 lastSize;
        void Update()
        {
            var rt = transform as RectTransform;
            if (!rt) return;
            var s = rt.rect.size;
            if ((s - lastSize).sqrMagnitude > 1f)
            {
                lastSize = s;
                onResize?.Invoke();
            }
        }
    }

    public partial class HUD
    {
        enum MenuStep { Auth, LobbyHub, Factory, Workshop, Modes, Aircraft, Room, Bosses, Expedition, TrialMaps, Arena }
        MenuStep step;
        RectTransform layout, modeScreen, hangarScreen, lobbyScreen, helpOverlay;
        InputField codeInput, pilotInput;
        Text heading, context, confirmLabel, backLabel, helpText, lobbyModeText;
        GameObject backButton, brand, modeSky, headerBar, accountBtn;
        CanvasGroup modeActions;
        readonly Image[] modeFrames = new Image[3];
        readonly RectTransform[] modeCards = new RectTransform[3];
        int modeSeen = -1;
        bool editingPlane;
        float dismissStatusAt;
        static readonly Color Ink = FlightUI.Night;
        static readonly Color Slate = FlightUI.Steel;
        static readonly string[] ModeNames = { "KHÔNG CHIẾN", "ĐUA TỐC ĐỘ", "ĐUA ĐẠO CỤ" };
        static readonly string[] ModeRules = { "3 đấu 3    /    5 phút", "Đua cá nhân    /    2 vòng", "Đua cá nhân    /    2 vòng" };
        static readonly string[] ModeGoals = { "Phá căn cứ địch trong hẻm núi.", "Drift qua cua, xả N2O để về nhất.", "Nhặt đạo cụ, cản đối thủ trên đường đua." };
        static readonly string[] ModeArt = { "ModeCards/Battle", "ModeCards/RaceSpeed", "ModeCards/RaceItem" };
        static readonly Color[] ModeAccent = { new(1f, .63f, .26f), new(.28f, .83f, 1), new(.79f, .64f, 1) };

        void BuildMenu()
        {
            menu = Full("Menu", canvas);
            var shade = Full("Dusk", menu).gameObject.AddComponent<Image>();
            shade.raycastTarget = false;
            shade.color = new Color(.028f, .04f, .11f, .34f);
            var sky = Full("Sky", menu).gameObject.AddComponent<Image>();
            sky.color = new Color(.025f, .045f, .105f, .85f);
            sky.raycastTarget = false;
            modeSky = sky.gameObject;
            var backdrop=Resources.Load<Texture2D>("Workshop/Hangar");
            if(backdrop)
            {
                sky.sprite=Sprite.Create(backdrop,new Rect(0,0,backdrop.width,backdrop.height),Mid);
                sky.color=new Color(.23f,.35f,.52f);
            }

            layout = Rect("MenuLayout", menu, Mid, Vector2.zero, new Vector2(1920, 1080));
            FitMenu();
            canvas.gameObject.AddComponent<ResponsiveMenuWatcher>().onResize = FitMenu;
            modeScreen = Full("Modes", layout);
            if (mm && mm.config) AircraftCatalogSync.ApplyOffline(mm.config);
            hangarScreen = Full("Aircraft", layout);
            lobbyScreen = Full("Room", layout);
            hangarScreen.gameObject.AddComponent<FlightReveal>();
            lobbyScreen.gameObject.AddComponent<FlightReveal>();
            BuildModes();
            BuildHangar();
            BuildLobby();
            BuildHeader();
            BuildMix();
            BuildLobbyHub();
            BuildFactory();
            if(AuthClient.LoggedIn && AuthClient.OwnedAircrafts.Length>0)ApplyServerBootstrapToUI();
            BuildAuth();
            BuildBossGallery();
            BuildExpedition();
            BuildTrialMaps();
            wasJoined = NetGame.I.Joined;
            bool bypass = ShouldBypassAuth();
            if (bypass) hubEntered = true;
            SetStep(bypass ? (wasJoined ? MenuStep.Room : AuthClient.LoggedIn ? MenuStep.LobbyHub : MenuStep.Modes) : MenuStep.Auth);
            if (bypass && !wasJoined) JoinFromLink();
            BossesFromLink();
            ExpeditionFromLink(); expReady = true;
            if (TrialFlight.ReturnToMaps && !wasJoined) OpenTrialMaps();
            TrialFlight.ReturnToMaps = false;
            if(wasJoined) arenaEntry=NetGame.I.Arena.Active;
            else if(returnArena) OpenArena();
            returnArena=false;
        }

        /// Khoảng trống dành cho máy bay trưng bày, theo khung 1920 x 1080: x, y lệch khỏi tâm màn hình (y hướng lên), z là bán kính.
        /// Màn đăng nhập: nửa trái phía trên. Màn chọn máy bay: giữa cột bộ lọc và bảng thông số. Phòng chờ: bên phải danh sách người chơi.
        public Vector3 ShowroomSpot => step == MenuStep.Auth ? new Vector3(-340, 80, 460) : step == MenuStep.Room ? new Vector3(260, 65, 470) : new Vector3(-119, 80, 470);

        void FitMenu()
        {
            var size = canvas.rect.size;
            layout.localScale = Vector3.one * Mathf.Min(size.x / 1920, size.y / 1080);
        }

        /// Lớp phủ kín màn hình: khung menu giữ tỉ lệ 16:9 nên phải nới ra ngoài mới che hết hai bên màn hình rộng.
        RectTransform Cover(string n)
        {
            var r = Full(n, layout); r.offsetMin = Vector2.one * -4000; r.offsetMax = Vector2.one * 4000;
            return r;
        }

        static void Flat(Image i) { i.sprite = null; i.type = Image.Type.Simple; }

        void BuildModes()
        {
            modeActions = modeScreen.gameObject.AddComponent<CanvasGroup>();
            modeScreen.gameObject.AddComponent<FlightReveal>();
            var tl = Vector2.up;
            for (int i = 0; i < ModeNames.Length; i++)
            {
                int k = i;
                Color accent = ModeAccent[i];
                var frame = modeFrames[i] = Img(modeScreen, Mid, new Vector2((i - 1) * 588, 0), new Vector2(556, 624), Slate);
                frame.sprite=FlightUI.Trim;
                frame.name = "Mode_" + (GameMode)i;
                modeCards[i] = frame.rectTransform;
                frame.raycastTarget = true;
                var selector = FlightUI.Connect(frame);
                selector.targetGraphic = frame;
                selector.onClick.AddListener(() => { Sfx.PlayUI(Sfx.Click); ChooseMode(k); });

                var body = Img(frame.transform, Mid, Vector2.zero, new Vector2(550, 618), Ink);
                var poster = Img(body.transform, Top, Vector2.zero, new Vector2(550, 346), Color.white);
                poster.type = Image.Type.Simple;
                var art = Resources.Load<Texture2D>(ModeArt[i]);
                if (art) poster.sprite = Sprite.Create(art, new Rect(0, 0, art.width, art.height), Mid);
                else poster.color = Slate;
                // Rotate the existing horizontal gradient to blend the art into the card.
                var fade = Img(poster.transform, Mid, new Vector2(0, -125), new Vector2(96, 550), Color.white);
                Flat(fade);
                fade.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
                var grad = fade.gameObject.AddComponent<Slant>();
                grad.skew = 0; grad.left = Ink; grad.right = new Color(Ink.r, Ink.g, Ink.b, 0);

                var rule = Txt(body.transform, tl, new Vector2(32, -337), new Vector2(478, 34), ModeRules[i], 21, accent, TextAnchor.MiddleLeft, true);
                rule.GetComponent<Shadow>().enabled = false;
                Txt(body.transform, tl, new Vector2(30, -372), new Vector2(490, 60), ModeNames[i], 42, Color.white, TextAnchor.MiddleLeft, true);
                Txt(body.transform, tl, new Vector2(32, -440), new Vector2(488, 54), ModeGoals[i], 21, new Color(.79f,.83f,.93f), TextAnchor.UpperLeft);
                var solo = BtnSmall(body.transform, Bottom, new Vector2(-122, 33), new Vector2(246, 74), "Chơi với bot", Gold, () => ChoosePlay(k, false), 25);
                var label = solo.GetComponentInChildren<Text>();
                label.color = Ink; label.GetComponent<Shadow>().enabled = false;
                var host = BtnSmall(body.transform, Bottom, new Vector2(132, 33), new Vector2(226, 74), "Tạo phòng", Slate, () => ChoosePlay(k, true), 25);
                solo.name = "PlayBot"; host.name = "CreateRoom";
            }

            var join = Rect("JoinRoom", modeScreen, Vector2.one, new Vector2(-94,-112), new Vector2(430,60));
            codeInput = Field(join, Mid, new Vector2(-110,0), new Vector2(200,56), "Mã phòng", 24, 4, true);
            codeInput.GetComponent<Image>().color = FlightUI.Surface;
            codeInput.onSubmit.AddListener(_ => JoinRoom());
            BtnSmall(join, Mid, new Vector2(110, 0), new Vector2(206, 56), "Vào phòng", FlightUI.Cyan, JoinRoom, 23);
        }

        void BuildHeader()
        {
            var bar = Rect("Header", layout, Top, Vector2.zero, new Vector2(1920,92));
            headerBar = bar.gameObject;
            Flat(Img(bar,Mid,Vector2.zero,bar.sizeDelta,Ink));
            Flat(Img(bar,Bottom,Vector2.zero,new Vector2(1920,3),FlightUI.Line));
            var left = new Vector2(0, .5f); var right = new Vector2(1, .5f);
            brand = Rect("Logo",bar,left,new Vector2(44,0),new Vector2(180,58)).gameObject;
            Txt(brand.transform,Mid,Vector2.zero,new Vector2(180,58),"<i>BAY BAY</i>",32,Gold,TextAnchor.MiddleLeft,true);
            BtnSmall(bar,right,new Vector2(-24,0),new Vector2(146,54),"Cài đặt",Slate,()=>{mixPanel.SetAsLastSibling();mixPanel.gameObject.SetActive(true);},21);
            var acc = BtnSmall(bar, right, new Vector2(-862, 0), new Vector2(146, 52), AuthClient.LoggedIn ? "Đăng xuất" : "Đăng nhập", Glass, OnAccountButton, 19);
            accountBtn = acc.gameObject; accountBtnTxt = acc.GetComponentInChildren<Text>();
            var back = BtnSmall(bar, left, new Vector2(28,0), new Vector2(178, 56), "Quay lại", Slate, Back, 22);
            backButton = back.gameObject; backLabel = back.GetComponentInChildren<Text>();

            pilotInput = Field(bar, right, new Vector2(-532,0), new Vector2(210,52), "Tên phi công", 21, 14, false);
            pilotInput.text = NetGame.PlayerName;
            pilotInput.onEndEdit.AddListener(s => { NetGame.I.Rename(s); pilotInput.text = NetGame.PlayerName; });
            Txt(bar,right,new Vector2(-752,0),new Vector2(94,52),"Phi công",18,Dim,TextAnchor.MiddleRight);
            BtnSmall(bar,right,new Vector2(-348,0),new Vector2(168,54),"Điều khiển",Slate,()=>{helpOverlay.SetAsLastSibling();helpOverlay.gameObject.SetActive(true);},21);
            muted = AudioListener.volume == 0;
            var sound = BtnSmall(bar, right, new Vector2(-184,0), new Vector2(150,54), muted ? "Bật âm" : "Tắt âm", Glass, ToggleSound, 21);
            muteBtnTxt = sound.GetComponentInChildren<Text>();

            heading=Txt(bar,left,new Vector2(234,0),new Vector2(361,72),"",FlightUI.Heading,Color.white,TextAnchor.MiddleLeft,true);
            heading.fontStyle=FontStyle.Italic;
            context=Txt(bar,left,new Vector2(606,0),new Vector2(447,74),"",21,FlightUI.Cyan,TextAnchor.MiddleLeft,true);
            FitLabel(context,16,21);
            statusBox = Img(layout, Bottom, new Vector2(0, 8), new Vector2(1240, 54), Ink).gameObject;
            netStatus = Txt(statusBox.transform, Mid, Vector2.zero, new Vector2(1210, 50), "", 20, Gold);
            netStatus.supportRichText = false;
            statusBox.SetActive(false);
            helpOverlay = Cover("Help");
            helpOverlay.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .7f);
            helpOverlay.gameObject.AddComponent<Button>().onClick.AddListener(() => helpOverlay.gameObject.SetActive(false));
            var box = Sheet(helpOverlay, Mid, Vector2.zero, new Vector2(740, 640), true);
            box.raycastTarget = true;
            helpText = Txt(box.transform, Top, new Vector2(0, -40), new Vector2(665, 500), "", 23, Color.white, TextAnchor.UpperLeft);
            BtnSmall(box.transform, Bottom, new Vector2(0, 30), new Vector2(184, 54), "Đóng", Slate, () => helpOverlay.gameObject.SetActive(false), 22);
            helpOverlay.gameObject.SetActive(false);
        }

        void ToggleSound()
        {
            muted = !muted;
            AudioListener.volume = muted ? 0 : 1;
            PlayerPrefs.SetInt("Muted",muted?1:0);
            muteBtnTxt.text = muted ? "Bật âm" : "Tắt âm";
        }

        void ChooseMode(int i)
        {
            if (NetGame.I.Busy || NetGame.Online) return;
            NetGame.I.SetMode((GameMode)i);
            ShowMode();
        }

        void ChoosePlay(int i, bool multiplayer)
        {
            if (step != MenuStep.Modes || NetGame.I.Busy || NetGame.Online) return;
            ChooseMode(i);
            if (multiplayer) NetGame.I.Create();
            else SetStep(MenuStep.Aircraft);
        }

        void JoinRoom()
        {
            if (step == MenuStep.Modes && !NetGame.I.Busy && !NetGame.Online)
                NetGame.I.Join(codeInput.text);
        }

        bool equipping;
        void ConfirmAircraft()
        {
            if(NetGame.I.Arena.Active && (!NetGame.I.Picking || NetGame.I.Ready || lockPending))return;
            if(previewOnly || equipping || step!=MenuStep.Aircraft || NetGame.I.Busy)return;
            int i=MatchManager.Selected;
            if(!mm.CanFly(i))return;
            if(trialChoice != TrialMap.None && !NetGame.I.Joined) { mm.StartTrial(i,trialChoice); return; }
            if(!AuthClient.LoggedIn){FinishAircraft();return;}
            int currentRound=NetGame.I.Round;
            bool draft=NetGame.I.Picking;
            equipping=true;
            confirmLabel.text="ĐANG TRANG BỊ...";
            StartCoroutine(AuthClient.Equip(mm.config.planes[i].name,(ok,error)=>{
                equipping=false;
                if(!this || step!=MenuStep.Aircraft || MatchManager.Selected!=i)return;
                if(draft && (!NetGame.I.Picking || currentRound!=NetGame.I.Round)) { ShowMode(); return; }
                if(!ok){
                    confirmLabel.text="THỬ LẠI";
                    netStatus.text=error;statusBox.SetActive(true);dismissStatusAt=Time.unscaledTime+5;return;
                }
                FinishAircraft();
            }));
        }

        void FinishAircraft()
        {
            var net = NetGame.I;
            if (step != MenuStep.Aircraft || net.Busy || mm.State != MatchState.Menu) return;
            if (!net.Joined)
            {
                if (!NetGame.Online) mm.StartMatch(MatchManager.Selected);
                return;
            }
            if (net.Arena.Active)
            {
                if (!net.Picking || net.Ready) return;
                pendingRound=net.Round;
                lockPending=true;
                net.LockPlane(MatchManager.Selected);
                RefreshArenaWait();
                return;
            }
            if (NetGame.IsClient && !net.InMatch) net.SetReady(true);
            SetStep(MenuStep.Room);
        }

        public void EquipDenied()
        {
            if (NetGame.I.Picking)
            {
                lockPending=false;
                RefreshArenaWait();
                SetConfirm(true);
            }
            else ChangeAircraft();
            netStatus.text="Không xác nhận được phi cơ. Hãy trang bị lại hoặc chọn phi cơ khởi đầu.";
            statusBox.SetActive(true); dismissStatusAt=Time.unscaledTime+6;
        }
        void ChangeAircraft()
        {
            if (NetGame.I.InMatch) return;
            if (NetGame.I.Ready) NetGame.I.SetReady(false);
            editingPlane = true;
            SetStep(MenuStep.Aircraft);
        }

        void Back()
        {
            if (mixPanel.gameObject.activeSelf) { PlayerPrefs.Save(); mixPanel.gameObject.SetActive(false); return; }
            if (helpOverlay.gameObject.activeSelf) { helpOverlay.gameObject.SetActive(false); return; }
            if(step==MenuStep.LobbyHub && lobbyModal.gameObject.activeSelf){lobbyModal.gameObject.SetActive(false);return;}
            if(step==MenuStep.Factory)
            {
                if(factoryInfoModal.gameObject.activeSelf)factoryInfoModal.gameObject.SetActive(false);
                else if(factoryResultOverlay.gameObject.activeSelf)factoryResultOverlay.gameObject.SetActive(false);
                else if(!factoryPullBusy && pendingRewards==null)SetStep(MenuStep.LobbyHub);
                return;
            }
            if (NetGame.I.Searching) { NetGame.I.Leave(); return; }
            if (step == MenuStep.Arena)
            {
                if(NetGame.I.Busy)return;
                arenaEntry=false;
                SetStep(AuthClient.LoggedIn ? MenuStep.LobbyHub : MenuStep.Modes);
                return;
            }
            if(step==MenuStep.Modes && AuthClient.LoggedIn && !NetGame.I.Busy){SetStep(MenuStep.LobbyHub);return;}
            if (step == MenuStep.TrialMaps) { SetStep(MenuStep.Modes); return; }
            if (step == MenuStep.Aircraft && trialChoice != TrialMap.None) { OpenTrialMaps(); return; }
            if(step==MenuStep.Workshop){ LeaveWorkshop(); return; }
            if (step == MenuStep.Bosses) { LeaveBosses(); return; }
            if (step == MenuStep.Expedition) { BackExpedition(); return; }
            if (step == MenuStep.Aircraft && !equipping && !NetGame.I.Joined && ExpeditionRun.Stage is { } stage) { SetStep(MenuStep.Expedition); OpenMap(stage.type, stage.chapter, stage.index); return; }
            if (equipping || step != MenuStep.Aircraft || NetGame.I.Busy) return;
            if (NetGame.I.Joined && editingPlane && AuthClient.LoggedIn)
            {
                int last=System.Array.FindIndex(mm.config.planes,p=>p.name==AuthClient.CurrentProfile.selectedAircraftId);
                if(last>=0 && mm.CanFly(last))Pick(last);
            }
            if (NetGame.I.Joined && !editingPlane) NetGame.I.Leave();
            if (arenaEntry && !NetGame.I.Joined) { OpenArena(); return; }
            SetStep(NetGame.I.Joined ? MenuStep.Room : AuthClient.LoggedIn ? MenuStep.LobbyHub : MenuStep.Modes);
        }

        void SetStep(MenuStep next)
        {
            // Phiên đăng nhập khôi phục xong khi đang xem boss: để người chơi xem tiếp, thoát ra mới về đảo nổi
            if (bossOpen && !NetGame.I.Joined && next == MenuStep.LobbyHub) { bossReturn = next; return; }
            // Đăng nhập khôi phục xong khi đang xem Viễn chinh thì ở lại, thoát ra mới về đảo nổi
            if (step == MenuStep.Expedition && expLinkUsed && next == MenuStep.LobbyHub && expReturn != MenuStep.LobbyHub && expScreen.gameObject.activeSelf) { expReturn = expHome = next; return; }
            bossOpen = false;
            if (step == MenuStep.Expedition && next != step) ClosePanel();
            // Rời Viễn chinh bằng bất kỳ đường nào cũng bỏ ải đang chọn, để trận sau là PvP bình thường
            if (expReady && ExpeditionRun.Stage != null && next is not (MenuStep.Expedition or MenuStep.Aircraft)) SetExpStage(null, expStars);
            if(previewOnly && next!=MenuStep.Aircraft)
            {
                mm.ShowPlane(MatchManager.Selected);
                previewOnly=false;
            }
            step = next;
            if (arenaScreen) arenaScreen.gameObject.SetActive(step==MenuStep.Arena);
            if (step is MenuStep.Modes or MenuStep.LobbyHub or MenuStep.Auth) arenaEntry=false;
            if (next != MenuStep.Aircraft || NetGame.I.Joined) trialChoice = TrialMap.None;
            if (trialMaps) trialMaps.gameObject.SetActive(step == MenuStep.TrialMaps);
            bool inShop = step == MenuStep.Workshop;
            if(workshop)workshop.gameObject.SetActive(inShop);
            bool bosses = step == MenuStep.Bosses;
            if (bossScreen) bossScreen.gameObject.SetActive(bosses);
            if (expScreen) expScreen.gameObject.SetActive(step == MenuStep.Expedition);
            bosses |= step is MenuStep.Expedition or MenuStep.TrialMaps or MenuStep.Arena;
            bool auth = step == MenuStep.Auth, hub = step == MenuStep.LobbyHub, factory = step == MenuStep.Factory, modes = step == MenuStep.Modes, choosing = step == MenuStep.Aircraft;
            Sfx.Hangar(!modes && !hub && !factory && !inShop && !bosses);
            if (authScreen) authScreen.gameObject.SetActive(auth);
            if (authBackdropGo) authBackdropGo.SetActive(auth);
            if (lobbyHubScreen) lobbyHubScreen.gameObject.SetActive(hub);
            if (lobbyHubSkyBg) lobbyHubSkyBg.SetActive(hub);
            if (lobbyModal && !hub) lobbyModal.gameObject.SetActive(false);
            if (factoryScreen) factoryScreen.gameObject.SetActive(factory);
            if (factoryOuterBgObj) factoryOuterBgObj.SetActive(factory);
            if (factoryStage3D) factoryStage3D.SetActive(factory || inShop, inShop);
            if (factoryResultOverlay && !factory) factoryResultOverlay.gameObject.SetActive(false);
            if (factoryInfoModal && !factory) factoryInfoModal.gameObject.SetActive(false);
            if (headerBar) headerBar.SetActive(!auth && !hub && !factory && !inShop && !bosses);
            modeSky.SetActive(modes);
            modeScreen.gameObject.SetActive(modes);
            hangarScreen.gameObject.SetActive(choosing);
            lobbyScreen.gameObject.SetActive(step == MenuStep.Room);
            mm.SetShowroomVisible(!modes && !hub && !factory && !inShop && !bosses);
            brand.SetActive(step==MenuStep.Room || (modes && !AuthClient.LoggedIn));
            if (accountBtn) accountBtn.SetActive(!choosing && !auth && !hub && !factory && !inShop && !NetGame.I.Joined);
            backButton.SetActive(choosing || (modes && AuthClient.LoggedIn));
            heading.gameObject.SetActive(choosing || modes || step==MenuStep.Room);
            heading.text = modes?"LUYỆN TẬP":choosing?"CHỌN PHI CƠ":"PHÒNG CHỜ";
            context.gameObject.SetActive(choosing);
            helpOverlay.gameObject.SetActive(false);
            mixPanel.gameObject.SetActive(false);
            statusBox.SetActive(false);
            RefreshAccountButton();
            if (hub) RefreshLobbyHub();
            if (factory) { PrepareSummon(); RefreshFactory(); }
            if (choosing) { filterRole=0; BuildRoleFilters(); }
            if(inShop) OpenWorkshop(false);
            ShowMode();
        }

        void ShowMode()
        {
            int m = (int)MatchManager.Mode;
            var net = NetGame.I;
            for (int i = 0; i < modeCards.Length; i++)
            {
                bool selected = i == m;
                modeFrames[i].color = selected ? FlightUI.Cyan : Slate;
                modeCards[i].anchoredPosition = new Vector2((i - 1) * 588, selected ? -36 : -44);
            }
            helpText.text = m == 0 ? BattleKeys : HelpFor(MatchManager.Mode);
            lobbyModeText.text = ModeNames[m] + "  •  " + ModeRules[m];
            context.text = ModeNames[m] + (net.Joined ? "   /   Phòng " + net.Code : "   /   Chơi với bot");
            if (ExpeditionRun.Stage is { } s && !net.Joined) context.text = $"Ải viễn chinh {s.Code}";
            if (net.Joined && net.Arena.Active)
            {
                lobbyModeText.text=net.Arena.Summary;
                context.text=net.Arena.Summary.Replace("   /   ", " • ")+"\nPhòng "+net.Code;
            }
            if (trialChoice != TrialMap.None) context.text = "Bay thử  /  " + TrialFlight.Title(trialChoice);
            backLabel.text = net.Joined && !editingPlane ? "Rời phòng" : "Quay lại";
            confirmLabel.text = !net.Joined ? trialChoice != TrialMap.None ? "BAY THỬ" : ExpeditionRun.Stage != null ? "XUẤT KÍCH" : "VÀO TRẬN" : net.Picking ? "CHỌN PHI CƠ" : NetGame.IsHost ? "VÀO PHÒNG CHỜ" : "SẴN SÀNG";
            // Đua là cá nhân: phòng chờ gộp thành một danh sách, không có đội.
            bool race = m != 0;
            swapBtn.SetActive(!race);
            teamLabels[1].gameObject.SetActive(!race);
            teamLabels[0].text = race ? "Tay đua" : "Đội Xanh";
            teamLabels[0].color = race ? Color.white : GameConfig.TeamColor(Team.Blue);
            ArrangeSeats(race);
            modeSeen = m;
            if (step==MenuStep.Aircraft && filterHint && !previewOnly) ApplyFilter(filterRole);
            else Pick(MatchManager.Selected, false);
        }
    }
}
