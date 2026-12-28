using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BayBay
{
    public partial class HUD
    {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void BootSummonTest()
        {
            var args = System.Environment.GetCommandLineArgs();
            int index = System.Array.IndexOf(args, "-summonTest");
            if (index >= 0 && index+1 < args.Length && I) I.StartCoroutine(I.CheckSummon(args[index+1]));
        }
#endif
        RectTransform summonOverlay;
        Image summonGlow, summonIcon, summonProgress, summonBadge;
        Text summonName, summonStatus, summonTier, summonIndex;
        List<GachaResultItem> pendingRewards;
        readonly List<GachaResultItem> highlights = new();
        int revealIndex;
        float revealTime;
        bool revealLimited, arrived, celebrated;

        bool waitingDraw, skipRequested;
        double drawStarted;
        float precharge;
        Button skipButton;
        Text skipCaption;
        Image summonArt;
        void PrepareSummon()
        {
            if(summonOverlay || !factoryStage3D || !factoryStage3D.OutputTexture)return;
            factoryStage3D.PrepareGate();
            Sfx.PrepareSummon(mm.config.planes);
            BuildSummon();
        }

        void BeginDraw(bool limited,int count)
        {
            drawStarted=Time.realtimeSinceStartupAsDouble;
            SetDrawBusy(true);
            waitingDraw=true;
            skipRequested=false;
            precharge=0;
            Sfx.StopSummon();
            Sfx.Summon(0,"Charge",.42f);
            if(!summonOverlay){ShowFactoryToast("Đang xác nhận lượt quay…");return;}
            var color=limited ? FacGold : FacCyan;
            summonArt.sprite=factoryMainBgImg.sprite;
            summonIndex.text=(limited?"TRIỆU HỒI SIÊU HẠN":"NHÀ MÁY CHẾ TẠO")+"    /    ×"+count;
            summonName.text="";
            summonStatus.text=AuthClient.HasPending ? "ĐANG XÁC NHẬN LẠI LƯỢT QUAY" : "ĐANG TÍCH NĂNG LƯỢNG";
            summonStatus.color=Color.Lerp(color,Color.white,.38f);
            summonBadge.gameObject.SetActive(false);
            summonIcon.enabled=false;
            GradeMark(summonIcon,0);
            summonGlow.color=new Color(color.r,color.g,color.b,.38f);
            summonProgress.color=color;
            summonProgress.rectTransform.localScale=new Vector3(.04f,1,1);
            skipButton.interactable=true;
            skipCaption.text="BỎ QUA  >>";
            summonOverlay.gameObject.SetActive(true);
            factoryFlash.transform.SetAsLastSibling();
            factoryStage3D.BeginReveal(null,limited,color);
            factoryStage3D.FrameReveal(.1f,0,false,false);
        }

        void TickDraw()
        {
            if(!summonOverlay)return;
            if(UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame==true) SkipSummon();
            float elapsed=(float)(Time.realtimeSinceStartupAsDouble-drawStarted);
            float wave=Mathf.Sin(elapsed*4.5f);
            precharge=Mathf.Clamp01(.1f+elapsed*1.16f);
            precharge=Mathf.Min(precharge,.77f+.065f*wave);
            factoryStage3D.FrameReveal(precharge,0,false,false);
            summonProgress.rectTransform.localScale=new Vector3(.05f+.22f*precharge,1,1);
            if(elapsed>2) summonStatus.text="ĐANG CHỜ MÁY CHỦ XÁC NHẬN LƯỢT QUAY";
        }

        void EndDraw(bool reveal)
        {
            waitingDraw=false;
            SetDrawBusy(false);
            if(reveal && summonOverlay && !skipRequested)return;
            Sfx.StopSummon();
            if(summonOverlay)
            {
                summonOverlay.gameObject.SetActive(false);
                factoryStage3D.EndReveal();
            }
            if(!reveal)skipRequested=false;
            precharge=0;
        }

        void BuildSummon()
        {
            summonOverlay = Full("Summon", factoryScreen);
            var backdrop = summonOverlay.gameObject.AddComponent<Image>();
            backdrop.color = new Color(.018f, .029f, .07f, 1);
            backdrop.raycastTarget = true;
            var art = Full("Backdrop", summonOverlay).gameObject.AddComponent<Image>();
            summonArt=art;
            art.sprite = factoryMainBgImg.sprite;
            art.color = new Color(.36f, .45f, .61f, .4f);
            art.raycastTarget = false;
            summonGlow = Img(summonOverlay, Mid, new Vector2(0,80), new Vector2(1510,1080), Color.white);
            summonGlow.sprite = factoryGlowSprite;
            summonGlow.type = Image.Type.Simple;

            var view = Rect("Launch camera", summonOverlay, Mid, new Vector2(0,48), new Vector2(1344,1008))
                .gameObject.AddComponent<RawImage>();
            view.texture = factoryStage3D.OutputTexture;
            view.raycastTarget = false;
            summonIcon = Img(summonOverlay, Mid, new Vector2(0,60), new Vector2(290,290), Color.white);
            summonIcon.sprite = LoadUIIcon("Icon_Alloy");
            summonIcon.type = Image.Type.Simple;
            summonIcon.preserveAspect = true;

            var shade = Img(summonOverlay, Bottom, Vector2.zero, new Vector2(1920,226), new Color(.018f,.029f,.07f,.96f));
            shade.sprite = null;
            var fade = Img(summonOverlay, Bottom, new Vector2(0,226), new Vector2(1920,210), Color.white);
            fade.sprite = MakeVertGradSprite(shade.color, new Color(.018f,.029f,.07f,0));
            fade.type = Image.Type.Simple;
            summonIndex = Txt(summonOverlay, new Vector2(0,1), new Vector2(66,-54), new Vector2(740,48),
                "", 23, Color.white, TextAnchor.MiddleLeft, true);
            skipButton=MakeSmallOutlineBtn(summonOverlay, new Vector2(1,1), new Vector2(-64,-48),
                new Vector2(170,56), "BỎ QUA  >>", SkipSummon);
            skipCaption=skipButton.GetComponentInChildren<Text>(true);
            summonBadge = Img(summonOverlay, Bottom, new Vector2(0,242), new Vector2(220,42), FacGold);
            summonTier = Txt(summonBadge.transform, Mid, Vector2.zero, new Vector2(215,40),
                "", 20, Ink, TextAnchor.MiddleCenter, true);
            NoShadow(summonTier);
            summonName = Txt(summonOverlay, Bottom, new Vector2(0,142), new Vector2(1500,94),
                "", 64, Color.white, TextAnchor.MiddleCenter, true);
            summonStatus = Txt(summonOverlay, Bottom, new Vector2(0,94), new Vector2(1200,42),
                "", 26, Color.white, TextAnchor.MiddleCenter, true);
            var rail = Img(summonOverlay, Bottom, new Vector2(0,58), new Vector2(480,5), new Color(1,1,1,.16f));
            summonProgress = Img(rail.transform, new Vector2(0,.5f), Vector2.zero, new Vector2(480,5), FacCyan);
            summonOverlay.gameObject.SetActive(false);
        }

        // The roll is already committed. Presentation never rolls, awards or saves anything.
        void PresentRewards(List<GachaResultItem> results, bool limited)
        {
            if (!factoryStage3D || !factoryStage3D.OutputTexture)
            {
                ShowGachaResults(results, limited);
                return;
            }
            if(skipRequested)
            {
                skipRequested=false;
                ShowGachaResults(results,limited);
                return;
            }
            if (!summonOverlay) BuildSummon();
            summonArt.sprite=factoryMainBgImg.sprite;
            pendingRewards = results;
            revealLimited = limited;
            highlights.Clear();
            foreach (var item in results)
            {
                if (!item.plane || !item.plane.prefab || highlights.Exists(h => h.plane == item.plane)) continue;
                highlights.Add(item);
            }
            highlights.Sort((a,b) => a.rarity != b.rarity ? b.rarity.CompareTo(a.rarity) : b.isNew.CompareTo(a.isNew));
            if (highlights.Count == 0) highlights.Add(results[0]);
            summonOverlay.gameObject.SetActive(true);
            factoryFlash.transform.SetAsLastSibling();
            revealIndex = 0;
            StartHighlight();
        }

        void StartHighlight()
        {
            var item = highlights[revealIndex];
            var tint = item.rarity == GachaRarity.Material ? new Color(.73f,.83f,.94f) : RarityColor(item.rarity);
            arrived = celebrated = false;
            float start=precharge;
            precharge=0;
            revealTime=start*ChargeDuration(item);
            summonIndex.text = (revealLimited ? "TRIỆU HỒI SIÊU HẠN" : "NHÀ MÁY CHẾ TẠO")
                + (highlights.Count > 1 ? $"     /     {revealIndex+1:00}   ·   {highlights.Count:00}" : "");
            summonGlow.color = new Color(tint.r,tint.g,tint.b,.45f);
            summonBadge.color = summonProgress.color = tint;
            summonStatus.color = Color.Lerp(tint, Color.white, .33f);
            summonProgress.rectTransform.localScale = new Vector3(start*.22f,1,1);
            summonBadge.gameObject.SetActive(false);
            summonIcon.enabled = false;
            GradeMark(summonIcon,0);
            summonName.text = "";
            summonStatus.text = "ĐANG TÍCH NĂNG LƯỢNG";
            factoryStage3D.BeginReveal(item.plane, revealLimited, tint);
            factoryStage3D.FrameReveal(start,0,item.plane != null,item.rarity==GachaRarity.SSR);
            if(start>0)return;
            Sfx.StopSummon();
            Sfx.Summon(0,"Charge",.42f);
        }

        static float ChargeDuration(GachaResultItem item)=>item.rarity==GachaRarity.SSR ? 1.15f : item.plane ? .67f : .38f;

        void TickSummon()
        {
            if(waitingDraw){TickDraw();return;}
            if (pendingRewards == null) return;
            if (!factoryScreen.gameObject.activeInHierarchy) { FinishSummon(false); return; }
            if (UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                SkipSummon();
                return;
            }
            var item = highlights[revealIndex];
            bool rare = item.rarity == GachaRarity.SSR;
            float charge=ChargeDuration(item);
            float flight = rare ? 2.35f : item.isNew ? 1.85f : item.plane ? 1.42f : .93f;
            revealTime += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01((revealTime-charge)/flight);
            factoryStage3D.FrameReveal(Mathf.Clamp01(revealTime/charge),u,item.plane != null,rare);
            summonProgress.rectTransform.localScale = new Vector3(Mathf.Clamp01(revealTime/(charge+flight)),1,1);
            var fx = item.plane ? AircraftFX.Find(item.plane.name) : null;
            if (!arrived && revealTime >= charge)
            {
                arrived = true;
                factoryStage3D.TriggerSummonVFX((int)item.rarity);
                TriggerScreenFlash(RarityColor(item.rarity), rare ? .58f : .24f);
                if (item.plane) Sfx.Summon(3,fx?.Fly ?? "Fly",.49f);
                summonIcon.sprite=item.icon?item.icon:LoadUIIcon("Icon_Alloy");
                summonIcon.enabled = !item.plane;
                GradeMark(summonIcon,item.materialTier);
                summonBadge.gameObject.SetActive(true);
                summonTier.text = rare ? "★   SSR   ★" : RarityTag(item.rarity);
                summonName.text = item.name.ToUpperInvariant();
                summonStatus.text = item.isNew ? "ĐÃ MỞ KHÓA PHI CƠ MỚI" : item.sub;
            }
            if (!celebrated && u >= .36f)
            {
                celebrated = true;
                if (fx != null) Sfx.Summon(0,fx.Motor,.29f);
                if (rare || item.isNew)
                {
                    factoryStage3D.TriggerShockwave(fx?.Core ?? RarityColor(item.rarity),rare ? 98 : 46);
                    Sfx.Summon(4,fx?.E ?? "WinTone",.43f);
                }
            }
            if (arrived)
            {
                float scale = .72f + .28f * Mathf.SmoothStep(0,1,u*5);
                summonIcon.rectTransform.localScale = Vector3.one * scale;
                // HUD.Txt renders at 2x with a half-scale transform.
                summonName.rectTransform.localScale = Vector3.one * (.5f*scale);
            }
            if (u < 1) return;
            if (++revealIndex < highlights.Count) StartHighlight();
            else FinishSummon(true);
        }

        void SkipSummon()
        {
            if(!waitingDraw){FinishSummon(true);return;}
            skipRequested=true;
            skipCaption.text="ĐÃ BỎ QUA";
            skipButton.interactable=false;
            summonStatus.text="ĐANG CHỜ MÁY CHỦ XÁC NHẬN LƯỢT QUAY";
        }

        void FinishSummon(bool show)
        {
            if (pendingRewards == null) return;
            var results = pendingRewards;
            pendingRewards = null;
            Sfx.StopSummon();
            summonOverlay.gameObject.SetActive(false);
            factoryFlash.Flash(Color.clear, 0);
            factoryStage3D.EndReveal();
            factoryStage3D.ShowPlane(FindPlaneByAsset(revealLimited ? limTargetAsset : stdTargetAsset), revealLimited);
            if (show) ShowGachaResults(results, revealLimited);
        }
    }
}
