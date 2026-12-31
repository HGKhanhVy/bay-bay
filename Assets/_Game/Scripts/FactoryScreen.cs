using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BayBay
{
    /// Hiệu ứng bay lơ lửng mượt cho phi cơ trên bệ phóng; khi click vào sẽ cất cánh bay 1 vòng ngoạn mục rồi đáp lại.
    public class FactoryHeroFloat : MonoBehaviour
    {
        public RectTransform jetRt;
        public RectTransform shadowRt;
        public Image glowImg;
        public Image shadowImg;
        Vector2 jetBase;
        Vector3 shadowBase;
        float shadowBaseAlpha = 0.62f;
        bool ready, looping;
        float loopTime;
        const float LoopDuration = 1.35f;

        public void Init()
        {
            if (jetRt) jetBase = jetRt.anchoredPosition;
            if (shadowRt) shadowBase = shadowRt.localScale;
            if (shadowImg) shadowBaseAlpha = shadowImg.color.a;
            ready = true;
        }

        public void TriggerFlyLoop()
        {
            if (!ready || looping) return;
            looping = true;
            loopTime = 0f;
            Sfx.PlayUI(Sfx.Heavy, 0.42f);
        }

        public void ResetPose()
        {
            looping = false;
            loopTime = 0f;
            if (!ready) return;
            if (jetRt)
            {
                jetRt.anchoredPosition = jetBase;
                jetRt.localRotation = Quaternion.identity;
                jetRt.localScale = Vector3.one;
            }
            if (shadowRt) shadowRt.localScale = shadowBase;
            if (shadowImg)
            {
                var sc = shadowImg.color;
                sc.a = shadowBaseAlpha;
                shadowImg.color = sc;
            }
        }

        void OnDisable() => ResetPose();

        void Update()
        {
            if (!ready) return;
            float t = Time.unscaledTime;

            if (looping)
            {
                loopTime += Time.unscaledDeltaTime;
                float raw = Mathf.Clamp01(loopTime / LoopDuration);
                // Ease in/out mềm mại để cất cánh & tiếp đất tự nhiên như phi cơ thật
                float u = raw * raw * (3f - 2f * raw);
                float theta = u * Mathf.PI * 2f;

                // Đường bay vòng elip gọn trong khung giữa để không bị che bởi bảng thông tin hai bên
                float ox = Mathf.Sin(theta) * 235f;
                float oy = (1f - Mathf.Cos(theta)) * 105f + Mathf.Sin(theta * 2f) * 24f;

                // Chiều sâu 3D giả lập: phóng lớn khi lượn gần trước, thu nhỏ nhẹ khi bay vòng ra phía sau
                float depth = 1f + Mathf.Sin(theta) * 0.14f - (1f - Mathf.Cos(theta)) * 0.11f;

                // Nghiêng cánh theo hướng lượn
                float tiltZ = -Mathf.Sin(theta) * 24f + Mathf.Sin(theta * 2f) * 10f;
                float height01 = Mathf.Clamp01(oy / 260f);

                if (jetRt)
                {
                    jetRt.anchoredPosition = jetBase + new Vector2(ox, oy);
                    jetRt.localRotation = Quaternion.Euler(0, 0, tiltZ);
                    jetRt.localScale = Vector3.one * depth;
                }
                if (shadowRt)
                {
                    shadowRt.localScale = shadowBase * Mathf.Lerp(1f, 0.48f, height01);
                }
                if (shadowImg)
                {
                    var sc = shadowImg.color;
                    sc.a = shadowBaseAlpha * Mathf.Lerp(1f, 0.18f, height01);
                    shadowImg.color = sc;
                }
                if (glowImg)
                {
                    float pulse = Mathf.Sin(raw * Mathf.PI);
                    var gc = glowImg.color;
                    gc.a = Mathf.Clamp01(0.46f + pulse * 0.28f);
                    glowImg.color = gc;
                }

                if (raw >= 1f)
                {
                    looping = false;
                    ResetPose();
                }
                return;
            }

            float bob = Mathf.Sin(t * 1.9f) * 10f;
            if (jetRt)
            {
                jetRt.anchoredPosition = jetBase + Vector2.up * bob;
                jetRt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.15f) * 1.4f);
                jetRt.localScale = Vector3.one;
            }
            if (shadowRt) shadowRt.localScale = shadowBase * (1f - bob * 0.008f);
            if (shadowImg)
            {
                var sc = shadowImg.color;
                sc.a = shadowBaseAlpha * (1f - bob * 0.012f);
                shadowImg.color = sc;
            }
            if (glowImg)
            {
                var c = glowImg.color;
                c.a = 0.44f + 0.12f * Mathf.Sin(t * 2.4f);
                glowImg.color = c;
            }
        }
    }

    /// Cập nhật đồng hồ đếm ngược và toast thông báo khi đang ở màn Nhà Máy.
    public class FactoryTimerTicker : MonoBehaviour
    {
        public Action onTick;
        float next;
        void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.5f;
            onTick?.Invoke();
        }
    }

    /// Hiệu ứng hiện dần từng thẻ kết quả Gacha kèm âm thanh tick nhẹ khi bung thẻ.
    public class GachaRevealPop : MonoBehaviour
    {
        public RectTransform target;
        public CanvasGroup group;
        public float delay;
        float elapsed;
        bool played;

        void OnEnable()
        {
            elapsed = -delay;
            played = false;
            if (target) target.localScale = Vector3.one * 0.72f;
            if (group) group.alpha = 0f;
        }

        void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            if (elapsed <= 0f) return;
            if (!played) { played = true; Sfx.PlayUI("Tick", 0.22f); }
            float p = Mathf.Clamp01(elapsed / 0.22f);
            float ease = 1f - Mathf.Pow(1f - p, 3f);
            float overshoot = 1f + Mathf.Sin(p * Mathf.PI) * 0.08f;
            if (target) target.localScale = Vector3.one * (0.72f + 0.28f * ease) * overshoot;
            if (group) group.alpha = ease;
        }
    }

    /// Mờ dần mượt lớp flash ánh sáng 60fps khi mở kết quả Gacha.
    public class FactoryFlashFade : MonoBehaviour
    {
        public Image img;
        float alpha;

        public void Flash(Color col, float startAlpha)
        {
            if (!img) return;
            col.a = startAlpha;
            img.color = col;
            alpha = startAlpha;
        }

        void Update()
        {
            if (!img || alpha <= 0.002f) return;
            alpha = Mathf.MoveTowards(alpha, 0f, Time.unscaledDeltaTime * 2.1f);
            var c = img.color; c.a = alpha; img.color = c;
        }
    }

    /// Màn Nhà Máy Chế Tạo (Gacha Máy Bay) gồm 2 bể: Phi Cơ Thường & Phi Cơ Siêu Hạn.
    public partial class HUD
    {
        enum GachaRarity { Material, B, A, S, SSR }

        struct GachaResultItem
        {
            public string name;
            public string sub;
            public GachaRarity rarity;
            public Sprite icon;
            public bool isNew;
            public bool isPlane;
            public int materialTier;
            public int shardCount;
            public PlaneData plane;
        }

        static Sprite factoryStdBg, factoryLimBg, factoryGlowSprite, factoryShadowSprite;
        static double factoryCountdownEnd;

        RectTransform factoryScreen, factoryResultOverlay, factoryInfoModal, factoryPoolContainer;
        GameObject factoryOuterBgObj;
        Image factoryOuterBgImg, factoryMainBgImg, factoryTopVig, factoryLeftVig, factoryRightVig;
        Image factoryTabStdBg, factoryTabStdBar, factoryTabLimBg, factoryTabLimBar;
        Image factoryTabStdBorder, factoryTabLimBorder, factoryTabStdThumb, factoryTabLimThumb;
        Image factoryHeroGlow, factoryHeroJet, factoryHeroShadow, factoryRarityBg, factoryTimerBg;
        RawImage factory3DView;
        FactoryStage3D factoryStage3D;
        Image factoryPityCardBorder, factoryPityBarFill, factoryRateCardBorder;
        Image factoryDraw1Border, factoryDraw1Bg, factoryDraw10Border, factoryDraw10Bg, factoryDraw10TagBg;
        Image factoryDraw1CostIcon, factoryDraw1AltIcon, factoryDraw10CostIcon, factoryDraw10AltIcon;
        Image factorySideNoteBorder, factoryPoolBoxBorder, factoryJetCountBtnBg;
        Image factoryResultBoxBorder, factoryInfoBoxBorder;

        Text factorySubTitleTxt, factoryGoldTxt, factoryGemTxt, factoryStdTicketTxt, factoryLimTicketTxt;
        Text factoryTabLimTimerTxt, factoryMechanicsTitleTxt, factoryMechanicsBodyTxt;
        Text factoryRarityTxt, factoryTimerTxt, factoryHeroTitleTxt, factoryHeroSubTxt;
        Text factorySkill1Txt, factorySkill2Txt, factorySkill3Txt;
        Image factorySkill1Border, factorySkill2Border, factorySkill3Border, factorySkill3Bg;
        Text factoryPityLabelTxt, factoryPityCountTxt, factoryPityPctTxt, factoryPityDescTxt;
        Text factoryRate1Lbl, factoryRate1Val, factoryRate2Lbl, factoryRate2Val, factoryRate3Lbl, factoryRate3Val;
        Text factoryJetCountBtnTxt, factoryPoolTitleTxt;
        Text factoryDraw1MainTxt, factoryDraw1CostTxt, factoryDraw10MainTxt, factoryDraw10CostTxt, factoryDraw10TagTxt;
        Text factoryResultTitleTxt, factoryResultSubTxt, factoryInfoTitleTxt, factoryInfoBodyTxt;
        RectTransform factoryResultGrid;
        GameObject factoryToastGo;
        Text factoryToastTxt;
        float factoryToastUntil;
        FactoryFlashFade factoryFlash;
        FactoryHeroFloat factoryHeroFloat;

        // Trạng thái Gacha & tiền tệ (đồng bộ 100% từ Go Server + MongoDB khi đăng nhập)
        bool factoryIsLimited, factoryPullBusy;
        string stdTargetAsset = "XichUng";
        string limTargetAsset = "Inferno";
        int stdTickets = 12, limTickets = 4;
        int stdPity = 0, limPity = 0;
        bool limGuaranteedUp;
        readonly HashSet<string> ownedPlanes = new();
        readonly List<string> gachaHistory = new();

        static readonly Color FacCyan = FlightUI.Cyan;
        static readonly Color FacSky = new(.22f, .74f, .97f);
        static readonly Color FacGold = FlightUI.Primary;
        static readonly Color FacOrange = new(.98f, .45f, .09f);
        static readonly Color FacRed = new(.94f, .27f, .27f);
        static readonly Color FacViolet = new(.75f, .52f, .99f);
        static readonly Color FacGlass = new Color32(12,27,44,239);

        [Serializable] class BannerFile { public GachaBannerDTO[] banners; }
        static GachaBannerDTO[] defaults;
        static GachaBannerDTO Banner(bool limited)
        {
            string id=limited?"lim_s1":"std_s1";
            var online=AuthClient.LoggedIn?AuthClient.GetBanner(id):null;
            if(online?.topPool?.Length>0 && online.highPool?.Length>0 && online.selectableTargets?.Length>0)return online;
            defaults ??= JsonUtility.FromJson<BannerFile>(Resources.Load<TextAsset>("Data/banners").text).banners;
            return Array.Find(defaults,b=>b.bannerId==id);
        }
        static string[] StdSelectable=>Banner(false).selectableTargets;
        static string[] LimSelectable=>Banner(true).selectableTargets;
        static string Percent(float rate)=>(rate*100).ToString("0.##")+"%";
        static bool IsOpen(bool limited)
        {
            if(!AuthClient.LoggedIn)return !limited || factoryCountdownEnd>Time.realtimeSinceStartupAsDouble;
            var b=AuthClient.GetBanner(limited?"lim_s1":"std_s1");
            return b!=null && b.rewardVersion>=1 && b.active && b.topPool?.Length>0 && b.remainingSeconds>Time.realtimeSinceStartupAsDouble-AuthClient.BootstrapTime;
        }

        static Sprite LoadFactorySprite(string path)
        {
            var tex = Resources.Load<Texture2D>(path);
            return tex ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Mid) : null;
        }

        static Sprite MakeRadialSprite(float softness, float aspectY = 1f)
        {
            const int w = 128, h = 128;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            float half = (w - 1) * .5f;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / (half * aspectY);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Pow(Mathf.Clamp01(1f - d), softness);
                t.SetPixel(x, y, new Color(1, 1, 1, a));
            }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, w, h), Mid);
        }

        PlaneData FindPlaneByAsset(string assetName)
        {
            if (!mm || !mm.config || mm.config.planes == null) return null;
            foreach (var p in mm.config.planes)
                if (p && string.Equals(p.name, assetName, StringComparison.OrdinalIgnoreCase)) return p;
            return null;
        }

        void LoadFactoryState()
        {
            if(!long.TryParse(PlayerPrefs.GetString("BB_Fac_SeasonEnd",""),out var end))
            {
                end=DateTimeOffset.UtcNow.AddDays(Banner(true).durationDays).ToUnixTimeSeconds();
                PlayerPrefs.SetString("BB_Fac_SeasonEnd",end.ToString()); PlayerPrefs.Save();
            }
            factoryCountdownEnd=Time.realtimeSinceStartupAsDouble+Math.Max(0,end-DateTimeOffset.UtcNow.ToUnixTimeSeconds());

            stdTickets = PlayerPrefs.GetInt("BB_Fac_StdTkt", 12);
            limTickets = PlayerPrefs.GetInt("BB_Fac_LimTkt", 4);
            stdPity = PlayerPrefs.GetInt("BB_Fac_StdPity", 0);
            limPity = PlayerPrefs.GetInt("BB_Fac_LimPity", 0);
            limGuaranteedUp = PlayerPrefs.GetInt("BB_Fac_LimGuar", 0) == 1;
            stdTargetAsset = PlayerPrefs.GetString("BB_Fac_StdTarget", "XichUng");
            limTargetAsset = PlayerPrefs.GetString("BB_Fac_LimTarget", "Inferno");
            if (Array.IndexOf(StdSelectable, stdTargetAsset) < 0) stdTargetAsset = "XichUng";
            if (Array.IndexOf(LimSelectable, limTargetAsset) < 0) limTargetAsset = "Inferno";
            playerGold = PlayerPrefs.GetInt("BB_Gold", playerGold);
            playerGem = PlayerPrefs.GetInt("BB_Gem", playerGem);

            ownedPlanes.Clear();
            var ownedRaw = PlayerPrefs.GetString("BB_Fac_Owned", "XichUng,OngTho,Kite");
            foreach (var s in ownedRaw.Split(',')) if (!string.IsNullOrWhiteSpace(s)) ownedPlanes.Add(s.Trim());

            gachaHistory.Clear();
            var histRaw = PlayerPrefs.GetString("BB_Fac_Hist", "");
            if (!string.IsNullOrEmpty(histRaw))
                foreach (var line in histRaw.Split('\n')) if (!string.IsNullOrWhiteSpace(line)) gachaHistory.Add(line);
        }

        void SaveFactoryState()
        {
            PlayerPrefs.SetInt("BB_Fac_StdTkt", stdTickets);
            PlayerPrefs.SetInt("BB_Fac_LimTkt", limTickets);
            PlayerPrefs.SetInt("BB_Fac_StdPity", stdPity);
            PlayerPrefs.SetInt("BB_Fac_LimPity", limPity);
            PlayerPrefs.SetInt("BB_Fac_LimGuar", limGuaranteedUp ? 1 : 0);
            PlayerPrefs.SetString("BB_Fac_StdTarget", stdTargetAsset);
            PlayerPrefs.SetString("BB_Fac_LimTarget", limTargetAsset);
            PlayerPrefs.SetInt("BB_Gold", playerGold);
            PlayerPrefs.SetInt("BB_Gem", playerGem);
            PlayerPrefs.SetString("BB_Fac_Owned", string.Join(",", ownedPlanes));
            while (gachaHistory.Count > 18) gachaHistory.RemoveAt(gachaHistory.Count - 1);
            PlayerPrefs.SetString("BB_Fac_Hist", string.Join("\n", gachaHistory));
            PlayerPrefs.Save();
        }

        static Sprite MakeVertGradSprite(Color bottomCol, Color topCol)
        {
            const int h = 64;
            var t = new Texture2D(2, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < h; y++)
            {
                var c = Color.Lerp(bottomCol, topCol, y / (float)(h - 1));
                t.SetPixel(0, y, c); t.SetPixel(1, y, c);
            }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, 2, h), Mid);
        }

        static Sprite MakeHorizGradSprite(Color leftCol, Color rightCol)
        {
            const int w = 64;
            var t = new Texture2D(w, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int x = 0; x < w; x++)
            {
                var c = Color.Lerp(leftCol, rightCol, x / (float)(w - 1));
                t.SetPixel(x, 0, c); t.SetPixel(x, 1, c);
            }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, w, 2), Mid);
        }

        void BuildFactory()
        {
            LoadFactoryState();
            if (!factoryStdBg) factoryStdBg = LoadFactorySprite("Factory/StandardBg");
            if (!factoryLimBg) factoryLimBg = LoadFactorySprite("Factory/LimitedBg");
            if (!factoryGlowSprite) factoryGlowSprite = MakeRadialSprite(2.2f);
            if (!factoryShadowSprite) factoryShadowSprite = MakeRadialSprite(2.4f, 0.35f);

            var tl = new Vector2(0, 1); var tr = new Vector2(1, 1);
            var bl = Vector2.zero; var br = new Vector2(1, 0);

            // Nền tràn viền ngoài khung 16:9 để window siêu rộng không có mép đen cắt
            var outer = Full("FactoryOuterBg", menu);
            outer.SetSiblingIndex(3);
            factoryOuterBgImg = outer.gameObject.AddComponent<Image>();
            factoryOuterBgImg.color = new Color(.025f, .055f, .105f, 1);
            factoryOuterBgImg.raycastTarget = false;
            factoryOuterBgObj = outer.gameObject;

            factoryScreen = Full("FactoryScreen", layout);
            if (lobbyHubScreen) factoryScreen.SetSiblingIndex(lobbyHubScreen.GetSiblingIndex() + 1);

            // Ảnh nền khoang quay 16:9
            var bgRt = Full("FactoryBg", factoryScreen);
            factoryMainBgImg = bgRt.gameObject.AddComponent<Image>();
            factoryMainBgImg.sprite = factoryStdBg;
            factoryMainBgImg.type = Image.Type.Simple;
            factoryMainBgImg.preserveAspect = false;
            factoryMainBgImg.raycastTarget = false;

            // Vignette nhẹ các cạnh giúp chữ và thẻ thông tin nổi bật sạch sẽ
            var topV = Rect("TopVig", factoryScreen, Top, Vector2.zero, new Vector2(1920, 220));
            factoryTopVig = topV.gameObject.AddComponent<Image>();
            factoryTopVig.sprite = MakeVertGradSprite(new Color(0, 0, 0, 0), new Color(.02f, .05f, .10f, .78f));
            factoryTopVig.raycastTarget = false;

            var botV = Rect("BotVig", factoryScreen, Bottom, Vector2.zero, new Vector2(1920, 280));
            var botVi = botV.gameObject.AddComponent<Image>();
            botVi.sprite = MakeVertGradSprite(new Color(.02f, .04f, .09f, .86f), new Color(0, 0, 0, 0));
            botVi.raycastTarget = false;

            var leftV = Rect("LeftVig", factoryScreen, new Vector2(0, .5f), Vector2.zero, new Vector2(520, 1080));
            factoryLeftVig = leftV.gameObject.AddComponent<Image>();
            factoryLeftVig.sprite = MakeHorizGradSprite(new Color(.02f, .05f, .10f, .64f), new Color(0, 0, 0, 0));
            factoryLeftVig.raycastTarget = false;

            var rightV = Rect("RightVig", factoryScreen, new Vector2(1, .5f), Vector2.zero, new Vector2(540, 1080));
            factoryRightVig = rightV.gameObject.AddComponent<Image>();
            factoryRightVig.sprite = MakeHorizGradSprite(new Color(0, 0, 0, 0), new Color(.02f, .05f, .10f, .68f));
            factoryRightVig.raycastTarget = false;

            // --- TOP BAR ---
            Flat(Img(factoryScreen,Top,Vector2.zero,new Vector2(1920,100),Glass));
            Flat(Img(factoryScreen,Top,new Vector2(0,-98),new Vector2(1920,2),Edge));
            var backEdge = Img(factoryScreen, tl, new Vector2(36, -32), new Vector2(158, 52), new Color(1, 1, 1, .24f));
            backEdge.raycastTarget = true;
            FlightUI.Connect(backEdge).onClick.AddListener(() => { Sfx.PlayUI("Back", 0.52f); SetStep(MenuStep.LobbyHub); });
            var backFill = Img(backEdge.transform, Mid, Vector2.zero, new Vector2(154, 48), new Color(.04f, .065f, .13f, .86f));
            backFill.sprite=FlightUI.Trim;
            var backTxt = Txt(backFill.transform, Mid, Vector2.zero, new Vector2(146, 40), "Quay lại", 18, Color.white, TextAnchor.MiddleCenter, true); NoShadow(backTxt);

            var tMain = Txt(factoryScreen, tl, new Vector2(214, -26), new Vector2(520, 38), "NHÀ MÁY", 36, Color.white, TextAnchor.MiddleLeft, true);
            tMain.GetComponent<Shadow>().effectColor = new Color(0, 0, 0, .55f);
            factorySubTitleTxt = Txt(factoryScreen, tl, new Vector2(216, -64), new Vector2(520, 22), "QUAY PHI CƠ", 16, FacCyan, TextAnchor.MiddleLeft, true); NoShadow(factorySubTitleTxt);

            factoryGoldTxt = MakeFactoryCurrency(tr, new Vector2(-590, -34), new Vector2(182, 48), new Color(1, 1, 1, .22f), "Icon_Alloy", playerGold.ToString("N0"), true);
            factoryGemTxt = MakeFactoryCurrency(tr, new Vector2(-426, -34), new Vector2(154, 48), new Color(1, 1, 1, .22f), "Icon_Crystal", playerGem.ToString("N0"), true);
            factoryStdTicketTxt = MakeFactoryCurrency(tr, new Vector2(-232, -34), new Vector2(184, 48), new Color(FacCyan.r, FacCyan.g, FacCyan.b, .62f), "Icon_TicketStd", $"{stdTickets} Vé thường", false);
            factoryLimTicketTxt = MakeFactoryCurrency(tr, new Vector2(-36, -34), new Vector2(186, 48), new Color(FacOrange.r, FacOrange.g, FacOrange.b, .58f), "Icon_TicketLim", $"{limTickets} Vé siêu hạn", false);

            // --- LEFT SIDEBAR: 2 THẺ BỂ GACHA + THẺ CƠ CHẾ ---
            (factoryTabStdBorder, factoryTabStdBg, factoryTabStdBar, factoryTabStdThumb) = MakeBannerTab(
                new Vector2(36, -146), "VĨNH VIỄN", new Color(.08f, .72f, .65f), new Color(.01f, .18f, .16f),
                "PHI CƠ\nTHƯỜNG", "Chọn mục tiêu theo bậc", "XichUng", null, false);

            Text limSub;
            (factoryTabLimBorder, factoryTabLimBg, factoryTabLimBar, factoryTabLimThumb, limSub) = MakeBannerTabWithSub(
                new Vector2(36, -322), "★ UP!", FacOrange, new Color(.2f, .07f, .01f),
                "PHI CƠ\nSIÊU HẠN", "Đang tải", "Inferno", true);
            factoryTabLimTimerTxt = limSub;

            factorySideNoteBorder = Img(factoryScreen, tl, new Vector2(36, -502), new Vector2(336, 178), new Color(1, 1, 1, .16f));
            var snFill = Img(factorySideNoteBorder.transform, Mid, Vector2.zero, new Vector2(332, 174), new Color(.04f, .062f, .125f, .76f)).transform;
            factoryMechanicsTitleTxt = Txt(snFill, tl, new Vector2(18, -16), new Vector2(296, 20), "CƠ CHẾ QUAY", 12, Dim, TextAnchor.MiddleLeft, true); NoShadow(factoryMechanicsTitleTxt);
            factoryMechanicsBodyTxt = Txt(snFill, tl, new Vector2(18, -42), new Vector2(296, 118), "", 14, new Color(.91f, .94f, .99f), TextAnchor.UpperLeft); NoShadow(factoryMechanicsBodyTxt);

            // --- CENTER SHOWCASE ---
            var hero = Rect("FactoryHero", factoryScreen, Top, new Vector2(0, -110), new Vector2(860, 740));

            factoryRarityBg = Img(hero, Top, new Vector2(-106, -4), new Vector2(236, 36), FacCyan);
            factoryRarityTxt = Txt(factoryRarityBg.transform, Mid, Vector2.zero, new Vector2(224, 30), "", 14, Ink, TextAnchor.MiddleCenter, true); NoShadow(factoryRarityTxt);

            var tEdge = Img(hero, Top, new Vector2(138, -4), new Vector2(230, 36), new Color(1, 1, 1, .24f));
            factoryTimerBg = Img(tEdge.transform, Mid, Vector2.zero, new Vector2(226, 32), new Color(.03f, .05f, .10f, .82f));
            factoryTimerTxt = Txt(factoryTimerBg.transform, Mid, Vector2.zero, new Vector2(216, 28), "", 13, Color.white, TextAnchor.MiddleCenter, true); NoShadow(factoryTimerTxt);

            var identity=Img(hero,Top,new Vector2(0,-43),new Vector2(770,119),new Color32(8,15,28,204));
            identity.sprite=FlightUI.Trim;
            factoryHeroTitleTxt = Txt(hero, Top, new Vector2(0, -48), new Vector2(800, 78), "XÍCH ƯNG", 64, Color.white, TextAnchor.MiddleCenter, true);
            FitLabel(factoryHeroTitleTxt,38,60);
            factoryHeroTitleTxt.GetComponent<Shadow>().effectColor = new Color(0, 0, 0, .65f);
            factoryHeroSubTxt = Txt(hero, Top, new Vector2(0, -128), new Vector2(780, 32), "", 19, new Color(.94f, .96f, 1), TextAnchor.MiddleCenter); NoShadow(factoryHeroSubTxt);

            // 3 chip kỹ năng gọn
            var s1e = Img(hero, Top, new Vector2(-176, -168), new Vector2(142, 34), new Color(1, 1, 1, .22f)); factorySkill1Border = s1e;
            var s1f = Img(s1e.transform, Mid, Vector2.zero, new Vector2(138, 30), new Color(.04f, .062f, .125f, .78f));
            factorySkill1Txt = Txt(s1f.transform, Mid, Vector2.zero, new Vector2(130, 26), "", 13, Color.white, TextAnchor.MiddleCenter, true); NoShadow(factorySkill1Txt);

            var s2e = Img(hero, Top, new Vector2(-24, -168), new Vector2(142, 34), new Color(1, 1, 1, .22f)); factorySkill2Border = s2e;
            var s2f = Img(s2e.transform, Mid, Vector2.zero, new Vector2(138, 30), new Color(.04f, .062f, .125f, .78f));
            factorySkill2Txt = Txt(s2f.transform, Mid, Vector2.zero, new Vector2(130, 26), "", 13, Color.white, TextAnchor.MiddleCenter, true); NoShadow(factorySkill2Txt);

            var s3e = Img(hero, Top, new Vector2(154, -168), new Vector2(194, 34), new Color(FacCyan.r, FacCyan.g, FacCyan.b, .65f)); factorySkill3Border = s3e;
            var s3f = Img(s3e.transform, Mid, Vector2.zero, new Vector2(190, 30), new Color(.04f, .14f, .18f, .84f)); factorySkill3Bg = s3f;
            factorySkill3Txt = Txt(s3f.transform, Mid, Vector2.zero, new Vector2(182, 26), "", 13, new Color(.62f, .96f, .9f), TextAnchor.MiddleCenter, true); NoShadow(factorySkill3Txt);

            // Khung 3D Hybrid thật: Bệ phóng 3D + vòng năng lượng xoay + hạt bụi/tia lửa + phi cơ 3D thật giữ màu gốc
            if (mm && mm.config)
            {
                factoryStage3D = FactoryStage3D.Create(transform, mm.config);
                var vpRt = Rect("Factory3DViewport", factoryScreen, Mid, new Vector2(0, -82), new Vector2(1140, 855));
                vpRt.SetSiblingIndex(hero.GetSiblingIndex()); // vẽ dưới text tiêu đề nhưng trên ảnh nền xa
                factory3DView = vpRt.gameObject.AddComponent<RawImage>();
                factory3DView.texture = factoryStage3D.OutputTexture;
                factory3DView.color = Color.white;
                factory3DView.raycastTarget = true;
                vpRt.gameObject.AddComponent<FactoryViewportInput>().stage = factoryStage3D;
            }

            // Chỉ dẫn tương tác nhẹ ngay dưới bệ phóng 3D
            var hint3D = Txt(factoryScreen, Bottom, new Vector2(0, 146), new Vector2(560, 26),
                "Kéo chuột để xoay 360°  •  Click phi cơ để bay 1 vòng 3D", 13, new Color(.84f, .92f, 1f, .78f), TextAnchor.MiddleCenter, true);
            NoShadow(hint3D);

            // Ẩn lớp sprite 2D cũ khi đã có sân khấu 3D thật (giữ dự phòng nếu thiếu config)
            bool has3D = factoryStage3D != null;
            var glowRt = Rect("HeroGlow", hero, Mid, new Vector2(0, -108), new Vector2(640, 420));
            factoryHeroGlow = glowRt.gameObject.AddComponent<Image>();
            factoryHeroGlow.sprite = factoryGlowSprite; factoryHeroGlow.raycastTarget = false;
            glowRt.gameObject.SetActive(!has3D);

            var shRt = Rect("HeroShadow", hero, Mid, new Vector2(0, -286), new Vector2(420, 72));
            factoryHeroShadow = shRt.gameObject.AddComponent<Image>();
            factoryHeroShadow.sprite = factoryShadowSprite; factoryHeroShadow.color = new Color(0, 0, 0, .62f); factoryHeroShadow.raycastTarget = false;
            shRt.gameObject.SetActive(!has3D);

            var jetRt = Rect("HeroJet", hero, Mid, new Vector2(0, -96), new Vector2(650, 460));
            factoryHeroJet = jetRt.gameObject.AddComponent<Image>();
            factoryHeroJet.preserveAspect = true; factoryHeroJet.raycastTarget = !has3D;
            jetRt.gameObject.SetActive(!has3D);

            if (!has3D)
            {
                var floater = hero.gameObject.AddComponent<FactoryHeroFloat>();
                floater.jetRt = jetRt; floater.shadowRt = shRt; floater.glowImg = factoryHeroGlow; floater.shadowImg = factoryHeroShadow;
                floater.Init();
                factoryHeroFloat = floater;

                var jetBtn = jetRt.gameObject.AddComponent<Button>();
                jetBtn.transition = Selectable.Transition.None;
                jetBtn.onClick.AddListener(() => floater.TriggerFlyLoop());
            }

            // --- RIGHT PANEL: BẢO HIỂM + TỈ LỆ + TIỆN ÍCH ---
            factoryPityCardBorder = Img(factoryScreen, tr, new Vector2(-36, -146), new Vector2(364, 186), new Color(FacCyan.r, FacCyan.g, FacCyan.b, .42f));
            var pc = Img(factoryPityCardBorder.transform, Mid, Vector2.zero, new Vector2(360, 182), FacGlass).transform;
            factoryPityLabelTxt = Txt(pc, tl, new Vector2(22, -18), new Vector2(300, 20), "BẢO HIỂM BẬC S", 12, FacCyan, TextAnchor.MiddleLeft, true); NoShadow(factoryPityLabelTxt);
            factoryPityCountTxt = Txt(pc, tl, new Vector2(22, -46), new Vector2(220, 46), "54 / 80", 38, Color.white, TextAnchor.MiddleLeft, true); NoShadow(factoryPityCountTxt);
            factoryPityPctTxt = Txt(pc, tr, new Vector2(-22, -58), new Vector2(96, 26), "67.5%", 14, new Color(.62f, .96f, .9f), TextAnchor.MiddleRight, true); NoShadow(factoryPityPctTxt);
            var barBg = Img(pc, tl, new Vector2(22, -104), new Vector2(316, 13), new Color(1, 1, 1, .14f));
            var barFillRt = Rect("PityFill", barBg.transform, new Vector2(0, .5f), Vector2.zero, new Vector2(316, 13));
            barFillRt.anchorMin = Vector2.zero; barFillRt.anchorMax = new Vector2(.675f, 1);
            barFillRt.offsetMin = Vector2.zero; barFillRt.offsetMax = Vector2.zero;
            factoryPityBarFill = barFillRt.gameObject.AddComponent<Image>(); factoryPityBarFill.color = FacCyan;
            factoryPityDescTxt = Txt(pc, tl, new Vector2(22, -128), new Vector2(316, 44), "", 14, new Color(.88f, .92f, .98f), TextAnchor.UpperLeft); NoShadow(factoryPityDescTxt);

            factoryRateCardBorder = Img(factoryScreen, tr, new Vector2(-36, -348), new Vector2(364, 168), new Color(1, 1, 1, .18f));
            var rc = Img(factoryRateCardBorder.transform, Mid, Vector2.zero, new Vector2(360, 164), FacGlass).transform;
            var rHead = Txt(rc, tl, new Vector2(22, -18), new Vector2(300, 20), "TỈ LỆ QUAY", 12, Dim, TextAnchor.MiddleLeft, true); NoShadow(rHead);
            (factoryRate1Lbl, factoryRate1Val) = MakeRateRow(rc, -50, "Phi cơ Bậc S", "1%", Gold);
            (factoryRate2Lbl, factoryRate2Val) = MakeRateRow(rc, -88, "Phi cơ Bậc A", "4%", FacSky);
            (factoryRate3Lbl, factoryRate3Val) = MakeRateRow(rc, -126, "Mảnh & Vật phẩm", "95%", new Color(.82f, .86f, .93f));

            // 2 nút phụ Tỉ lệ / Lịch sử
            MakeSmallOutlineBtn(factoryScreen, tr, new Vector2(-223, -532), new Vector2(177, 48), "Tỉ lệ & Quy tắc", OpenRatesModal);
            MakeSmallOutlineBtn(factoryScreen, tr, new Vector2(-36, -532), new Vector2(177, 48), "Lịch sử quay", OpenHistoryModal);

            var jcEdge = Img(factoryScreen, tr, new Vector2(-36, -592), new Vector2(364, 48), new Color(FacCyan.r, FacCyan.g, FacCyan.b, .42f));
            jcEdge.raycastTarget = true;
            FlightUI.Connect(jcEdge).onClick.AddListener(() => { Sfx.PlayUI(Sfx.Click); editingPlane = false; SetStep(MenuStep.Aircraft); });
            factoryJetCountBtnBg = Img(jcEdge.transform, Mid, Vector2.zero, new Vector2(360, 44), new Color(.06f, .18f, .22f, .84f));
            factoryJetCountBtnTxt = Txt(factoryJetCountBtnBg.transform, Mid, Vector2.zero, new Vector2(344, 36), "Xem kho phi cơ (14)", 14, Color.white, TextAnchor.MiddleCenter, true); NoShadow(factoryJetCountBtnTxt);

            // --- BOTTOM BAR: DANH SÁCH CHỌN PHI CƠ MỤC TIÊU (TRÁI) + NÚT QUAY ×1 / ×10 (PHẢI) ---
            factoryPoolBoxBorder = Img(factoryScreen, bl, new Vector2(36, 30), new Vector2(836, 108), new Color(1, 1, 1, .16f));
            var pb = Img(factoryPoolBoxBorder.transform, Mid, Vector2.zero, new Vector2(832, 104), FacGlass).transform;
            factoryPoolTitleTxt = Txt(pb, tl, new Vector2(18, -10), new Vector2(780, 18), "CHỌN PHI CƠ MỤC TIÊU (UP TỈ LỆ)", 11, Dim, TextAnchor.MiddleLeft, true); NoShadow(factoryPoolTitleTxt);
            factoryPoolContainer = Rect("PoolItems", pb, bl, new Vector2(16, 10), new Vector2(800, 66));

            // Nút quay ×1 (dùng icon vé & tiền tệ thật)
            factoryDraw1Border = Img(factoryScreen, br, new Vector2(-350, 30), new Vector2(296, 98), new Color(FacCyan.r, FacCyan.g, FacCyan.b, .58f));
            factoryDraw1Border.raycastTarget = true;
            FlightUI.Connect(factoryDraw1Border).onClick.AddListener(() => DoGachaPull(1));
            factoryDraw1Bg = Img(factoryDraw1Border.transform, Mid, Vector2.zero, new Vector2(292, 94), new Color(.06f, .14f, .24f, .95f));
            factoryDraw1MainTxt = Txt(factoryDraw1Bg.transform, Top, new Vector2(0, -16), new Vector2(276, 36), "QUAY ×1", 25, Color.white, TextAnchor.MiddleCenter, true); NoShadow(factoryDraw1MainTxt);
            factoryDraw1CostIcon = Img(factoryDraw1Bg.transform, Bottom, new Vector2(-78, 13), new Vector2(28, 28), Color.white); factoryDraw1CostIcon.preserveAspect = true;
            factoryDraw1AltIcon = Img(factoryDraw1Bg.transform, Bottom, new Vector2(18, 13), new Vector2(26, 26), Color.white); factoryDraw1AltIcon.preserveAspect = true;
            factoryDraw1CostTxt = Txt(factoryDraw1Bg.transform, Bottom, new Vector2(-42, 14), new Vector2(44, 26), "1", 15, Color.white, TextAnchor.MiddleLeft, true); NoShadow(factoryDraw1CostTxt);
            var d1Sep = Txt(factoryDraw1Bg.transform, Bottom, new Vector2(-10, 14), new Vector2(18, 26), "|", 14, new Color(1, 1, 1, .45f), TextAnchor.MiddleCenter, false); NoShadow(d1Sep);
            var d1Alt = Txt(factoryDraw1Bg.transform, Bottom, new Vector2(58, 14), new Vector2(68, 26), "300", 15, Color.white, TextAnchor.MiddleLeft, true); NoShadow(d1Alt); d1Alt.name = "Draw1AltTxt";

            // Nút quay ×10 (dùng icon vé & tiền tệ thật)
            factoryDraw10Border = Img(factoryScreen, br, new Vector2(-36, 30), new Vector2(296, 98), new Color(.82f, .98f, .98f, .95f));
            factoryDraw10Border.raycastTarget = true;
            FlightUI.Connect(factoryDraw10Border).onClick.AddListener(() => DoGachaPull(10));
            factoryDraw10Bg = Img(factoryDraw10Border.transform, Mid, Vector2.zero, new Vector2(292, 94), FacGold);
            factoryDraw10MainTxt = Txt(factoryDraw10Bg.transform, Top, new Vector2(0, -16), new Vector2(276, 36), "QUAY ×10", 25, Ink, TextAnchor.MiddleCenter, true); NoShadow(factoryDraw10MainTxt);
            factoryDraw10CostIcon = Img(factoryDraw10Bg.transform, Bottom, new Vector2(-88, 13), new Vector2(28, 28), Color.white); factoryDraw10CostIcon.preserveAspect = true;
            factoryDraw10AltIcon = Img(factoryDraw10Bg.transform, Bottom, new Vector2(12, 13), new Vector2(26, 26), Color.white); factoryDraw10AltIcon.preserveAspect = true;
            factoryDraw10CostTxt = Txt(factoryDraw10Bg.transform, Bottom, new Vector2(-50, 14), new Vector2(46, 26), "10", 15, Ink, TextAnchor.MiddleLeft, true); NoShadow(factoryDraw10CostTxt);
            var d10Sep = Txt(factoryDraw10Bg.transform, Bottom, new Vector2(-14, 14), new Vector2(18, 26), "|", 14, new Color(0, 0, 0, .35f), TextAnchor.MiddleCenter, false); NoShadow(d10Sep);
            var d10Alt = Txt(factoryDraw10Bg.transform, Bottom, new Vector2(56, 14), new Vector2(78, 26), "2,700", 15, Ink, TextAnchor.MiddleLeft, true); NoShadow(d10Alt); d10Alt.name = "Draw10AltTxt";
            factoryDraw10TagBg = Img(factoryDraw10Bg.transform, tr, Vector2.zero, new Vector2(114, 22), new Color(.02f, .19f, .18f));
            factoryDraw10TagTxt = Txt(factoryDraw10TagBg.transform, Mid, Vector2.zero, new Vector2(108, 20), "CÓ MẢNH / PHI CƠ", 10, new Color(.65f, .98f, .92f), TextAnchor.MiddleCenter, true); NoShadow(factoryDraw10TagTxt);

            // Toast thông báo nhỏ
            var toast = Img(factoryScreen, Bottom, new Vector2(0, 152), new Vector2(560, 46), new Color(.06f, .09f, .18f, .94f));
            factoryToastTxt = Txt(toast.transform, Mid, Vector2.zero, new Vector2(540, 38), "", 16, Gold, TextAnchor.MiddleCenter, true); NoShadow(factoryToastTxt);
            factoryToastGo = toast.gameObject; factoryToastGo.SetActive(false);

            BuildFactoryOverlays();
            // Lớp flash ánh sáng mượt 60fps khi mở kết quả Gacha (SSR vàng cam, Bậc S vàng sáng, Bậc A xanh cyan)
            var flRt = Full("FactoryFlash", factoryScreen);
            var flImg = flRt.gameObject.AddComponent<Image>();
            flImg.color = new Color(1, 1, 1, 0);
            flImg.raycastTarget = false;
            factoryFlash = flRt.gameObject.AddComponent<FactoryFlashFade>();
            factoryFlash.img = flImg;
            factoryScreen.gameObject.AddComponent<FactoryTimerTicker>().onTick = UpdateFactoryTimers;
            RefreshFactory();
        }

        (Image border, Image bg, Image bar, Image thumb) MakeBannerTab(Vector2 pos, string tag, Color tagBg, Color tagFg, string name, string sub, string iconName, Action onExtra, bool isLim)
        {
            var (b, bg, bar, th, _) = MakeBannerTabWithSub(pos, tag, tagBg, tagFg, name, sub, iconName, isLim);
            return (b, bg, bar, th);
        }

        (Image border, Image bg, Image bar, Image thumb, Text subTxt) MakeBannerTabWithSub(Vector2 pos, string tag, Color tagBg, Color tagFg, string name, string sub, string iconName, bool isLim)
        {
            var border = Img(factoryScreen, new Vector2(0, 1), pos, new Vector2(336, 158), new Color(1, 1, 1, .16f));
            border.raycastTarget = true;
            FlightUI.Connect(border).onClick.AddListener(() =>
            {
                Sfx.PlayUI("Select", 0.45f);
                SetFactoryTab(isLim);
            });
            var bg = Img(border.transform, Mid, Vector2.zero, new Vector2(332, 154), new Color(.04f, .062f, .125f, .80f));
            var bar = Img(bg.transform, new Vector2(0, .5f), Vector2.zero, new Vector2(5, 114), isLim ? FacGold : FacCyan); Flat(bar);

            var th = Img(bg.transform, new Vector2(1, .5f), new Vector2(12, -10), new Vector2(190, 140), Color.white);
            th.preserveAspect = true; th.raycastTarget = false;
            var pd = FindPlaneByAsset(iconName);
            if (pd && pd.icon) th.sprite = pd.icon;

            var tagImg = Img(bg.transform, new Vector2(0, 1), new Vector2(20, -16), new Vector2(96, 22), tagBg);
            var tagT = Txt(tagImg.transform, Mid, Vector2.zero, new Vector2(90, 20), tag, 10, tagFg, TextAnchor.MiddleCenter, true); NoShadow(tagT);

            var nTxt = Txt(bg.transform, new Vector2(0, 1), new Vector2(20, -48), new Vector2(168, 62), name, 24, Color.white, TextAnchor.UpperLeft, true); NoShadow(nTxt);
            var sTxt = Txt(bg.transform, new Vector2(0, 0), new Vector2(20, 16), new Vector2(210, 22), sub, 13, isLim ? new Color(1f, .9f, .64f) : new Color(.64f, .96f, .92f), TextAnchor.MiddleLeft, true); NoShadow(sTxt);

            return (border, bg, bar, th, sTxt);
        }

        (Text lbl, Text val) MakeRateRow(Transform parent, float y, string label, string value, Color valCol)
        {
            var l = Txt(parent, new Vector2(0, 1), new Vector2(22, y), new Vector2(220, 28), label, 15, Color.white, TextAnchor.MiddleLeft); NoShadow(l);
            var v = Txt(parent, new Vector2(1, 1), new Vector2(-22, y), new Vector2(96, 28), value, 16, valCol, TextAnchor.MiddleRight, true); NoShadow(v);
            return (l, v);
        }

        Button MakeSmallOutlineBtn(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string label, Action onClick)
        {
            var edge = Img(parent, anchor, pos, size, new Color(1, 1, 1, .18f));
            edge.raycastTarget = true;
            var button=FlightUI.Connect(edge);
            button.onClick.AddListener(() => { Sfx.PlayUI(Sfx.Click); onClick(); });
            var fill = Img(edge.transform, Mid, Vector2.zero, size - new Vector2(4, 4), new Color(.05f, .078f, .15f, .86f));
            var t = Txt(fill.transform, Mid, Vector2.zero, size - new Vector2(12, 6), label, 14, Color.white, TextAnchor.MiddleCenter, true); NoShadow(t);
            return button;
        }

        Text MakeFactoryCurrency(Vector2 anchor, Vector2 pos, Vector2 size, Color borderCol, string iconName, string val, bool hasPlus)
        {
            var edge = Img(factoryScreen, anchor, pos, size, borderCol);
            var fill = Img(edge.transform, Mid, Vector2.zero, size - new Vector2(3, 3), new Color(.035f, .055f, .11f, .86f));
            var sp = LoadUIIcon(iconName);
            if (sp)
            {
                var ic = Img(fill.transform, new Vector2(0, .5f), new Vector2(8, 0), new Vector2(34, 34), Color.white);
                ic.sprite = sp; ic.preserveAspect = true;
            }
            var vt = Txt(fill.transform, new Vector2(0, .5f), new Vector2(46, 0), new Vector2(size.x - (hasPlus ? 82 : 52), 30), val, 14, Color.white, TextAnchor.MiddleLeft, true); NoShadow(vt);
            if (hasPlus)
            {
                var p = Img(fill.transform, new Vector2(1, .5f), new Vector2(-8, 0), new Vector2(24, 24), new Color(.14f, .72f, .36f));
                var pt = Txt(p.transform, Mid, Vector2.zero, new Vector2(22, 22), "+", 17, Color.white, TextAnchor.MiddleCenter, true); NoShadow(pt);
            }
            return vt;
        }

        void BuildFactoryOverlays()
        {
            // Overlay kết quả Gacha (×1 / ×10)
            factoryResultOverlay = Full("FactoryResultOverlay", factoryScreen);
            var rDim = factoryResultOverlay.gameObject.AddComponent<Image>(); rDim.color = FlightUI.Scrim; rDim.raycastTarget = true;
            factoryResultBoxBorder = Img(factoryResultOverlay, Mid, Vector2.zero, new Vector2(1320, 700), FacCyan);
            factoryResultBoxBorder.raycastTarget = true;
            var rBox = Sheet(factoryResultBoxBorder.transform, Mid, Vector2.zero, new Vector2(1314, 694), true).transform;
            factoryResultTitleTxt = Txt(rBox, Top, new Vector2(0, -28), new Vector2(1100, 46), "KẾT QUẢ QUAY", 34, Color.white, TextAnchor.MiddleCenter, true); NoShadow(factoryResultTitleTxt);
            factoryResultSubTxt = Txt(rBox, Top, new Vector2(0, -76), new Vector2(1100, 26), "", 16, Dim, TextAnchor.MiddleCenter); NoShadow(factoryResultSubTxt);
            factoryResultGrid = Rect("ResultGrid", rBox, Mid, new Vector2(0, -10), new Vector2(1220, 440));
            var closeRes = BtnSmall(rBox, Bottom, new Vector2(0, 32), new Vector2(260, 56), "XÁC NHẬN", Gold, () => factoryResultOverlay.gameObject.SetActive(false), 20);
            NoShadow(closeRes.GetComponentInChildren<Text>()); closeRes.GetComponentInChildren<Text>().color = Ink;
            factoryResultOverlay.gameObject.SetActive(false);

            // Modal thông tin (Tỉ lệ & Quy tắc / Lịch sử)
            factoryInfoModal = Full("FactoryInfoModal", factoryScreen);
            var iDim = factoryInfoModal.gameObject.AddComponent<Image>(); iDim.color = FlightUI.Scrim; iDim.raycastTarget = true;
            factoryInfoModal.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx.PlayUI(Sfx.Click); factoryInfoModal.gameObject.SetActive(false); });
            factoryInfoBoxBorder = Img(factoryInfoModal, Mid, Vector2.zero, new Vector2(680, 540), new Color(1, 1, 1, .28f));
            factoryInfoBoxBorder.raycastTarget = true;
            var iBox = Sheet(factoryInfoBoxBorder.transform, Mid, Vector2.zero, new Vector2(676, 536),true).transform;
            factoryInfoTitleTxt = Txt(iBox, Top, new Vector2(0, -26), new Vector2(620, 40), "", 28, Gold, TextAnchor.MiddleCenter, true); NoShadow(factoryInfoTitleTxt);
            factoryInfoBodyTxt = Txt(iBox, Mid, new Vector2(0, -6), new Vector2(600, 350), "", 16, Color.white, TextAnchor.UpperLeft); NoShadow(factoryInfoBodyTxt);
            var closeInfo = BtnSmall(iBox, Bottom, new Vector2(0, 26), new Vector2(220, 52), "ĐÓNG", Slate, () => factoryInfoModal.gameObject.SetActive(false), 18);
            NoShadow(closeInfo.GetComponentInChildren<Text>());
            factoryInfoModal.gameObject.SetActive(false);
        }

        void SetDrawBusy(bool busy)
        {
            factoryPullBusy=busy;
            var pending=AuthClient.PendingDraw;
            bool same=pending==null || pending.bannerId==Banner(factoryIsLimited).bannerId;
            factoryDraw1Border.GetComponent<Button>().interactable=!busy && same && (pending==null || pending.count==1);
            factoryDraw10Border.GetComponent<Button>().interactable=!busy && same && (pending==null || pending.count==10);
            string action="QUAY";
            factoryDraw1MainTxt.text=pending==null?action+" ×1":same && pending.count==1?"XÁC NHẬN LẠI ×1":"TẠM KHÓA";
            factoryDraw10MainTxt.text=pending==null?action+" ×10":same && pending.count==10?"XÁC NHẬN LẠI ×10":"TẠM KHÓA";
        }

        void SetFactoryTab(bool limited)
        {
            if(factoryPullBusy || pendingRewards!=null)return;
            if(AuthClient.HasPending){ShowFactoryToast("Hãy xác nhận lại lượt quay trước.");return;}
            factoryIsLimited = limited;
            if (factoryHeroFloat) factoryHeroFloat.ResetPose();
            RefreshFactory();
        }

        public void ApplyServerBootstrapToUI(bool drawOnly=false)
        {
            if (AuthClient.LoggedIn && AuthClient.CurrentProfile != null)
            {
                if (!drawOnly && mm && mm.config && AuthClient.CatalogAircrafts != null && AuthClient.CatalogAircrafts.Length > 0)
                    AircraftCatalogSync.ApplyOnline(mm.config, AuthClient.CatalogAircrafts, AuthClient.CatalogVersion, AuthClient.CatalogRoles);

                playerGold = AuthClient.CurrentProfile.gold;
                playerGem = AuthClient.CurrentProfile.gem;
                playerEnergy = AuthClient.CurrentProfile.energy;
                stdTickets = AuthClient.GetItemQty(Banner(false).costTicketItem);
                limTickets = AuthClient.GetItemQty(Banner(true).costTicketItem);

                var stdSt = AuthClient.GetGachaState("std_s1");
                if (stdSt != null)
                {
                    stdPity = stdSt.pityCount;
                    if (!string.IsNullOrEmpty(stdSt.targetAircraftId)) stdTargetAsset = stdSt.targetAircraftId;
                }
                var limSt = AuthClient.GetGachaState("lim_s1");
                if (limSt != null)
                {
                    limPity = limSt.pityCount;
                    limGuaranteedUp = limSt.guaranteedUp;
                    if (!string.IsNullOrEmpty(limSt.targetAircraftId)) limTargetAsset = limSt.targetAircraftId;
                }
                var limB = AuthClient.GetBanner("lim_s1");
                factoryCountdownEnd=AuthClient.BootstrapTime+(limB?.remainingSeconds??0);
                if(Array.IndexOf(StdSelectable,stdTargetAsset)<0)stdTargetAsset=Banner(false).defaultTargetId;
                if(Array.IndexOf(LimSelectable,limTargetAsset)<0)limTargetAsset=Banner(true).defaultTargetId;

                ownedPlanes.Clear();
                if (AuthClient.OwnedAircrafts != null)
                    foreach (var pa in AuthClient.OwnedAircrafts)
                        if (pa != null && !string.IsNullOrEmpty(pa.aircraftId)) ownedPlanes.Add(pa.aircraftId);


            }
            if(!drawOnly)RefreshLobbyHub();
            RefreshFactory(drawOnly);
        }

        void SelectFactoryTarget(string assetName, bool limited)
        {
            if (factoryPullBusy || pendingRewards!=null || !IsOpen(limited)) return;
            if(AuthClient.HasPending){ShowFactoryToast("Hãy xác nhận lượt quay trước khi đổi mục tiêu.");return;}
            if (AuthClient.LoggedIn)
            {
                SetDrawBusy(true);
                StartCoroutine(AuthClient.SetGachaTarget(Banner(limited).bannerId,assetName,(ok,err)=>{
                    if(!this)return;
                    SetDrawBusy(false);
                    if(!menu)return;
                    if(!ok){ShowFactoryToast(err);return;}
                    Sfx.PlayUI("Select",.45f);
                    ApplyServerBootstrapToUI();
                }));
                return;
            }
            if (limited)
            {
                if (limTargetAsset == assetName) return;
                limTargetAsset = assetName;
                Sfx.PlayUI("Select", 0.45f);
                if (factoryStage3D) factoryStage3D.TriggerShockwave(new Color(1f, .64f, .18f), 28);
            }
            else
            {
                if (stdTargetAsset == assetName) return;
                stdTargetAsset = assetName;
                Sfx.PlayUI("Select", 0.48f);
                if (factoryStage3D) factoryStage3D.TriggerShockwave(new Color(.26f, .96f, .88f), 24);
            }
            SaveFactoryState();
            RefreshFactory();
        }

        static GachaRarity PlaneTier(string asset)
        {
            var it=Array.Find(AircraftCatalogSync.ActiveItems,p=>p.id==asset);
            return ParseServerRarity(it?.rarity);
        }

        void RefreshFactory(bool drawOnly=false)
        {
            if (!factoryScreen) return;
            var pending=AuthClient.PendingDraw;
            if(pending!=null) factoryIsLimited=pending.bannerId=="lim_s1";
            bool lim = factoryIsLimited;

            // Tiền tệ
            if (factoryGoldTxt) factoryGoldTxt.text = playerGold.ToString("N0");
            if (factoryGemTxt) factoryGemTxt.text = playerGem.ToString("N0");
            if (factoryStdTicketTxt) factoryStdTicketTxt.text = $"{stdTickets} Vé thường";
            if (factoryLimTicketTxt) factoryLimTicketTxt.text = $"{limTickets} Vé siêu hạn";

            var rule=Banner(lim);
            if(drawOnly)
            {
                RefreshDrawStats(lim,rule);
                return;
            }
            // Nền + vignette theo banner
            factoryMainBgImg.sprite = lim ? factoryLimBg : factoryStdBg;
            factoryOuterBgImg.color = lim ? new Color(.065f, .025f, .055f, 1) : new Color(.025f, .055f, .105f, 1);
            factorySubTitleTxt.text = lim ? "QUAY GIỚI HẠN • MÙA 1" : "QUAY PHI CƠ";
            factorySubTitleTxt.color = lim ? FacGold : FacCyan;

            // Tab active
            factoryTabStdBorder.color = !lim ? FacCyan : new Color(FacCyan.r, FacCyan.g, FacCyan.b, .35f);
            factoryTabStdBg.color = !lim ? new Color(.05f, .24f, .28f, .92f) : new Color(.04f, .062f, .125f, .76f);
            factoryTabStdBar.gameObject.SetActive(!lim);
            factoryTabStdThumb.color = !lim ? Color.white : new Color(1, 1, 1, .74f);

            factoryTabLimBorder.color = lim ? FacCyan : new Color(FacOrange.r, FacOrange.g, FacOrange.b, .42f);
            factoryTabLimBg.color = lim ? new Color(.36f, .13f, .06f, .92f) : new Color(.04f, .062f, .125f, .76f);
            factoryTabLimBar.gameObject.SetActive(lim);
            factoryTabLimThumb.color = lim ? Color.white : new Color(1, 1, 1, .74f);

            // Cơ chế
            string curTargetAsset = lim ? limTargetAsset : stdTargetAsset;
            var heroPlane = FindPlaneByAsset(curTargetAsset);
            string targetName = heroPlane ? heroPlane.title.ToUpperInvariant() : curTargetAsset.ToUpperInvariant();
            var targetTier = PlaneTier(curTargetAsset);

            // Đồng bộ hình thu nhỏ trên 2 tab bên trái theo mục tiêu đang chọn
            var stdThumbP = FindPlaneByAsset(stdTargetAsset);
            if (stdThumbP && stdThumbP.icon && factoryTabStdThumb) factoryTabStdThumb.sprite = stdThumbP.icon;
            var limThumbP = FindPlaneByAsset(limTargetAsset);
            if (limThumbP && limThumbP.icon && factoryTabLimThumb) factoryTabLimThumb.sprite = limThumbP.icon;

            factorySideNoteBorder.color = lim ? new Color(FacGold.r, FacGold.g, FacGold.b, .28f) : new Color(1, 1, 1, .16f);
            factoryMechanicsTitleTxt.text = lim ? "CAM KẾT GIỚI HẠN" : "CƠ CHẾ QUAY";
            factoryMechanicsTitleTxt.color = lim ? new Color(1f, .9f, .54f) : Dim;
            factoryMechanicsBodyTxt.text = lim
                ? $"• Bấm thẻ ở dưới để chọn <b>phi cơ mục tiêu</b>.\n• Dùng <b>Vé Siêu Hạn (✦)</b> hoặc <b>Tinh thể (◆)</b>.\n• Trượt mục tiêu SSR → lần SSR kế tiếp <b>100% ra {targetName}</b>."
                : $"• Bấm thẻ ở dưới để chọn <b>mục tiêu UP</b>.\n• Dùng <b>Vé Thường (⬡)</b> hoặc <b>Hợp kim (◈)</b>.\n• Đang tăng tỉ lệ nhận <b>{targetName}</b> khi trúng bậc tương ứng.";

            // Center showcase
            if (heroPlane)
            {
                if (factoryHeroJet) factoryHeroJet.sprite = heroPlane.icon;
                if (factoryStage3D && step != MenuStep.Workshop) factoryStage3D.ShowPlane(heroPlane, lim);
                factoryHeroTitleTxt.text = targetName;
                factorySkill1Txt.text = heroPlane.skill1 != null && !string.IsNullOrEmpty(heroPlane.skill1.title) ? heroPlane.skill1.title : "Kỹ năng 1";
                factorySkill2Txt.text = heroPlane.skill2 != null && !string.IsNullOrEmpty(heroPlane.skill2.title) ? heroPlane.skill2.title : "Kỹ năng 2";
                factoryHeroSubTxt.text = AircraftCatalogSync.RoleName(heroPlane)+"   /   "+heroPlane.role;
            }
            if (factoryHeroTitleTxt) factoryHeroTitleTxt.color = lim ? new Color(1f, .86f, .32f) : Color.white;
            factoryRarityBg.color = lim ? (targetTier == GachaRarity.SSR ? FacOrange : FacGold) : RarityColor(targetTier);
            factoryRarityTxt.text = lim ? $"★ {RarityTag(targetTier)} SIÊU HẠN" : $"{RarityTag(targetTier)} • MỤC TIÊU";
            factoryRarityTxt.color = lim ? new Color(.14f, .04f, .01f) : Ink;
            factoryTimerBg.color = lim ? new Color(.16f, .07f, .04f, .86f) : new Color(.03f, .05f, .10f, .82f);
            factoryTimerTxt.color = lim ? new Color(1f, .9f, .54f) : Color.white;
            factorySkill1Border.color = lim ? new Color(FacOrange.r, FacOrange.g, FacOrange.b, .55f) : new Color(1, 1, 1, .24f);
            factorySkill2Border.color = lim ? new Color(FacOrange.r, FacOrange.g, FacOrange.b, .55f) : new Color(1, 1, 1, .24f);
            factorySkill3Border.color = lim ? FacGold : new Color(FacCyan.r, FacCyan.g, FacCyan.b, .65f);
            factorySkill3Bg.color = lim ? new Color(.48f, .16f, .04f, .84f) : new Color(.04f, .16f, .20f, .84f);

            factorySkill3Txt.color = lim ? new Color(1f, .95f, .62f) : new Color(.62f, .96f, .9f);
            factoryHeroGlow.color = lim ? new Color(FacOrange.r, FacOrange.g, FacOrange.b, .52f) : new Color(FacCyan.r, FacCyan.g, FacCyan.b, .45f);

            RefreshDrawStats(lim,rule);
            factoryRateCardBorder.color = lim ? new Color(FacGold.r, FacGold.g, FacGold.b, .26f) : new Color(1, 1, 1, .18f);
            factoryRate1Lbl.text = lim ? "SSR Siêu Hạn (UP)" : "Phi cơ Bậc S";
            factoryRate1Val.text = Percent(rule.rateTop);
            factoryRate1Val.color = Gold;
            factoryRate2Lbl.text = lim ? "Bậc S / Bậc A" : "Phi cơ Bậc A";
            factoryRate2Val.text = Percent(rule.rateHigh);
            factoryRate2Val.color = lim ? new Color(1f, .74f, .46f) : FacSky;
            factoryRate3Lbl.text = lim ? "Linh kiện & Mảnh" : "Mảnh & Vật phẩm";
            factoryRate3Val.text = Percent(1-rule.rateHigh-rule.rateTop);

            // Pool strip
            RebuildFactoryPoolStrip(lim);

            // Draw buttons (cập nhật đúng icon vé & icon tiền tệ theo tab)
            var tktSp = LoadUIIcon(lim ? "Icon_TicketLim" : "Icon_TicketStd");
            var altSp = LoadUIIcon(lim ? "Icon_Crystal" : "Icon_Alloy");
            if (factoryDraw1CostIcon) factoryDraw1CostIcon.sprite = tktSp;
            if (factoryDraw1AltIcon) factoryDraw1AltIcon.sprite = altSp;
            if (factoryDraw10CostIcon) factoryDraw10CostIcon.sprite = tktSp;
            if (factoryDraw10AltIcon) factoryDraw10AltIcon.sprite = altSp;

            factoryDraw1Border.color = lim ? new Color(FacGold.r, FacGold.g, FacGold.b, .62f) : new Color(FacCyan.r, FacCyan.g, FacCyan.b, .58f);
            factoryDraw1Bg.color = lim ? new Color(.22f, .09f, .07f, .95f) : new Color(.06f, .14f, .24f, .95f);
            factoryDraw1CostTxt.text = "1";
            var d1a = factoryDraw1Bg.transform.Find("Draw1AltTxt")?.GetComponent<Text>();
            if (d1a) d1a.text = rule.singleCost.ToString();

            factoryDraw10Border.color = lim ? new Color(1, .98f, .9f, .95f) : new Color(.82f, .98f, .98f, .95f);
            factoryDraw10Bg.color = FacGold;
            factoryDraw10MainTxt.color = lim ? new Color(.18f, .07f, .01f) : Ink;
            factoryDraw10CostTxt.text = "10";
            factoryDraw10CostTxt.color = lim ? new Color(.18f, .07f, .01f) : Ink;
            var d10a = factoryDraw10Bg.transform.Find("Draw10AltTxt")?.GetComponent<Text>();
            if (d10a) { d10a.text = rule.tenCost.ToString("N0"); d10a.color = lim ? new Color(.18f, .07f, .01f) : Ink; }
            factoryDraw10TagBg.color = lim ? new Color(.27f, .10f, .01f) : new Color(.02f, .19f, .18f);
            factoryDraw10TagTxt.color = lim ? Gold : new Color(.65f, .98f, .92f);

            factoryDraw1Border.sprite=factoryDraw10Border.sprite=factoryDraw1Bg.sprite=factoryDraw10Bg.sprite=FlightUI.Trim;
            SetDrawBusy(factoryPullBusy);
            UpdateFactoryTimers();
        }

        void RefreshDrawStats(bool lim,GachaBannerDTO rule)
        {
            factorySkill3Txt.text = lim ? (limGuaranteedUp ? "ĐÃ KÍCH HOẠT 100% UP!" : $"UP! {Percent(rule.upChance)} khi ra SSR") : $"UP! {Percent(rule.upChance)} khi ra cùng bậc";
            // Pity and ownership change on a draw. Rates and target cards do not.
            int pity = lim ? limPity : stdPity;
            int maxPity = rule.pityMax;
            float ratio = Mathf.Clamp01(pity / (float)maxPity);
            factoryPityCardBorder.color = lim ? new Color(FacGold.r, FacGold.g, FacGold.b, .48f) : new Color(FacCyan.r, FacCyan.g, FacCyan.b, .42f);
            factoryPityLabelTxt.text = lim ? "BẢO HIỂM SIÊU HẠN" : "BẢO HIỂM BẬC S";
            factoryPityLabelTxt.color = lim ? FacGold : FacCyan;
            factoryPityCountTxt.text = $"{pity} <size=40><color=#94A3B8>/ {maxPity}</color></size>";
            factoryPityPctTxt.text = $"{ratio * 100f:0.0}%";
            factoryPityPctTxt.color = lim ? new Color(1f, .9f, .54f) : new Color(.62f, .96f, .9f);
            factoryPityBarFill.rectTransform.anchorMax = new Vector2(ratio, 1);
            factoryPityBarFill.color = lim ? FacOrange : FacCyan;
            factoryPityDescTxt.text = lim
                ? $"Còn tối đa <color=#FDE047><b>{maxPity - pity} lần</b></color> chắc chắn nhận SSR. Trạng thái: <color=#FCA5A5><b>{(limGuaranteedUp ? "100% UP" : Percent(rule.upChance)+" UP")}</b></color>."
                : $"Chắc chắn nhận <b>Phi cơ Bậc S</b> trong tối đa <color=#5EEAD4><b>{maxPity - pity} lần</b></color> quay nữa.";

            int ownedCount = ownedPlanes.Count;
            int totalPlanes = mm && mm.config && mm.config.planes != null ? mm.config.planes.Length : 14;
            factoryJetCountBtnBg.color = lim ? new Color(.28f, .12f, .06f, .86f) : new Color(.06f, .18f, .22f, .86f);
            factoryJetCountBtnTxt.text = $"Xem kho phi cơ ({ownedCount}/{totalPlanes} đã mở)";
            factoryJetCountBtnTxt.color = lim ? new Color(1f, .94f, .54f) : Color.white;

        }

        void RebuildFactoryPoolStrip(bool lim)
        {
            for (int i = factoryPoolContainer.childCount - 1; i >= 0; i--)
                Destroy(factoryPoolContainer.GetChild(i).gameObject);

            factoryPoolBoxBorder.color = lim ? new Color(FacGold.r, FacGold.g, FacGold.b, .34f) : new Color(FacCyan.r, FacCyan.g, FacCyan.b, .28f);
            factoryPoolTitleTxt.text = $"CHỌN MỤC TIÊU  •  UP {Percent(Banner(lim).upChance)} KHI RA CÙNG BẬC";
            factoryPoolTitleTxt.color = lim ? new Color(1f, .9f, .54f) : new Color(.64f, .96f, .92f);

            if (lim)
            {
                var items=LimSelectable;
                float width=800f/items.Length;
                for (int i = 0; i < items.Length; i++)
                {
                    string asset = items[i];
                    bool selected = limTargetAsset == asset;
                    var col = RarityColor(PlaneTier(asset));
                    var card = Img(factoryPoolContainer, new Vector2(0, .5f), new Vector2(i * width, 0), new Vector2(width-8, 62), selected ? FacCyan : new Color(col.r, col.g, col.b, .38f));
                    card.raycastTarget = true;
                    FlightUI.Connect(card).onClick.AddListener(() => SelectFactoryTarget(asset, true));
                    var fill = Img(card.transform, Mid, Vector2.zero, new Vector2(width-12, 58), selected ? new Color(.24f, .12f, .05f, .96f) : new Color(.06f, .08f, .14f, .90f));
                    var p = FindPlaneByAsset(asset);
                    var ic = Img(fill.transform, new Vector2(0, .5f), new Vector2(5, 0), new Vector2(64, 48), Color.white);
                    ic.preserveAspect = true; if (p && p.icon) ic.sprite = p.icon;
                    var nt = Txt(fill.transform, new Vector2(0, 1), new Vector2(72, -8), new Vector2(114, 22), p ? p.title : asset, 14, selected ? new Color(1f, .95f, .64f) : Color.white, TextAnchor.MiddleLeft, true); NoShadow(nt);
                    var tt = Txt(fill.transform, new Vector2(0, 0), new Vector2(72, 9), new Vector2(114, 18), selected ? "★ ĐANG CHỌN" : PlaneTier(asset).ToString(), 10, selected ? FacGold : col, TextAnchor.MiddleLeft, true); NoShadow(tt);
                }
            }
            else
            {
                for (int i = 0; i < StdSelectable.Length; i++)
                {
                    string asset = StdSelectable[i];
                    var tier = PlaneTier(asset);
                    var col = RarityColor(tier);
                    bool selected = stdTargetAsset == asset;
                    float width=800f/StdSelectable.Length;
                    var card = Img(factoryPoolContainer, new Vector2(0, .5f), new Vector2(i * width, 0), new Vector2(width-7, 62), selected ? FacCyan : new Color(1, 1, 1, .18f));
                    card.raycastTarget = true;
                    FlightUI.Connect(card).onClick.AddListener(() => SelectFactoryTarget(asset, false));
                    var fill = Img(card.transform, Mid, Vector2.zero, new Vector2(width-11, 58), selected ? new Color(.06f, .24f, .28f, .96f) : new Color(.08f, .12f, .20f, .88f));
                    var p = FindPlaneByAsset(asset);
                    var ic = Img(fill.transform, Mid, new Vector2(0, 2), new Vector2(66, 48), Color.white);
                    ic.preserveAspect = true; if (p && p.icon) ic.sprite = p.icon;
                    string bTxt = tier == GachaRarity.S ? "S" : tier == GachaRarity.B ? "B" : "A";
                    var tag = Txt(fill.transform, new Vector2(1, 1), new Vector2(-4, -2), new Vector2(18, 15), bTxt, 10, col, TextAnchor.MiddleRight, true); NoShadow(tag);
                    if (selected)
                    {
                        var dot = Img(fill.transform, Bottom, Vector2.zero, new Vector2(78, 15), FacCyan);
                        var dt = Txt(dot.transform, Mid, Vector2.zero, new Vector2(74, 14), "MỤC TIÊU", 9, Ink, TextAnchor.MiddleCenter, true); NoShadow(dt);
                    }
                }
            }
        }

        void UpdateFactoryTimers()
        {
            if (!factoryScreen || !factoryScreen.gameObject.activeSelf) return;
            double rem = Math.Max(0, factoryCountdownEnd - Time.realtimeSinceStartupAsDouble);
            var ts = TimeSpan.FromSeconds(rem);
            string compact = !IsOpen(true)?"Đã đóng":$"Còn {ts.Days}N {ts.Hours:00}G {ts.Minutes:00}P";
            if (factoryTabLimTimerTxt) factoryTabLimTimerTxt.text = compact;
            if (factoryTimerTxt) factoryTimerTxt.text = !IsOpen(factoryIsLimited)?"Bể đã đóng":factoryIsLimited ? $"⏱ Kết thúc sau {ts.Days}N {ts.Hours:00}G {ts.Minutes:00}P" : "Bể tiêu chuẩn";

            if (factoryToastGo && factoryToastGo.activeSelf && Time.unscaledTime >= factoryToastUntil)
                factoryToastGo.SetActive(false);
        }

        void TriggerScreenFlash(Color col, float alpha = 0.72f)
        {
            if (factoryFlash) factoryFlash.Flash(col, alpha);
        }

        void ShowFactoryToast(string msg)
        {
            if (!factoryToastGo || !factoryToastTxt) return;
            factoryToastTxt.text = msg;
            factoryToastGo.SetActive(true);
            factoryToastUntil = Time.unscaledTime + 2.6f;
        }

        readonly Dictionary<string,Sprite> shardIcons = new();

        Sprite ShardIcon(string aircraftId)
        {
            if (!string.IsNullOrEmpty(aircraftId))
            {
                if (!shardIcons.TryGetValue(aircraftId, out var sprite))
                    shardIcons[aircraftId] = sprite = Resources.Load<Sprite>("Workshop/Shards/" + aircraftId);
                if (sprite) return sprite;
            }
            EnsureParts();
            return partArt[3];
        }

        GachaResultItem ShardReward(string id, string title, GachaRarity rarity, int count, bool practice = false)
        {
            return new GachaResultItem
            {
                name = title, rarity = rarity, icon = ShardIcon(id), shardCount = count,
                sub = $"+{count} mảnh" + (practice ? " luyện tập" : "")
            };
        }

        Sprite RewardIcon(string id)
        {
            EnsureParts();
            int slot=Array.IndexOf(PartKeys,(id??"").Split('_')[0]);
            return slot<0?LoadUIIcon("Icon_Alloy"):MaterialIcon(slot);
        }

        GachaResultItem ServerReward(GachaPullItemDTO it)
        {
            if (it.kind == "shard")
            {
                return ShardReward(it.aircraftId, it.name, ParseServerRarity(it.rarity), it.qtyAdded);
            }
            var pd = it.kind == "aircraft" ? FindPlaneByAsset(it.aircraftId) : null;
            string sub = it.kind == "aircraft"
                ? (it.isNew ? "Phi cơ mới!" : it.shardsAdded>0?$"+{it.shardsAdded} mảnh":$"+1 bản phụ • +{it.goldAdded} Hợp kim")
                : $"×{Mathf.Max(1, it.qtyAdded)} • +{it.goldAdded} Hợp kim";
            return new GachaResultItem
            {
                name = it.name,
                sub = sub,
                rarity = ParseServerRarity(it.rarity),
                icon = pd ? pd.icon : RewardIcon(it.itemId),
                materialTier=ItemGrade(it.itemId),
                isNew = it.isNew,
                plane = it.kind=="aircraft"?pd:null,
                isPlane = it.kind == "aircraft"
            };
        }

        void DoGachaPull(int count)
        {
            if (factoryPullBusy || pendingRewards != null || factoryResultOverlay.gameObject.activeSelf) return;
            bool lim = factoryIsLimited;

            var rule=Banner(lim);
            if(!IsOpen(lim) && !AuthClient.HasPending){ShowFactoryToast("Bể quay đã đóng hoặc chưa tải xong.");return;}
            // Khi đã đăng nhập: quay 100% ở Server Go (crypto/rand + lưu MongoDB + sổ cái ledger)
            if (AuthClient.LoggedIn)
            {
                var pending=AuthClient.PendingDraw;
                if(pending!=null && (pending.count!=count || pending.bannerId!=rule.bannerId))return;
                BeginDraw(lim,count);
                string bannerId = rule.bannerId;
                StartCoroutine(AuthClient.PullGacha(bannerId, count, (ok, resp, err) =>
                {
                    if(!this)return;
                    var received=Time.realtimeSinceStartupAsDouble;
                    bool visible=menu && factoryScreen.gameObject.activeInHierarchy;
                    EndDraw(visible && ok && resp!=null);
                    if(!visible)
                    {
                        if(ok && resp!=null && menu)ApplyServerBootstrapToUI();
                        return;
                    }
                    if (!ok || resp == null)
                    {
                        Sfx.PlayUI("Alarm", 0.34f);
                        Debug.Log($"Gacha ×{count} unconfirmed pending={AuthClient.HasPending} elapsed={(received-drawStarted)*1000:F0}ms");
                        ShowFactoryToast(AuthClient.HasPending ? "Chưa xác nhận. Nhấn XÁC NHẬN LẠI để kiểm tra cùng lượt." : err);
                        return;
                    }
                    ApplyServerBootstrapToUI(true);

                    EnsureParts();
                    var results = new List<GachaResultItem>(resp.results.Length);
                    foreach (var it in resp.results) results.Add(ServerReward(it));
                    PresentRewards(results, lim);
                    Debug.Log($"Gacha ×{count} response={(received-drawStarted)*1000:F0}ms ui={(Time.realtimeSinceStartupAsDouble-received)*1000:F0}ms");
                }));
                return;
            }

            int ticketCost = count;
            int altCost = count==10 ? rule.tenCost : rule.singleCost;

            if (lim)
            {
                if (limTickets >= ticketCost) limTickets -= ticketCost;
                else if (playerGem >= altCost) playerGem -= altCost;
                else { Sfx.PlayUI("Alarm", 0.34f); ShowFactoryToast("Không đủ Vé Siêu Hạn (✦) hoặc Tinh thể (◆)!"); return; }
            }
            else
            {
                if (stdTickets >= ticketCost) stdTickets -= ticketCost;
                else if (playerGold >= altCost) playerGold -= altCost;
                else { Sfx.PlayUI("Alarm", 0.34f); ShowFactoryToast("Không đủ Vé Thường (⬡) hoặc Hợp kim (◈)!"); return; }
            }

            var localResults = new List<GachaResultItem>(count);
            string streakKey=lim?"BB_PracticeLimStreak":"BB_PracticeStdStreak";
            int streak=PlayerPrefs.GetInt(streakKey,0);
            for (int i = 0; i < count; i++)
            {
                bool forceAPlus=streak>=9;
                var item = RollOne(lim, forceAPlus);
                streak=item.rarity==GachaRarity.Material?streak+1:0;
                PlayerPrefs.SetInt(streakKey,streak);
                localResults.Add(item);
                gachaHistory.Insert(0, $"[{(lim ? "SIÊU HẠN" : "THƯỜNG")}] {RarityTag(item.rarity)} — {item.name}{(item.isNew ? " (MỚI!)" : "")}");
            }

            SaveFactoryState();
            RefreshFactory();
            PresentRewards(localResults, lim);
        }

        static GachaRarity ParseServerRarity(string r) => r switch
        {
            "SSR" => GachaRarity.SSR,
            "S" => GachaRarity.S,
            "A" => GachaRarity.A,
            "B" => GachaRarity.B,
            _ => GachaRarity.Material
        };

        GachaResultItem RollOne(bool lim,bool forceAPlus)
        {
            var rule=Banner(lim);
            int pity=lim?++limPity:++stdPity;
            float roll=UnityEngine.Random.value;
            bool top=pity>=rule.pityMax || roll<rule.rateTop;
            var target=lim?limTargetAsset:stdTargetAsset;
            float x=roll-rule.rateHigh-rule.rateTop;
            var pool=top?rule.topPool:rule.highPool;
            if(!top && x>=0)
            {
                if(x>=.40f && !forceAPlus)return MakeMaterialResult(lim);
                var tier=lim?(x<.12f?GachaRarity.SSR:x<.28f?GachaRarity.S:GachaRarity.A)
                    :(x<.14f?GachaRarity.S:GachaRarity.A);
                var candidates=tier==(lim?GachaRarity.SSR:GachaRarity.S)?rule.topPool:Array.FindAll(pool,id=>PlaneTier(id)==tier);
                string model=target;
                if(x<.40f && (Array.IndexOf(candidates,target)<0 || UnityEngine.Random.value>=rule.upChance))
                {
                    var others=Array.FindAll(candidates,id=>id!=target);
                    if(others.Length>0)model=others[UnityEngine.Random.Range(0,others.Length)];
                }
                var plane=FindPlaneByAsset(model);
                int qty=PlaneTier(model)==GachaRarity.SSR?5:PlaneTier(model)==GachaRarity.S?4:3;
                SavePracticeItem("shard_"+model,qty);
                return ShardReward(model, "Mảnh " + plane.title, PlaneTier(model), qty, true);
            }
            if(top){if(lim)limPity=0;else stdPity=0;}
            else if(lim){
                var tier=UnityEngine.Random.value<23f/43?GachaRarity.S:GachaRarity.A;
                pool=Array.FindAll(pool,id=>PlaneTier(id)==tier);
            }
            bool eligible=Array.IndexOf(pool,target)>=0;
            string pick;
            if(eligible && ((lim && limGuaranteedUp) || UnityEngine.Random.value<rule.upChance))pick=target;
            else {
                var choices=Array.FindAll(pool,x=>x!=target);
                pick=choices[UnityEngine.Random.Range(0,choices.Length)];
            }
            if(lim && top)limGuaranteedUp=pick!=target;
            return MakePlaneResult(pick,PlaneTier(pick));
        }

        GachaResultItem MakePlaneResult(string asset, GachaRarity rarity)
        {
            var p = FindPlaneByAsset(asset);
            bool isNew = ownedPlanes.Add(asset);
            if (!isNew) SavePracticeItem("copy_"+asset,1);
            if (!isNew) playerGold += rarity == GachaRarity.SSR ? 800 : rarity == GachaRarity.S ? 400 : 180;
            return new GachaResultItem
            {
                name = p ? p.title : asset,
                sub = isNew ? "Phi cơ mới!" : "+1 bản phụ • +Hợp kim",
                rarity = rarity,
                icon = p ? p.icon : null,
                isNew = isNew,
                plane = p,
                isPlane = true
            };
        }

        GachaResultItem MakeMaterialResult(bool lim)
        {
            int key=UnityEngine.Random.Range(0,3),qty=4;
            if(UnityEngine.Random.Range(0,5)==0){
                int role=FindPlaneByAsset(lim?limTargetAsset:stdTargetAsset).roleId;
                if(UnityEngine.Random.value<.5f)role=(role+UnityEngine.Random.Range(0,5))%6+1;
                key=role+2;qty=2;
            }
            int roll=UnityEngine.Random.Range(0,100),tier=roll<65?1:roll<93?2:3;
            string id=PartKeys[key]+"_"+tier;
            SavePracticeItem(id,qty);
            int bonus = UnityEngine.Random.Range(lim ? 120 : 80, lim ? 260 : 180);
            playerGold += bonus;
            return new GachaResultItem
            {
                name = materialNames[key]+" "+Roman[tier-1],
                sub = $"×{qty} • +{bonus} Hợp kim",
                rarity = GachaRarity.Material,
                icon = RewardIcon(id),
                materialTier=tier,
                isNew = false,
                isPlane = false
            };
        }

        static string RarityTag(GachaRarity r) => r switch
        {
            GachaRarity.SSR => "SSR",
            GachaRarity.S => "BẬC S",
            GachaRarity.A => "BẬC A",
            GachaRarity.B => "BẬC B",
            _ => "VẬT PHẨM"
        };

        static Color RarityColor(GachaRarity r) => r switch
        {
            GachaRarity.SSR => FacOrange,
            GachaRarity.S => FacGold,
            GachaRarity.A => FacSky,
            GachaRarity.B => FacCyan,
            _ => Slate
        };

        void ShowGachaResults(List<GachaResultItem> items, bool lim)
        {
            for (int i = factoryResultGrid.childCount - 1; i >= 0; i--)
                Destroy(factoryResultGrid.GetChild(i).gameObject);

            factoryResultBoxBorder.color = lim ? FacGold : FacCyan;
            factoryResultTitleTxt.text = lim ? "KẾT QUẢ QUAY SIÊU HẠN" : "KẾT QUẢ QUAY";
            factoryResultSubTxt.text = items.Count == 1 ? "Bạn đã nhận được vật phẩm sau" : $"Tổng hợp {items.Count} lần quay — Đã lưu tự động";
            var closeResBtn = factoryResultOverlay.GetComponentInChildren<Button>();
            if (closeResBtn)
            {
                closeResBtn.GetComponent<Image>().color = FacGold;
                var ct = closeResBtn.GetComponentInChildren<Text>();
                if (ct) ct.color = lim ? new Color(.18f, .07f, .01f) : Ink;
            }

            if (items.Count == 1)
            {
                BuildResultCard(items[0], Vector2.zero, new Vector2(360, 340), 0f, true);
            }
            else
            {
                for (int i = 0; i < items.Count; i++)
                {
                    int col = i % 5, row = i / 5;
                    var pos = new Vector2((col - 2) * 238, row == 0 ? 108 : -108);
                    BuildResultCard(items[i], pos, new Vector2(222, 196), i * 0.045f, false);
                }
            }
            factoryResultOverlay.gameObject.SetActive(true);
        }

        void BuildResultCard(GachaResultItem item, Vector2 pos, Vector2 size, float delay, bool big)
        {
            bool shard = item.shardCount > 0;
            var col = shard && item.rarity == GachaRarity.SSR ? new Color(.82f,.54f,1f) : RarityColor(item.rarity);
            var edge = Img(factoryResultGrid, Mid, pos, size, col);
            var bg = Img(edge.transform, Mid, Vector2.zero, size - new Vector2(6, 6), new Color(.06f, .09f, .16f, .98f));

            var tag = Img(bg.transform, Top, new Vector2(0, -10), new Vector2(big ? 110 : 78, 22), col);
            var tt = Txt(tag.transform, Mid, Vector2.zero, new Vector2(big ? 104 : 74, 20), RarityTag(item.rarity), 11, item.rarity == GachaRarity.Material ? Color.white : Ink, TextAnchor.MiddleCenter, true); NoShadow(tt);

            if (item.icon)
            {
                var iconSize = shard ? Vector2.one * (big ? 188 : 102)
                    : big ? new Vector2(220, 150) : new Vector2(138, 86);
                var ic = Img(bg.transform, Mid, new Vector2(0, big ? 16 : shard ? 8 : 12), iconSize, Color.white);
                ic.type = Image.Type.Simple;
                ic.preserveAspect = true;
                ic.sprite = item.icon;
                GradeMark(ic,item.materialTier);
                if (shard)
                {
                    var badge = Img(bg.transform, Mid, big ? new Vector2(93,-51) : new Vector2(60,-23),
                        big ? new Vector2(66,34) : new Vector2(46,26), Ink);
                    var qty = Txt(badge.transform, Mid, Vector2.zero, badge.rectTransform.sizeDelta,
                        $"×{item.shardCount}", big ? 25 : 19, col, TextAnchor.MiddleCenter, true);
                    NoShadow(qty);
                }
            }
            else
            {
                var alloyIc = Img(bg.transform, Mid, new Vector2(0, big ? 18 : 12), big ? new Vector2(140, 140) : new Vector2(88, 88), Color.white);
                alloyIc.preserveAspect = true; alloyIc.sprite = LoadUIIcon("Icon_Alloy");
            }

            if (item.isNew)
            {
                var nw = Img(bg.transform, new Vector2(1, 1), new Vector2(-8, -8), new Vector2(46, 20), new Color(.94f, .24f, .38f));
                var nt = Txt(nw.transform, Mid, Vector2.zero, new Vector2(42, 18), "MỚI", 10, Color.white, TextAnchor.MiddleCenter, true); NoShadow(nt);
            }

            var nm = Txt(bg.transform, Bottom, new Vector2(0, big ? 44 : 28), new Vector2(size.x - 16, 26), item.name, big ? 24 : 16, Color.white, TextAnchor.MiddleCenter, true); NoShadow(nm);
            var sb = Txt(bg.transform, Bottom, new Vector2(0, big ? 18 : 8), new Vector2(size.x - 16, 20), shard ? "Ghép tại Xưởng" : item.sub, big ? 15 : 11, item.isNew ? Gold : Dim, TextAnchor.MiddleCenter); NoShadow(sb);

            var cg = edge.gameObject.AddComponent<CanvasGroup>();
            var pop = edge.gameObject.AddComponent<GachaRevealPop>();
            pop.target = edge.rectTransform; pop.group = cg; pop.delay = delay;
        }

        void OpenRatesModal()
        {
            factoryInfoBoxBorder.color = factoryIsLimited ? FacGold : FacCyan;
            factoryInfoTitleTxt.text = factoryIsLimited ? "TỈ LỆ & QUY TẮC — SIÊU HẠN" : "TỈ LỆ & QUY TẮC — THƯỜNG";
            var targetP = FindPlaneByAsset(factoryIsLimited ? limTargetAsset : stdTargetAsset);
            string tName = targetP ? targetP.title.ToUpperInvariant() : (factoryIsLimited ? limTargetAsset : stdTargetAsset).ToUpperInvariant();
            var b=Banner(factoryIsLimited);
            string top=factoryIsLimited?"SSR":"S";

            var rates=factoryIsLimited?"SSR 0,7%   •   S 2,3%   •   A 2%":"S 1%   •   A 4%";
            var pieces=factoryIsLimited?"SSR ×5  12%   •   S ×4  16%   •   A ×3  12%":"S ×4  14%   •   A ×3  26%";
            factoryInfoBodyTxt.text=$"<b>Mục tiêu {tName}</b>  •  {Percent(b.upChance)} khi trúng cùng hạng.\n"+
                $"Nguyên chiếc    {rates}\nMảnh phi cơ     {pieces}\n"+
                "Linh kiện ×4  44%    •    Đá ×2  11% (50% đúng vai trò)\n"+
                "Cấp I / II / III    65% / 28% / 7%   •   Cấp IV và V chỉ ghép.\n\n"+
                $"Đảm bảo một {top} trong {b.pityMax} lượt. Mảnh không đặt lại bảo hiểm.\n"+
                "Sau 9 lượt chỉ nhận nguyên liệu, lượt sau có phi cơ hoặc mảnh.\n"+
                "Phi cơ trùng thành bản phụ dùng để đột phá."+
                (factoryIsLimited?$"\nNếu SSR lệch mục tiêu, SSR kế tiếp chắc chắn là {tName}.":"");
            factoryInfoModal.gameObject.SetActive(true);
        }

        void OpenHistoryModal()
        {
            if(AuthClient.LoggedIn)
            {
                gachaHistory.Clear();
                if (AuthClient.RecentLogs != null)
                    foreach (var lg in AuthClient.RecentLogs)
                    {
                        if(gachaHistory.Count>=12)break;
                        if (lg?.results == null) continue;
                        string bTag = lg.bannerId == "lim_s1" ? "SIÊU HẠN" : "THƯỜNG";
                        foreach (var r in lg.results)
                            if (r != null)
                                gachaHistory.Add($"[{bTag}] {r.rarity} — {r.name}{(r.isNew ? " (MỚI!)" : r.kind=="aircraft" && r.shardsAdded==0?" (Bản phụ)":$" ×{Math.Max(r.shardsAdded,r.qtyAdded)}")}");
                    }
            }
            factoryInfoBoxBorder.color = factoryIsLimited ? FacGold : FacCyan;
            factoryInfoTitleTxt.text = "LỊCH SỬ QUAY GẦN ĐÂY";
            factoryInfoBodyTxt.text = gachaHistory.Count == 0
                ? "Chưa có lượt quay nào.\n\nHãy bấm <b>QUAY ×1</b> hoặc <b>×10</b> để thử vận may ngay!"
                : string.Join("\n", gachaHistory.GetRange(0, Math.Min(12, gachaHistory.Count)));
            factoryInfoModal.gameObject.SetActive(true);
        }
    }
}
