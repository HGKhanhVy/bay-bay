using System;
using UnityEngine;
using UnityEngine.UI;

namespace BayBay
{
    /// Cổng Đăng nhập / Đăng ký / Vào chế độ luyện tập — gói gọn 100% trong 1 khung màn hình 1920x1080.
    public partial class HUD
    {
        static bool hubEntered;
        static Sprite authBackdropSprite;
        RectTransform authScreen, loginPane, regPane;
        Image authTabLoginBg, authTabRegBg, rememberCheckBg;
        Text authMsg, accountBtnTxt, loginPassEyeTxt, regPassEyeTxt;
        InputField loginUserInput, loginPassInput, regNameInput, regEmailInput, regPassInput, regConfirmInput;
        Button loginSubmitBtn, regSubmitBtn;
        GameObject authRememberMark, authBackdropGo;
        bool authBusy, authIsRegister, showLoginPass, showRegPass;

        static bool ShouldBypassAuth()
        {
            if (hubEntered || AuthClient.LoggedIn || AuthClient.PracticeMode || NetGame.I.Joined) return true;
            var args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-autotest") >= 0 || Array.IndexOf(args,"-summonTest")>=0) return true;
            var url = Application.absoluteURL ?? "";
            if (url.Contains("phong=") || url.Contains("vienchinh")) return true;
            return false;
        }

        /// Nền chuyển sắc mượt (trong suốt bên trái, tối dần sang phải và mép dưới) — không có vệt cắt cứng.
        static Sprite MakeAuthBackdrop()
        {
            if (authBackdropSprite) return authBackdropSprite;
            const int w = 256, h = 144;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                float bottomFade = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.42f, 0f, ny)) * .62f;
                float topFade = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.78f, 1f, ny)) * .28f;
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1);
                    float rightFade = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.34f, .86f, nx)) * .80f;
                    float a = 1 - (1 - rightFade) * (1 - bottomFade) * (1 - topFade);
                    t.SetPixel(x, y, new Color(.032f, .044f, .102f, a));
                }
            }
            t.Apply();
            return authBackdropSprite = Sprite.Create(t, new Rect(0, 0, w, h), Mid);
        }

        static void NoShadow(Text t) { var sh = t.GetComponent<Shadow>(); if (sh) sh.enabled = false; }

        InputField AuthField(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string hint, int fs, int limit, bool password = false, float rightPad = 18)
        {
            var bg = Img(parent, anchor, pos, size, new Color(.025f, .036f, .084f, .96f));
            bg.raycastTarget = true;
            var f = bg.gameObject.AddComponent<InputField>();
            var t = Txt(bg.transform, Mid, Vector2.zero, Vector2.zero, "", fs, Color.white, TextAnchor.MiddleLeft, false, false);
            t.supportRichText = false; NoShadow(t);
            t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = new Vector2(18, 4); t.rectTransform.offsetMax = new Vector2(-rightPad, -4);
            var h = Txt(bg.transform, Mid, Vector2.zero, Vector2.zero, hint, fs - 1, new Color(.64f, .71f, .86f, .44f), TextAnchor.MiddleLeft, false, false);
            NoShadow(h);
            h.rectTransform.anchorMin = Vector2.zero; h.rectTransform.anchorMax = Vector2.one;
            h.rectTransform.offsetMin = new Vector2(18, 4); h.rectTransform.offsetMax = new Vector2(-rightPad, -4);
            f.textComponent = t; f.placeholder = h; f.characterLimit = limit;
            f.caretWidth = 2; f.customCaretColor = true; f.caretColor = new Color(.35f, .82f, 1);
            if (password) f.contentType = InputField.ContentType.Password;
            return f;
        }

        void BuildAuth()
        {
            var tl = new Vector2(0, 1); var tr = new Vector2(1, 1);
            var bl = Vector2.zero;
            var orange = new Color(.98f, .48f, .08f);
            var cyan = new Color(.28f, .83f, 1f);
            var cardFill = new Color(.047f, .067f, .14f, .93f);
            var cardEdge = new Color(.36f, .46f, .72f, .42f);
            var fieldBorder = new Color(.34f, .42f, .66f, .35f);

            authScreen = Full("AuthScreen", layout);

            // Gradient mượt bám khít từ mép trái tới mép phải cửa sổ (không bao giờ có vệt cắt cứng)
            var shadeWrap = Full("AuthShade", menu);
            shadeWrap.SetSiblingIndex(1);
            var shadeImg = shadeWrap.gameObject.AddComponent<Image>();
            shadeImg.sprite = MakeAuthBackdrop(); shadeImg.type = Image.Type.Simple; shadeImg.raycastTarget = false;
            authBackdropGo = shadeWrap.gameObject;

            // Logo góc trên trái
            var logo = Rect("AuthLogo", authScreen, tl, new Vector2(72, -46), new Vector2(320, 62));
            for (int i = 0; i < 3; i++)
            {
                var st = Img(logo, new Vector2(0, .5f), new Vector2(i * 18, 0), new Vector2(12, 26 + 8 * i), i == 2 ? Color.white : orange);
                Flat(st); st.gameObject.AddComponent<Slant>().skew = .32f;
            }
            Txt(logo, new Vector2(0, .5f), new Vector2(74, 0), new Vector2(240, 60), "<i>BAY BAY</i>", 44, Color.white, TextAnchor.MiddleLeft, true);

            // Khẩu hiệu gọn góc dưới trái
            var cap = Rect("AuthHeroCopy", authScreen, bl, new Vector2(72, 62), new Vector2(880, 206));
            var eye = Txt(cap, tl, new Vector2(0, 0), new Vector2(600, 24), "CỔNG ĐĂNG NHẬP  •  SKY ARENA", 15, Gold, TextAnchor.MiddleLeft, true);
            NoShadow(eye);
            Txt(cap, tl, new Vector2(0, -28), new Vector2(860, 60), "Làm chủ bầu trời hẻm núi", 50, Color.white, TextAnchor.MiddleLeft, true);
            var sub = Txt(cap, tl, new Vector2(0, -94), new Vector2(780, 56), "Đăng nhập để lưu hồ sơ phi công và chơi trực tuyến — hoặc vào thẳng Chế độ Luyện tập với bot.", 20, new Color(.84f, .88f, .96f, .9f), TextAnchor.UpperLeft);
            NoShadow(sub);

            string[] chips = { "Đông Nam Á", "11 Máy bay", "3 Chế độ chơi" };
            for (int i = 0; i < chips.Length; i++)
            {
                var chip = Img(cap, bl, new Vector2(i * 172, 0), new Vector2(160, 34), new Color(.04f, .06f, .13f, .76f));
                var ct = Txt(chip.transform, Mid, Vector2.zero, new Vector2(150, 30), chips[i], 14, Color.white, TextAnchor.MiddleCenter, true);
                NoShadow(ct);
            }

            // Thẻ Đăng nhập / Đăng ký sắc nét, đồng bộ tông Ink/Slate của ModeMenu (580 x 844, nằm trọn trong 1080px)
            var cardBorder = Img(authScreen, new Vector2(1, .5f), new Vector2(-92, 0), new Vector2(582, 846), cardEdge);
            var card = Img(cardBorder.transform, Mid, Vector2.zero, new Vector2(578, 842), cardFill).transform;

            // Thanh nhấn màu mảnh nằm gọn bên trong mép trên (không tràn ra ngoài góc bo)
            var topAccent = Img(card, Top, new Vector2(0, -1), new Vector2(536, 3), orange); Flat(topAccent);

            // Tab chuyển Đăng nhập | Đăng ký
            var tabWrap = Img(card, Top, new Vector2(0, -32), new Vector2(490, 58), new Color(.025f, .035f, .08f, .95f));
            var tLogin = BtnSmall(tabWrap.transform, new Vector2(0, .5f), new Vector2(5, 0), new Vector2(236, 48), "ĐĂNG NHẬP", orange, () => SetAuthTab(false), 18);
            var tReg = BtnSmall(tabWrap.transform, new Vector2(1, .5f), new Vector2(-5, 0), new Vector2(236, 48), "ĐĂNG KÝ", Color.clear, () => SetAuthTab(true), 18);
            authTabLoginBg = tLogin.GetComponent<Image>(); authTabRegBg = tReg.GetComponent<Image>();
            NoShadow(tLogin.GetComponentInChildren<Text>()); NoShadow(tReg.GetComponentInChildren<Text>());

            // --- PANEL ĐĂNG NHẬP ---
            loginPane = Rect("LoginPane", card, Top, new Vector2(0, -116), new Vector2(490, 494));
            var lTitle = Txt(loginPane, tl, new Vector2(0, 0), new Vector2(490, 42), "Chào mừng trở lại", 34, Color.white, TextAnchor.MiddleLeft, true); NoShadow(lTitle);
            var lSub = Txt(loginPane, tl, new Vector2(0, -46), new Vector2(490, 26), "Nhập tài khoản phi công để tiếp tục chiến đấu", 17, Dim, TextAnchor.MiddleLeft); NoShadow(lSub);

            var luLbl = Txt(loginPane, tl, new Vector2(0, -98), new Vector2(490, 24), "Email hoặc tên đăng nhập", 15, new Color(.88f, .91f, .98f), TextAnchor.MiddleLeft, true); NoShadow(luLbl);
            var luEdge = Img(loginPane, tl, new Vector2(0, -126), new Vector2(490, 58), fieldBorder);
            loginUserInput = AuthField(luEdge.transform, Mid, Vector2.zero, new Vector2(486, 54), "phicong@baybay.vn", 19, 120);

            var lpLbl = Txt(loginPane, tl, new Vector2(0, -206), new Vector2(490, 24), "Mật khẩu", 15, new Color(.88f, .91f, .98f), TextAnchor.MiddleLeft, true); NoShadow(lpLbl);
            var lpEdge = Img(loginPane, tl, new Vector2(0, -234), new Vector2(490, 58), fieldBorder);
            loginPassInput = AuthField(lpEdge.transform, Mid, Vector2.zero, new Vector2(486, 54), "Nhập mật khẩu", 19, 128, true, 78);
            loginPassInput.onSubmit.AddListener(_ => SubmitLogin());
            var lEye = BtnSmall(lpEdge.transform, new Vector2(1, .5f), new Vector2(-12, 0), new Vector2(58, 36), "Hiện", new Color(.14f, .19f, .33f, .9f), ToggleLoginPass, 14);
            loginPassEyeTxt = lEye.GetComponentInChildren<Text>(); NoShadow(loginPassEyeTxt);

            // Ghi nhớ đăng nhập
            var remRow = Rect("Remember", loginPane, tl, new Vector2(0, -310), new Vector2(300, 32));
            rememberCheckBg = Img(remRow, new Vector2(0, .5f), Vector2.zero, new Vector2(22, 22), AuthClient.Remember ? orange : Slate);
            rememberCheckBg.raycastTarget = true;
            authRememberMark = Txt(rememberCheckBg.transform, Mid, Vector2.zero, new Vector2(20, 20), "✓", 14, Color.white, TextAnchor.MiddleCenter, true).gameObject;
            NoShadow(authRememberMark.GetComponent<Text>());
            authRememberMark.SetActive(AuthClient.Remember);
            rememberCheckBg.gameObject.AddComponent<Button>().onClick.AddListener(ToggleRemember);
            var remLbl = Txt(remRow, new Vector2(0, .5f), new Vector2(34, 0), new Vector2(250, 28), "Ghi nhớ đăng nhập", 16, Dim, TextAnchor.MiddleLeft); NoShadow(remLbl);

            loginSubmitBtn = BtnSmall(loginPane, tl, new Vector2(0, -364), new Vector2(490, 64), "▶   ĐĂNG NHẬP", orange, SubmitLogin, 21);
            NoShadow(loginSubmitBtn.GetComponentInChildren<Text>()); loginSubmitBtn.GetComponentInChildren<Text>().color = Ink;
            var switchReg = BtnSmall(loginPane, tl, new Vector2(0, -444), new Vector2(490, 36), "Chưa có tài khoản?  Đăng ký ngay", Color.clear, () => SetAuthTab(true), 16);
            var srTxt = switchReg.GetComponentInChildren<Text>(); srTxt.color = Gold; NoShadow(srTxt);

            // --- PANEL ĐĂNG KÝ ---
            regPane = Rect("RegisterPane", card, Top, new Vector2(0, -110), new Vector2(490, 504));
            var rTitle = Txt(regPane, tl, new Vector2(0, 0), new Vector2(490, 38), "Tạo tài khoản mới", 31, Color.white, TextAnchor.MiddleLeft, true); NoShadow(rTitle);
            var rSub = Txt(regPane, tl, new Vector2(0, -40), new Vector2(490, 22), "Hoàn tất nhanh để lưu tên và chơi trực tuyến", 16, Dim, TextAnchor.MiddleLeft); NoShadow(rSub);

            var rnLbl = Txt(regPane, tl, new Vector2(0, -76), new Vector2(320, 22), "Tên phi công", 15, new Color(.88f, .91f, .98f), TextAnchor.MiddleLeft, true); NoShadow(rnLbl);
            var rnHint = Txt(regPane, tr, new Vector2(0, -76), new Vector2(180, 22), "3–14 ký tự", 14, Dim, TextAnchor.MiddleRight); NoShadow(rnHint);
            var rnEdge = Img(regPane, tl, new Vector2(0, -100), new Vector2(490, 48), fieldBorder);
            regNameInput = AuthField(rnEdge.transform, Mid, Vector2.zero, new Vector2(486, 44), "PhiCongVN", 18, 14);

            var reLbl = Txt(regPane, tl, new Vector2(0, -158), new Vector2(490, 22), "Email", 15, new Color(.88f, .91f, .98f), TextAnchor.MiddleLeft, true); NoShadow(reLbl);
            var reEdge = Img(regPane, tl, new Vector2(0, -182), new Vector2(490, 48), fieldBorder);
            regEmailInput = AuthField(reEdge.transform, Mid, Vector2.zero, new Vector2(486, 44), "phicong@baybay.vn", 18, 120);

            var rpLbl = Txt(regPane, tl, new Vector2(0, -240), new Vector2(320, 22), "Mật khẩu", 15, new Color(.88f, .91f, .98f), TextAnchor.MiddleLeft, true); NoShadow(rpLbl);
            var rpHint = Txt(regPane, tr, new Vector2(0, -240), new Vector2(180, 22), "Tối thiểu 6 ký tự", 14, Dim, TextAnchor.MiddleRight); NoShadow(rpHint);
            var rpEdge = Img(regPane, tl, new Vector2(0, -264), new Vector2(490, 48), fieldBorder);
            regPassInput = AuthField(rpEdge.transform, Mid, Vector2.zero, new Vector2(486, 44), "Tối thiểu 6 ký tự", 18, 128, true, 78);
            var rEye = BtnSmall(rpEdge.transform, new Vector2(1, .5f), new Vector2(-10, 0), new Vector2(56, 32), "Hiện", new Color(.14f, .19f, .33f, .9f), ToggleRegPass, 13);
            regPassEyeTxt = rEye.GetComponentInChildren<Text>(); NoShadow(regPassEyeTxt);

            var rcLbl = Txt(regPane, tl, new Vector2(0, -322), new Vector2(490, 22), "Xác nhận mật khẩu", 15, new Color(.88f, .91f, .98f), TextAnchor.MiddleLeft, true); NoShadow(rcLbl);
            var rcEdge = Img(regPane, tl, new Vector2(0, -346), new Vector2(490, 48), fieldBorder);
            regConfirmInput = AuthField(rcEdge.transform, Mid, Vector2.zero, new Vector2(486, 44), "Nhập lại mật khẩu", 18, 128, true);
            regConfirmInput.onSubmit.AddListener(_ => SubmitRegister());

            regSubmitBtn = BtnSmall(regPane, tl, new Vector2(0, -410), new Vector2(490, 56), "TẠO TÀI KHOẢN", orange, SubmitRegister, 20);
            NoShadow(regSubmitBtn.GetComponentInChildren<Text>()); regSubmitBtn.GetComponentInChildren<Text>().color = Ink;
            var switchLog = BtnSmall(regPane, tl, new Vector2(0, -474), new Vector2(490, 30), "Đã có tài khoản?  Đăng nhập", Color.clear, () => SetAuthTab(false), 15);
            var slTxt = switchLog.GetComponentInChildren<Text>(); slTxt.color = cyan; NoShadow(slTxt);

            // --- THÔNG BÁO + CHIA DÒNG + NÚT CHẾ ĐỘ LUYỆN TẬP ---
            authMsg = Txt(card, Bottom, new Vector2(0, 158), new Vector2(490, 42), "", 15, Gold, TextAnchor.MiddleCenter, true);
            NoShadow(authMsg);

            var divL = Img(card, Bottom, new Vector2(-150, 132), new Vector2(180, 1), new Color(1, 1, 1, .16f)); Flat(divL);
            var orLbl = Txt(card, Bottom, new Vector2(0, 122), new Vector2(96, 22), "HOẶC", 12, new Color(.66f, .72f, .86f, .78f), TextAnchor.MiddleCenter, true); NoShadow(orLbl);
            var divR = Img(card, Bottom, new Vector2(150, 132), new Vector2(180, 1), new Color(1, 1, 1, .16f)); Flat(divR);

            var prBorder = Img(card, Bottom, new Vector2(0, 34), new Vector2(490, 74), new Color(cyan.r, cyan.g, cyan.b, .58f));
            prBorder.raycastTarget = true;
            prBorder.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx.PlayUI(Sfx.Click); EnterPracticeMode(); });
            var prInner = Img(prBorder.transform, Mid, Vector2.zero, new Vector2(486, 70), new Color(.08f, .12f, .25f, .96f));
            var prT = Txt(prInner.transform, tl, new Vector2(22, -12), new Vector2(390, 26), "VÀO CHẾ ĐỘ LUYỆN TẬP", 18, Color.white, TextAnchor.MiddleLeft, true); NoShadow(prT);
            var prS = Txt(prInner.transform, tl, new Vector2(22, -39), new Vector2(390, 22), "Chơi ngay với bot  •  Không cần tài khoản", 14, new Color(.66f, .86f, 1f), TextAnchor.MiddleLeft); NoShadow(prS);
            var prA = Txt(prInner.transform, new Vector2(1, .5f), new Vector2(-22, 0), new Vector2(32, 32), "▸", 26, cyan, TextAnchor.MiddleCenter, true); NoShadow(prA);

            SetAuthTab(false);

            if (!ShouldBypassAuth() && AuthClient.Remember && !string.IsNullOrEmpty(AuthClient.SavedToken))
            {
                SetAuthMsg("Đang kiểm tra phiên đăng nhập...", Gold);
                StartCoroutine(AuthClient.CheckSession(ok =>
                {
                    if (!this || !menu) return;
                    if (ok) EnterHubFromAuth();
                    else SetAuthMsg("", Gold);
                }));
            }
        }

        void SetAuthTab(bool register)
        {
            authIsRegister = register;
            if (loginPane) loginPane.gameObject.SetActive(!register);
            if (regPane) regPane.gameObject.SetActive(register);
            if (authTabLoginBg)
            {
                authTabLoginBg.color = !register ? new Color(.98f, .48f, .08f) : Color.clear;
                var lt = authTabLoginBg.GetComponentInChildren<Text>(); if (lt) lt.color = !register ? Ink : Dim;
            }
            if (authTabRegBg)
            {
                authTabRegBg.color = register ? new Color(.22f, .68f, .98f) : Color.clear;
                var rt = authTabRegBg.GetComponentInChildren<Text>(); if (rt) rt.color = register ? Ink : Dim;
            }
            SetAuthMsg("", Gold);
        }

        void ToggleRemember()
        {
            AuthClient.Remember = !AuthClient.Remember;
            if (rememberCheckBg) rememberCheckBg.color = AuthClient.Remember ? new Color(.98f, .48f, .08f) : Slate;
            if (authRememberMark) authRememberMark.SetActive(AuthClient.Remember);
        }

        void ToggleLoginPass()
        {
            showLoginPass = !showLoginPass;
            loginPassInput.contentType = showLoginPass ? InputField.ContentType.Standard : InputField.ContentType.Password;
            loginPassInput.ForceLabelUpdate();
            loginPassEyeTxt.text = showLoginPass ? "Ẩn" : "Hiện";
        }

        void ToggleRegPass()
        {
            showRegPass = !showRegPass;
            var mode = showRegPass ? InputField.ContentType.Standard : InputField.ContentType.Password;
            regPassInput.contentType = mode; regConfirmInput.contentType = mode;
            regPassInput.ForceLabelUpdate(); regConfirmInput.ForceLabelUpdate();
            regPassEyeTxt.text = showRegPass ? "Ẩn" : "Hiện";
        }

        void SetAuthMsg(string msg, Color col)
        {
            if (!authMsg) return;
            authMsg.text = msg;
            authMsg.color = col;
        }

        void SetAuthBusy(bool busy)
        {
            authBusy = busy;
            if (loginSubmitBtn) loginSubmitBtn.interactable = !busy;
            if (regSubmitBtn) regSubmitBtn.interactable = !busy;
        }

        void SubmitLogin()
        {
            if (authBusy) return;
            string u = loginUserInput.text.Trim();
            string p = loginPassInput.text;
            if (u == "" || p == "") { SetAuthMsg("Vui lòng nhập email/tên đăng nhập và mật khẩu.", new Color(1f, .45f, .42f)); return; }
            SetAuthBusy(true);
            SetAuthMsg("Đang đăng nhập...", Gold);
            StartCoroutine(AuthClient.Login(u, p, (ok, msg) =>
            {
                if (!this || !menu) return;
                SetAuthBusy(false);
                if (!ok) { SetAuthMsg(msg, new Color(1f, .45f, .42f)); return; }
                EnterHubFromAuth();
            }));
        }

        void SubmitRegister()
        {
            if (authBusy) return;
            string name = regNameInput.text.Trim();
            string email = regEmailInput.text.Trim();
            string pass = regPassInput.text;
            string confirm = regConfirmInput.text;
            if (name.Length < 3 || name.Length > 14) { SetAuthMsg("Tên phi công phải từ 3 đến 14 ký tự.", new Color(1f, .45f, .42f)); return; }
            if (email == "" || !email.Contains("@")) { SetAuthMsg("Email không hợp lệ.", new Color(1f, .45f, .42f)); return; }
            if (pass.Length < 6) { SetAuthMsg("Mật khẩu phải có ít nhất 6 ký tự.", new Color(1f, .45f, .42f)); return; }
            if (pass != confirm) { SetAuthMsg("Mật khẩu xác nhận không khớp.", new Color(1f, .45f, .42f)); return; }
            SetAuthBusy(true);
            SetAuthMsg("Đang tạo tài khoản...", Gold);
            StartCoroutine(AuthClient.Register(name, email, pass, (ok, msg) =>
            {
                if (!this || !menu) return;
                SetAuthBusy(false);
                if (!ok) { SetAuthMsg(msg, new Color(1f, .45f, .42f)); return; }
                EnterHubFromAuth();
            }));
        }

        void EnterPracticeMode()
        {
            if(authBusy || AuthClient.LoggedIn)return;
            AircraftCatalogSync.ApplyOffline(mm.config);
            AuthClient.PracticeMode = true;
            EnterHubFromAuth();
        }

        void EnterHubFromAuth()
        {
            hubEntered = true;
            if (pilotInput) pilotInput.text = NetGame.PlayerName;
            RefreshAccountButton();
            RefreshLobbyHub();
            if (NetGame.I.Joined) SetStep(MenuStep.Room);
            else if (AuthClient.LoggedIn)
            {
                authBusy=true;
                SetAuthMsg("Đang tải kho phi cơ...",Gold);
                StartCoroutine(AuthClient.FetchBootstrap((ok, err) =>
                {
                    if(!this || !menu)return;
                    authBusy=false;
                    if(!ok){
                        AuthClient.ClearSession();
                        OpenAuthScreen();
                        SetAuthMsg(err,Color.red); return;
                    }
                    ApplyServerBootstrapToUI();
                    int slot=System.Array.FindIndex(mm.config.planes,p=>p.name==AuthClient.CurrentProfile.selectedAircraftId && AuthClient.Owns(p.name));
                    if(slot<0)slot=System.Array.FindIndex(mm.config.planes,p=>AuthClient.Owns(p.name));
                    if(slot>=0)Pick(slot);
                    SetStep(MenuStep.LobbyHub);
                }));
            }
            else SetStep(MenuStep.Modes);
            if (!NetGame.I.Joined && !AuthClient.LoggedIn) JoinFromLink();
        }

        void OpenAuthScreen()
        {
            if (NetGame.I.Joined) return;
            hubEntered = false;
            SetAuthMsg("", Gold);
            SetStep(MenuStep.Auth);
        }

        void RefreshAccountButton()
        {
            if (!accountBtnTxt) return;
            accountBtnTxt.text = AuthClient.LoggedIn ? (step == MenuStep.Modes ? "Đảo nổi" : "Đăng xuất") : "Đăng nhập";
        }

        void OnAccountButton()
        {
            if (AuthClient.LoggedIn)
            {
                if (step == MenuStep.Modes) { SetStep(MenuStep.LobbyHub); return; }
                StartCoroutine(AuthClient.Logout(() =>
                {
                    if (!this || !menu) return;
                    RefreshAccountButton();
                    OpenAuthScreen();
                }));
            }
            else OpenAuthScreen();
        }
    }
}
