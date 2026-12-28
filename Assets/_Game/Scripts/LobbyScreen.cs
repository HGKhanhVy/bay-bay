using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BayBay
{
    /// Hiệu ứng hover mượt cho từng công trình trên Đảo nổi: làm sáng đúng viền hình dáng công trình, nổi bảng tên và nhún sống động.
    public class BuildingHotspot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public RectTransform signRoot;
        public Image outline;
        public Image pillBorder;
        public Image pillBg;
        public Text badgeText;
        public string idleBadge, hoverBadge;
        public Color baseColor, hoverColor;
        public float phase;
        public Action onClick;

        Vector2 signBasePos;
        float hover, press, hoverTarget, pressTarget;
        int hoverCount, pressCount;
        bool initialized;

        public void Init()
        {
            if (signRoot) signBasePos = signRoot.anchoredPosition;
            initialized = true;
        }

        public void EnterPart()
        {
            hoverCount++;
            if (hoverCount == 1)
            {
                hoverTarget = 1;
                if (badgeText && !string.IsNullOrEmpty(hoverBadge)) badgeText.text = hoverBadge;
                Sfx.PlayUI("Tick", 0.32f);
            }
        }

        public void ExitPart()
        {
            hoverCount = Mathf.Max(0, hoverCount - 1);
            if (hoverCount == 0)
            {
                hoverTarget = 0;
                pressCount = 0;
                pressTarget = 0;
                if (badgeText && !string.IsNullOrEmpty(idleBadge)) badgeText.text = idleBadge;
            }
        }

        public void DownPart() { pressCount++; pressTarget = 1; }
        public void UpPart() { pressCount = Mathf.Max(0, pressCount - 1); if (pressCount == 0) pressTarget = 0; }

        public void ClickPart()
        {
            Sfx.PlayUI(Sfx.Click);
            onClick?.Invoke();
        }

        public void OnPointerEnter(PointerEventData e) => EnterPart();
        public void OnPointerExit(PointerEventData e) => ExitPart();
        public void OnPointerDown(PointerEventData e) => DownPart();
        public void OnPointerUp(PointerEventData e) => UpPart();
        public void OnPointerClick(PointerEventData e) => ClickPart();

        void OnDisable()
        {
            hoverCount = 0; pressCount = 0;
            hoverTarget = 0; pressTarget = 0;
            hover = 0; press = 0;
            if (initialized && signRoot)
            {
                signRoot.anchoredPosition = signBasePos;
                signRoot.localScale = Vector3.one;
            }
            if (outline)
            {
                var c = outline.color; c.a = 0; outline.color = c;
            }
            if (pillBg) pillBg.color = baseColor;
            if (pillBorder) pillBorder.color = new Color(1, 1, 1, .78f);
            if (badgeText && !string.IsNullOrEmpty(idleBadge)) badgeText.text = idleBadge;
        }

        void Update()
        {
            if (!initialized) return;
            float dt = Time.unscaledDeltaTime;
            hover = Mathf.Lerp(hover, hoverTarget, 1 - Mathf.Exp(-14 * dt));
            press = Mathf.Lerp(press, pressTarget, 1 - Mathf.Exp(-20 * dt));

            float bob = Mathf.Sin(Time.unscaledTime * 2.1f + phase) * (4f + hover * 3f);
            float pulse = .85f + .15f * Mathf.Sin(Time.unscaledTime * 5.2f);
            float scale = 1f + hover * .13f - press * .07f;

            if (signRoot)
            {
                signRoot.anchoredPosition = signBasePos + Vector2.up * (bob + hover * 14f);
                signRoot.localScale = Vector3.one * scale;
            }
            if (outline)
            {
                var c = outline.color;
                c.a = Mathf.Clamp01(hover * (.86f + .14f * pulse));
                outline.color = c;
            }
            if (pillBg)
            {
                pillBg.color = Color.Lerp(baseColor, hoverColor, hover);
            }
            if (pillBorder)
            {
                pillBorder.color = Color.Lerp(new Color(1, 1, 1, .78f), new Color(1, .97f, .7f, 1), hover);
            }
        }
    }

    /// Chuyển tiếp sự kiện chuột từ biển tên công trình về cùng một BuildingHotspot để không bị nhấp nháy.
    public class BuildingHotspotProxy : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public BuildingHotspot target;
        public void OnPointerEnter(PointerEventData e) => target?.EnterPart();
        public void OnPointerExit(PointerEventData e) => target?.ExitPart();
        public void OnPointerDown(PointerEventData e) => target?.DownPart();
        public void OnPointerUp(PointerEventData e) => target?.UpPart();
        public void OnPointerClick(PointerEventData e) => target?.ClickPart();
    }

    /// Màn Lobby Đảo nổi (sau khi đăng nhập) — lấy cảm hứng từ Bang Bang / Gunny.
    public partial class HUD
    {
        static Sprite lobbyIslandSprite;
        RectTransform lobbyHubScreen, lobbyModal;
        GameObject lobbyHubSkyBg;
        Text lobbyNameTxt, lobbyAvatarTxt, lobbyLevelTxt, lobbyGoldTxt, lobbyGemTxt, lobbyEnergyTxt, lobbyJetLabel, lobbyChatBody;
        Text lobbyModalTitle, lobbyModalBody, lobbyModalActionTxt;
        Image lobbyJetIcon;
        InputField lobbyChatInput;
        Action lobbyModalAction;
        BuildingHotspot factorySpot;
        readonly List<string> chatLog = new();
        int playerGold = 25694, playerGem = 620, playerEnergy = 105;
        bool factoryReady = true;

        static Sprite LoadLobbySprite(string path)
        {
            var tex = Resources.Load<Texture2D>(path);
            return tex ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Mid) : null;
        }

        static Sprite LoadUIIcon(string name)
        {
            var tex = Resources.Load<Texture2D>("UI/" + name);
            return tex ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Mid) : null;
        }

        void BuildLobbyHub()
        {
            var tl = new Vector2(0, 1); var tr = new Vector2(1, 1);
            var bl = Vector2.zero; var br = new Vector2(1, 0);
            var hudDark = new Color(.055f, .095f, .205f, .82f);
            var hudEdge = new Color(1, 1, 1, .34f);

            // Nền trời xanh tràn kín màn hình khi window rộng hơn 16:9
            var fullSky = Full("LobbyHubSky", menu);
            fullSky.SetSiblingIndex(2);
            var skyFill = fullSky.gameObject.AddComponent<Image>();
            skyFill.color = new Color(.34f, .67f, .89f, 1); skyFill.raycastTarget = false;
            lobbyHubSkyBg = fullSky.gameObject;

            lobbyHubScreen = Full("LobbyHub", layout);
            if (lobbyScreen) lobbyHubScreen.SetSiblingIndex(lobbyScreen.GetSiblingIndex() + 1);

            // Ảnh đảo nổi 16:9 khớp tuyệt đối với tọa độ 5 công trình
            var island = Full("Island", lobbyHubScreen);
            var islandImg = island.gameObject.AddComponent<Image>();
            if (!lobbyIslandSprite)
            {
                var tex = Resources.Load<Texture2D>("Lobby/SkyBase");
                if (tex) lobbyIslandSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Mid);
            }
            islandImg.sprite = lobbyIslandSprite;
            islandImg.type = Image.Type.Simple;
            islandImg.preserveAspect = false;
            islandImg.raycastTarget = false;

            // 5 công trình tương tác — khi hover chỉ sáng đúng viền hình dáng công trình
            AddBuilding("ĐẤU TRƯỜNG", "MÙA 1 • 3 vs 3", "▸ VÀO ĐẤU TRƯỜNG", "Lobby/Outline_Arena",
                new Vector2(0, 302), new Vector2(0, 118), new Vector2(408, 352),
                new Color(.96f, .44f, .08f, .96f), new Color(1f, .66f, .16f, 1),
                new Color(1f, .94f, .54f), new Color(.48f, .18f, .06f),
                new Vector2(280, 56), 24, 0, () => { ChooseMode(0); SetStep(MenuStep.Modes); });

            factorySpot = AddBuilding("NHÀ MÁY", "THƯỜNG • SIÊU HẠN", "▸ VÀO NHÀ MÁY", "Lobby/Outline_Factory",
                new Vector2(-490, 354), new Vector2(-456, 243), new Vector2(291, 302),
                new Color(.06f, .68f, .48f, .95f), new Color(.14f, .86f, .58f, 1),
                new Color(.65f, .96f, .81f), new Color(.03f, .31f, .23f),
                new Vector2(216, 48), 20, 1.1f, () => { Sfx.PlayUI("Door", 0.48f); SetStep(MenuStep.Factory); });

            AddBuilding("GIẢI TRÍ", "ĐUA • LUYỆN TẬP", "▸ MỞ KHU GIẢI TRÍ", "Lobby/Outline_Fun",
                new Vector2(465, 318), new Vector2(415, 266), new Vector2(252, 226),
                new Color(.52f, .34f, .92f, .95f), new Color(.68f, .48f, 1f, 1),
                new Color(.94f, .88f, 1f), new Color(.34f, .11f, .52f),
                new Vector2(204, 48), 21, 2.3f, () => SetStep(MenuStep.Modes));

            AddBuilding("XƯỞNG CHẾ TẠO", "MỚI • NÂNG CẤP", "▸ MỞ XƯỞNG MÁY BAY", "Lobby/Outline_Hangar",
                new Vector2(-470, 54), new Vector2(-452, -105), new Vector2(349, 272),
                new Color(.06f, .62f, .9f, .95f), new Color(.22f, .78f, 1f, 1),
                new Color(.73f, .9f, .99f), new Color(.04f, .29f, .43f),
                new Vector2(256, 48), 19, 3.4f, () => { Sfx.PlayUI("Door", .48f); SetStep(MenuStep.Workshop); });

            AddBuilding("ẢI VIỄN CHINH", "CHƯƠNG 2 • 4/8", "▸ VÀO VIỄN CHINH", "Lobby/Outline_Portal",
                new Vector2(518, 92), new Vector2(480, -51), new Vector2(208, 249),
                new Color(.92f, .24f, .38f, .95f), new Color(1f, .38f, .5f, 1),
                new Color(1f, .8f, .84f), new Color(.53f, .08f, .22f),
                new Vector2(246, 48), 19, 4.5f, () => ShowLobbyModal("ẢI VIỄN CHINH",
                    "Chinh phục chuỗi ải hẻm núi và hạ Boss nhận hợp kim, tinh thể.\n\nTiến độ hiện tại: <b>Chương 2 — 4 / 8 ải</b>.\nChế độ chiến dịch PvE đang hoàn thiện, bạn có thể luyện bay với bot ngay.",
                    "LUYỆN TẬP NGAY", () => { lobbyModal.gameObject.SetActive(false); SetStep(MenuStep.Modes); }));

            // --- GÓC TRÊN TRÁI: HỒ SƠ PHI CÔNG + MÁY BAY ĐANG CHỌN ---
            var pEdge = Img(lobbyHubScreen, tl, new Vector2(22, -18), new Vector2(344, 82), hudEdge);
            var pCard = Img(pEdge.transform, Mid, Vector2.zero, new Vector2(340, 78), hudDark).transform;
            var av = Img(pCard, new Vector2(0, .5f), new Vector2(10, 0), new Vector2(60, 60), new Color(.98f, .48f, .12f));
            lobbyAvatarTxt = Txt(av.transform, Mid, Vector2.zero, new Vector2(54, 54), "P", 28, Color.white, TextAnchor.MiddleCenter, true); NoShadow(lobbyAvatarTxt);
            var lvBg = Img(av.transform, Bottom, new Vector2(0, -6), new Vector2(56, 22), new Color(.06f, .12f, .28f, .98f));
            lobbyLevelTxt = Txt(lvBg.transform, Mid, Vector2.zero, new Vector2(54, 20), "LV.1", 13, Gold, TextAnchor.MiddleCenter, true); NoShadow(lobbyLevelTxt);

            lobbyNameTxt = Txt(pCard, tl, new Vector2(84, -7), new Vector2(240, 28), NetGame.PlayerName, 21, Color.white, TextAnchor.MiddleLeft, true);
            NoShadow(lobbyNameTxt);
            MakeLobbyBar(pCard, new Vector2(84, -36), "EXP", .68f, new Color(.98f, .78f, .12f), "68%");
            lobbyEnergyTxt = MakeLobbyBar(pCard, new Vector2(84, -56), "NL", .88f, new Color(.2f, .82f, .44f), $"{playerEnergy}/120", "Icon_Energy");

            // Thẻ máy bay mini bấm vào mở Kho máy bay
            var jEdge = Img(lobbyHubScreen, tl, new Vector2(378, -18), new Vector2(114, 82), new Color(.98f, .76f, .18f, .95f));
            jEdge.raycastTarget = true;
            jEdge.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx.PlayUI(Sfx.Click); editingPlane = false; SetStep(MenuStep.Aircraft); });
            var jCard = Img(jEdge.transform, Mid, Vector2.zero, new Vector2(110, 78), hudDark).transform;
            lobbyJetIcon = Img(jCard, Top, new Vector2(0, -4), new Vector2(90, 52), Color.white);
            lobbyJetIcon.type = Image.Type.Simple; lobbyJetIcon.preserveAspect = true;
            lobbyJetLabel = Txt(jCard, Bottom, new Vector2(0, 4), new Vector2(106, 22), "", 14, Gold, TextAnchor.MiddleCenter, true); NoShadow(lobbyJetLabel);

            // --- GÓC TRÊN PHẢI: TIỀN TỆ + NÚT TIỆN ÍCH ---
            var seasonPill = Img(lobbyHubScreen, tr, new Vector2(-416, -20), new Vector2(118, 42), new Color(.95f, .48f, .08f, .95f));
            var stTxt = Txt(seasonPill.transform, Mid, Vector2.zero, new Vector2(112, 36), "★  MÙA 1", 15, Color.white, TextAnchor.MiddleCenter, true); NoShadow(stTxt);

            lobbyGoldTxt = MakeCurrencyPill(new Vector2(-216, -20), "Icon_Alloy", playerGold.ToString("N0"));
            lobbyGemTxt = MakeCurrencyPill(new Vector2(-22, -20), "Icon_Crystal", playerGem.ToString("N0"));

            string[] utils = { "Điểm danh", "Thư", "Bạn bè", "Cài đặt", "Thoát" };
            string[] uIcons = { "Icon_Checkin", null, null, null, null };
            Action[] uActs =
            {
                () => ShowLobbyModal("ĐIỂM DANH 7 NGÀY", "Ngày 1: <b>500 Hợp kim</b>\nNgày 2: <b>30 Tinh thể</b>\nNgày 3: <b>Rương linh kiện</b>\n\n(Tính năng phần thưởng đang kết nối server.)", "ĐÓNG", () => lobbyModal.gameObject.SetActive(false)),
                () => ShowLobbyModal("HỘP THƯ", "<b>[Hệ thống]</b> Chào mừng bạn đến với Bay Bay Sky Base!\n<b>[Mùa 1]</b> Mùa giải Đấu trường đã bắt đầu.", "ĐÓNG", () => lobbyModal.gameObject.SetActive(false)),
                () => ShowLobbyModal("BẠN BÈ", "Danh sách bạn bè trực tuyến đang được hoàn thiện.\n\nHiện bạn có thể tạo phòng mã 4 số ở mục <b>ĐẤU TRƯỜNG</b> hoặc <b>GIẢI TRÍ</b> để chơi cùng bạn bè.", "TẠO PHÒNG", () => { lobbyModal.gameObject.SetActive(false); SetStep(MenuStep.Modes); }),
                () => { mixPanel.SetAsLastSibling(); mixPanel.gameObject.SetActive(true); },
                OnAccountButton
            };
            for (int i = 0; i < utils.Length; i++)
            {
                var ub = Img(lobbyHubScreen, tr, new Vector2(-22 - (utils.Length - 1 - i) * 90, -72), new Vector2(82, 62), hudDark);
                ub.raycastTarget = true;
                int k = i;
                ub.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx.PlayUI(Sfx.Click); uActs[k](); });
                var icSp = !string.IsNullOrEmpty(uIcons[i]) ? LoadUIIcon(uIcons[i]) : null;
                if (icSp)
                {
                    var ui = Img(ub.transform, Top, new Vector2(0, -5), new Vector2(30, 30), Color.white);
                    ui.sprite = icSp; ui.preserveAspect = true;
                    var ut = Txt(ub.transform, Bottom, new Vector2(0, 4), new Vector2(80, 22), utils[i], 13, Color.white, TextAnchor.MiddleCenter, true); NoShadow(ut);
                }
                else
                {
                    var ut = Txt(ub.transform, Mid, Vector2.zero, new Vector2(78, 48), utils[i], 15, Color.white, TextAnchor.MiddleCenter, true); NoShadow(ut);
                }
            }

            // --- CẠNH TRÁI: NHIỆM VỤ / SỰ KIỆN / VÒNG QUAY ---
            string[] sides = { "Nhiệm vụ", "Sự kiện", "Vòng quay" };
            string[] sideIcons = { "Icon_Quest", "Icon_Event", "Icon_Spin" };
            Action[] sActs =
            {
                () => ShowLobbyModal("NHIỆM VỤ HÔM NAY", "• Hạ 10 máy bay trong Đấu trường  (7/10)\n• Chế tạo 1 phi cơ tại Nhà máy  (0/1)\n• Hoàn thành 1 chặng Đua tốc độ  (0/1)", "ĐÓNG", () => lobbyModal.gameObject.SetActive(false)),
                () => ShowLobbyModal("SỰ KIỆN", "<b>Tuần lễ Khai mở Hẻm núi 960 m</b>\nNhận thêm kinh nghiệm và vàng khi chơi chế độ 3v3 & Đua đạo cụ.", "ĐÓNG", () => lobbyModal.gameObject.SetActive(false)),
                () => ShowLobbyModal("VÒNG QUAY MAY MẮN", "Cơ hội quay ra linh kiện nâng cấp và tinh thể.\n(Sẽ mở trong bản cập nhật tiếp theo.)", "ĐÓNG", () => lobbyModal.gameObject.SetActive(false)),
            };
            for (int i = 0; i < sides.Length; i++)
            {
                var sb = Img(lobbyHubScreen, tl, new Vector2(22, -124 - i * 86), new Vector2(106, 76), hudDark);
                sb.raycastTarget = true;
                int k = i;
                sb.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx.PlayUI(Sfx.Click); sActs[k](); });
                var sSp = LoadUIIcon(sideIcons[i]);
                if (sSp)
                {
                    var si = Img(sb.transform, Top, new Vector2(0, -6), new Vector2(42, 42), Color.white);
                    si.sprite = sSp; si.preserveAspect = true;
                }
                var st = Txt(sb.transform, Bottom, new Vector2(0, 5), new Vector2(102, 24), sides[i], 14, Color.white, TextAnchor.MiddleCenter, true); NoShadow(st);
            }

            // --- GÓC DƯỚI TRÁI: KHUNG CHAT GỌN ---
            var chatEdge = Img(lobbyHubScreen, bl, new Vector2(22, 18), new Vector2(512, 158), hudEdge);
            var chat = Img(chatEdge.transform, Mid, Vector2.zero, new Vector2(508, 154), new Color(.045f, .078f, .17f, .82f)).transform;
            var tabStrip = Img(chat, Top, Vector2.zero, new Vector2(508, 30), new Color(.02f, .035f, .09f, .6f)).transform;
            string[] cTabs = { "Tổng", "Phòng", "Đội", "Riêng" };
            for (int i = 0; i < cTabs.Length; i++)
            {
                var ct = Txt(tabStrip, new Vector2(0, .5f), new Vector2(10 + i * 74, 0), new Vector2(68, 26), cTabs[i], 13, i == 0 ? Gold : Dim, TextAnchor.MiddleCenter, i == 0);
                NoShadow(ct);
            }
            chatLog.Clear();
            chatLog.Add("<color=#FDE047>[Hệ thống]</color> Chào mừng bạn đến với Đảo nổi Bay Bay!");
            chatLog.Add("<color=#7DD3FC><b>SaoBang99:</b></color> Ai lập phòng 3v3 kéo rank không?");
            lobbyChatBody = Txt(chat, tl, new Vector2(14, -36), new Vector2(480, 74), string.Join("\n", chatLog), 14, Color.white, TextAnchor.UpperLeft);
            NoShadow(lobbyChatBody);
            lobbyChatInput = AuthField(chat, Bottom, new Vector2(0, 6), new Vector2(492, 34), "Nhập nội dung chat... (Enter để gửi)", 14, 80);
            lobbyChatInput.onSubmit.AddListener(SendLobbyChat);

            // --- GÓC DƯỚI PHẢI: THANH MENU NHANH CÓ ICON RÕ RÀNG ---
            var shopBtn = Img(lobbyHubScreen, br, new Vector2(-478, 18), new Vector2(182, 74), new Color(.98f, .46f, .06f, .96f));
            shopBtn.raycastTarget = true;
            shopBtn.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx.PlayUI(Sfx.Click); ShowLobbyModal("CỬA HÀNG", "Mua sơn máy bay, hiệu ứng lửa phụt và gói linh kiện.\n(Đang đồng bộ danh mục vật phẩm từ server.)", "ĐÓNG", () => lobbyModal.gameObject.SetActive(false)); });
            var shSp = LoadUIIcon("Icon_Shop");
            if (shSp)
            {
                var si = Img(shopBtn.transform, new Vector2(0, .5f), new Vector2(12, 0), new Vector2(46, 46), Color.white);
                si.sprite = shSp; si.preserveAspect = true;
            }
            var shT = Txt(shopBtn.transform, new Vector2(1, .5f), new Vector2(-12, 0), new Vector2(110, 56), "CỬA HÀNG", 17, Color.white, TextAnchor.MiddleCenter, true); NoShadow(shT);

            (string label, string iconName, Action act)[] bNavs =
            {
                ("MÁY BAY", "Icon_Hangar", () => { editingPlane = false; SetStep(MenuStep.Aircraft); }),
                ("KHO ĐỒ", "Icon_Bag", OpenInventoryModal),
                ("XẾP HẠNG", "Icon_Rank", () => ShowLobbyModal("BẢNG XẾP HẠNG", "<b>Mùa 1 — Không chiến 3v3</b>\n1. SaoBang99 — 1,820 RP\n2. CuDemPRO — 1,740 RP\n3. " + NetGame.PlayerName + " — " + (AuthClient.CurrentProfile != null ? AuthClient.CurrentProfile.rp.ToString("N0") : "1,000") + " RP", "ĐÓNG", () => lobbyModal.gameObject.SetActive(false)))
            };
            for (int i = 0; i < bNavs.Length; i++)
            {
                var bb = Img(lobbyHubScreen, br, new Vector2(-324 + i * 150, 18), new Vector2(142, 74), hudDark);
                bb.raycastTarget = true;
                int k = i;
                bb.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx.PlayUI(Sfx.Click); bNavs[k].act(); });
                var bSp = LoadUIIcon(bNavs[i].iconName);
                if (bSp)
                {
                    var bi = Img(bb.transform, Top, new Vector2(0, -6), new Vector2(40, 40), Color.white);
                    bi.sprite = bSp; bi.preserveAspect = true;
                }
                var bt = Txt(bb.transform, Bottom, new Vector2(0, 5), new Vector2(138, 24), bNavs[i].label, 15, Color.white, TextAnchor.MiddleCenter, true); NoShadow(bt);
            }

            // --- MODAL THÔNG TIN CHUNG ---
            lobbyModal = Full("LobbyModal", lobbyHubScreen);
            var mDim = lobbyModal.gameObject.AddComponent<Image>(); mDim.color = new Color(0, 0, 0, .62f); mDim.raycastTarget = true;
            lobbyModal.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx.PlayUI(Sfx.Click); lobbyModal.gameObject.SetActive(false); });
            var mEdge = Img(lobbyModal, Mid, Vector2.zero, new Vector2(560, 360), new Color(.58f, .64f, .96f, .52f)); mEdge.raycastTarget = true;
            var mBox = Img(mEdge.transform, Mid, Vector2.zero, new Vector2(556, 356), Ink).transform;
            lobbyModalTitle = Txt(mBox, Top, new Vector2(0, -28), new Vector2(500, 44), "", 30, Gold, TextAnchor.MiddleCenter, true); NoShadow(lobbyModalTitle);
            lobbyModalBody = Txt(mBox, Mid, new Vector2(0, 10), new Vector2(490, 176), "", 19, Color.white, TextAnchor.MiddleCenter); NoShadow(lobbyModalBody);
            var mAct = BtnSmall(mBox, Bottom, new Vector2(0, 28), new Vector2(260, 56), "ĐÓNG", new Color(.98f, .48f, .08f), () => lobbyModalAction?.Invoke(), 19);
            lobbyModalActionTxt = mAct.GetComponentInChildren<Text>(); NoShadow(lobbyModalActionTxt); lobbyModalActionTxt.color = Ink;
            lobbyModal.gameObject.SetActive(false);

            RefreshLobbyHub();
        }

        BuildingHotspot AddBuilding(string titleTxt, string idleBadge, string hoverBadge, string outlinePath,
            Vector2 signPos, Vector2 hitPos, Vector2 hitSize,
            Color baseCol, Color hoverCol, Color badgeBg, Color badgeFg,
            Vector2 pillSize, int fontSize, float phase, Action onClick)
        {
            // Viền sáng khớp chính xác pixel-for-pixel với ảnh nền 16:9 SkyBase.jpg (chỉ hiện khi hover)
            var outGo = Full("Outline_" + titleTxt, lobbyHubScreen);
            outGo.SetSiblingIndex(1);
            var outImg = outGo.gameObject.AddComponent<Image>();
            outImg.sprite = LoadLobbySprite(outlinePath);
            outImg.type = Image.Type.Simple;
            outImg.preserveAspect = false;
            outImg.color = new Color(1, 1, 1, 0);
            outImg.raycastTarget = false;

            // Hitbox vô hình ôm khít kích thước công trình
            var hitGo = Rect("Hit_" + titleTxt, lobbyHubScreen, Mid, hitPos, hitSize);
            var hitImg = hitGo.gameObject.AddComponent<Image>();
            hitImg.color = new Color(0, 0, 0, 0); hitImg.raycastTarget = true;

            // Bảng tên nổi phía trên công trình
            var sign = Rect("Sign_" + titleTxt, lobbyHubScreen, Mid, signPos, new Vector2(pillSize.x + 20, pillSize.y + 42));
            var badge = Img(sign, Top, Vector2.zero, new Vector2(Mathf.Max(pillSize.x - 16, 166), 24), badgeBg);
            var bt = Txt(badge.transform, Mid, Vector2.zero, new Vector2(Mathf.Max(pillSize.x - 20, 160), 22), idleBadge, 12, badgeFg, TextAnchor.MiddleCenter, true); NoShadow(bt);

            var pBorder = Img(sign, Mid, new Vector2(0, -4), pillSize + Vector2.one * 5, new Color(1, 1, 1, .82f));
            var pBg = Img(pBorder.transform, Mid, Vector2.zero, pillSize, baseCol);
            var pt = Txt(pBg.transform, Mid, Vector2.zero, pillSize - new Vector2(12, 0), titleTxt, fontSize, Color.white, TextAnchor.MiddleCenter, true);
            pt.GetComponent<Shadow>().effectColor = new Color(0, 0, 0, .55f);

            var tip = Img(sign, Bottom, new Vector2(0, 4), new Vector2(12, 12), Color.white);
            Flat(tip); tip.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);

            // Vùng bắt chuột riêng phủ cả biển tên để hover vào biển tên hoặc thân công trình đều mượt mà
            var signHit = sign.gameObject.AddComponent<Image>();
            signHit.color = new Color(0, 0, 0, 0); signHit.raycastTarget = true;

            var hs = hitGo.gameObject.AddComponent<BuildingHotspot>();
            hs.signRoot = sign; hs.outline = outImg; hs.pillBorder = pBorder; hs.pillBg = pBg;
            hs.badgeText = bt; hs.idleBadge = idleBadge; hs.hoverBadge = hoverBadge;
            hs.baseColor = baseCol; hs.hoverColor = hoverCol; hs.phase = phase; hs.onClick = onClick;
            hs.Init();
            sign.gameObject.AddComponent<BuildingHotspotProxy>().target = hs;
            // Đưa hitbox vô hình lên trên sign để hover vào cả công trình lẫn biển tên đều ăn hiệu ứng mượt.
            hitGo.SetAsLastSibling();
            sign.SetAsLastSibling();
            return hs;
        }

        Text MakeLobbyBar(Transform parent, Vector2 pos, string lbl, float ratio, Color col, string val, string iconName = null)
        {
            var sp = !string.IsNullOrEmpty(iconName) ? LoadUIIcon(iconName) : null;
            if (sp)
            {
                var ic = Img(parent, new Vector2(0, 1), pos + new Vector2(2, 1), new Vector2(18, 18), Color.white);
                ic.sprite = sp; ic.preserveAspect = true;
            }
            else
            {
                var lt = Txt(parent, new Vector2(0, 1), pos, new Vector2(36, 18), lbl, 13, Dim, TextAnchor.MiddleLeft, true); NoShadow(lt);
            }
            var track = Img(parent, new Vector2(0, 1), pos + new Vector2(38, -4), new Vector2(134, 9), new Color(0, 0, 0, .48f));
            var fill = Img(track.transform, Vector2.zero, Vector2.zero, Vector2.zero, col);
            Flat(fill); fill.rectTransform.anchorMax = new Vector2(ratio, 1);
            var vt = Txt(parent, new Vector2(0, 1), pos + new Vector2(178, 1), new Vector2(74, 18), val, 13, Color.white, TextAnchor.MiddleLeft, true); NoShadow(vt);
            return vt;
        }

        Text MakeCurrencyPill(Vector2 pos, string iconName, string val)
        {
            var pill = Img(lobbyHubScreen, new Vector2(1, 1), pos, new Vector2(184, 44), new Color(.055f, .095f, .205f, .86f));
            var sp = LoadUIIcon(iconName);
            if (sp)
            {
                var ic = Img(pill.transform, new Vector2(0, .5f), new Vector2(8, 0), new Vector2(34, 34), Color.white);
                ic.sprite = sp; ic.preserveAspect = true;
            }
            var vt = Txt(pill.transform, Mid, new Vector2(4, 0), new Vector2(106, 32), val, 17, Color.white, TextAnchor.MiddleCenter, true); NoShadow(vt);
            var plus = Img(pill.transform, new Vector2(1, .5f), new Vector2(-8, 0), new Vector2(26, 26), new Color(.14f, .72f, .36f));
            var pt = Txt(plus.transform, Mid, Vector2.zero, new Vector2(24, 24), "+", 18, Color.white, TextAnchor.MiddleCenter, true); NoShadow(pt);
            return vt;
        }

        void SendLobbyChat(string text)
        {
            text = (text ?? "").Replace("<", "").Replace(">", "").Trim();
            if (text == "") return;
            chatLog.Add($"<color=#FBBF24><b>{NetGame.PlayerName}:</b></color> {text}");
            while (chatLog.Count > 3) chatLog.RemoveAt(0);
            if (lobbyChatBody) lobbyChatBody.text = string.Join("\n", chatLog);
            if (lobbyChatInput) { lobbyChatInput.text = ""; lobbyChatInput.ActivateInputField(); }
        }

        void OpenFactoryModal()
        {
            if (factoryReady)
                ShowLobbyModal("NHÀ MÁY NĂNG LƯỢNG", "Sản lượng tích lũy sẵn sàng thu hoạch:\n\n<b>◈ +1,240 Hợp kim</b>\n<b>⚡ +15 Nhiên liệu</b>", "THU HOẠCH", CollectFactory);
            else
                ShowLobbyModal("NHÀ MÁY NĂNG LƯỢNG", "Nhà máy đang tiếp tục sản xuất.\n\nĐã thu hoạch đợt này — quay lại sau để nhận thêm tài nguyên!", "ĐÓNG", () => lobbyModal.gameObject.SetActive(false));
        }

        void CollectFactory()
        {
            if (factoryReady)
            {
                factoryReady = false;
                playerGold += 1240;
                playerEnergy = Mathf.Min(120, playerEnergy + 15);
                if (factorySpot != null)
                {
                    factorySpot.idleBadge = "ĐANG SẢN XUẤT";
                    factorySpot.hoverBadge = "▸ XEM NHÀ MÁY";
                    if (factorySpot.badgeText) factorySpot.badgeText.text = factorySpot.idleBadge;
                }
                RefreshLobbyHub();
            }
            lobbyModal.gameObject.SetActive(false);
        }

        void ShowLobbyModal(string titleTxt, string bodyTxt, string btnTxt, Action onAction)
        {
            if (!lobbyModal) return;
            lobbyModalTitle.text = titleTxt;
            lobbyModalBody.text = bodyTxt;
            lobbyModalActionTxt.text = btnTxt;
            lobbyModalAction = onAction;
            lobbyModal.gameObject.SetActive(true);
        }

        void OpenInventoryModal()
        {
            if (AuthClient.LoggedIn && AuthClient.Inventory != null && AuthClient.Inventory.Length > 0)
            {
                int Sum(string prefix)
                {
                    int total=0;
                    foreach(var it in AuthClient.Inventory)
                        if(it!=null && it.itemId.StartsWith(prefix,System.StringComparison.Ordinal))total+=it.qty;
                    return total;
                }
                int shards=Sum("shard_");
                foreach(var plane in AuthClient.OwnedAircrafts)shards+=plane.shards;
                var body=$"Phi cơ   {AuthClient.OwnedAircrafts.Length}     •     Bản phụ   {Sum("copy_")}     •     Mảnh   {shards}\n"+
                    $"Vé thường   {Sum("ticket_std")}     •     Vé siêu hạn   {Sum("ticket_lim")}\n"+
                    $"Động cơ   {Sum("engine_")-Sum("engine_part")}     •     Giáp   {Sum("armor_")}     •     Vũ khí   {Sum("weapon_")}\n"+
                    $"Đá vai trò   {Sum("stone")}     •     Hòm tiếp tế   {Chests}";
                ShowLobbyModal("KHO ĐỒ & PHI CƠ",body,"MỞ XƯỞNG",()=>{lobbyModal.gameObject.SetActive(false);SetStep(MenuStep.Workshop);});
            }
            else
            {
                ShowLobbyModal("KHO ĐỒ", "Đăng nhập để đồng bộ túi đồ, vé quay và mảnh chiến cơ từ server MongoDB.", "ĐÓNG", () => lobbyModal.gameObject.SetActive(false));
            }
        }

        void RefreshLobbyHub()
        {
            if (AuthClient.LoggedIn && AuthClient.CurrentProfile != null)
            {
                playerGold = AuthClient.CurrentProfile.gold;
                playerGem = AuthClient.CurrentProfile.gem;
                playerEnergy = AuthClient.CurrentProfile.energy;
                if (lobbyLevelTxt) lobbyLevelTxt.text = "LV." + Mathf.Max(1, AuthClient.CurrentProfile.level);
            }
            var pname = (NetGame.PlayerName ?? "").Trim();
            if (lobbyNameTxt) lobbyNameTxt.text = pname;
            if (lobbyAvatarTxt) lobbyAvatarTxt.text = pname.Length > 0 ? pname.Substring(0, 1).ToUpperInvariant() : "P";
            if (lobbyGoldTxt) lobbyGoldTxt.text = playerGold.ToString("N0");
            if (lobbyGemTxt) lobbyGemTxt.text = playerGem.ToString("N0");
            if (lobbyEnergyTxt) lobbyEnergyTxt.text = $"{playerEnergy}/120";
            if (mm && mm.config && mm.config.planes != null && mm.config.planes.Length > 0)
            {
                var p = mm.config.planes[Mathf.Clamp(MatchManager.Selected, 0, mm.config.planes.Length - 1)];
                if (lobbyJetIcon) lobbyJetIcon.sprite = p.icon;
                if (lobbyJetLabel) lobbyJetLabel.text = p.title;
            }
        }
    }
}
