#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace BayBay
{
    public partial class HUD
    {
        // Preview synthetic rewards only. Never spend tickets, alter pity, or grant ownership.
        IEnumerator CheckSummon(string dir)
        {
            yield return null;
            Directory.CreateDirectory(dir);
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-roleTest")>=0)
            {
                yield return CheckRoles(dir);
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-workshopTest")>=0)
            {
                yield return CheckWorkshop(dir);
                yield break;
            }
            SetStep(MenuStep.Factory);
            var ui = GetComponent<Canvas>();
            var cam = new GameObject("QA").AddComponent<Camera>();
            cam.depth = 99;
            cam.transform.position = new Vector3(0, -1000, 0);
            cam.farClipPlane = 50;
            var target = new RenderTexture(960,540,24);
            cam.targetTexture = target;
            ui.renderMode = RenderMode.ScreenSpaceCamera;
            ui.worldCamera = cam;
            ui.planeDistance = 10;
            void Shot(string label)
            {
                var prev = RenderTexture.active;
                Canvas.ForceUpdateCanvases();
                foreach (var c in Camera.allCameras)
                    if (c.targetTexture == factoryStage3D.OutputTexture) c.Render();
                cam.Render();
                RenderTexture.active = target;
                var tex = new Texture2D(960,540,TextureFormat.RGB24,false);
                tex.ReadPixels(new Rect(0,0,960,540),0,0);
                File.WriteAllBytes(Path.Combine(dir,label+".png"),tex.EncodeToPNG());
                Destroy(tex);
                RenderTexture.active = prev;
            }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-evolutionTest") >= 0)
            {
                int equipped=MatchManager.Selected;
                SetStep(MenuStep.Workshop);
                OpenWorkshop(true);
                bool ok=true;
                foreach (var id in new[]{"PhantomX","Seraph","Inferno","XichUng","SaoBang","ThietGiap","Mirage"})
                {
                    SelectWorkPlane(System.Array.FindIndex(workList,p=>p.name==id));
                    int count=AircraftEvolution.MaxStage(id);
                    ok &= formChoices[4].gameObject.activeSelf==(count==5);
                    for(int i=0;i<count;i++)
                    {
                        formChoices[i].GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                        yield return null;
                        ok &= formPicker.gameObject.activeSelf && previewStar==i+1 && !deployed;
                        Shot(id+"-T"+(i+1));
                    }
                    var toggle=poseLabel.GetComponentInParent<UnityEngine.UI.Button>();
                    toggle.onClick.Invoke();
                    yield return null;
                    Shot(id+"-deployed");
                    ok &= deployed;
                    toggle.onClick.Invoke();
                    ok &= !deployed;
                }
                SelectWorkPlane(System.Array.FindIndex(workList,p=>p.name=="Kite"));
                ok &= !formPicker.gameObject.activeSelf && MatchManager.Selected==equipped;
                Debug.Log($"EVOLUTION QA ok={ok}");
                Application.Quit(ok ? 0 : 1);
                yield break;
            }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-shardTest") >= 0)
            {
                var seen = new HashSet<Sprite>();
                var cards = new List<GachaResultItem>();
                bool passed = true;
                foreach (var aircraft in AircraftCatalogSync.ActiveItems)
                {
                    var p = FindPlaneByAsset(aircraft.id);
                    int n = aircraft.rarity == "SSR" ? 5 : aircraft.rarity == "S" ? 4 : 3;
                    var dto = new GachaPullItemDTO { kind="shard", aircraftId=aircraft.id,
                        itemId="shard_"+aircraft.id, name="Mảnh "+p.title, rarity=aircraft.rarity, qtyAdded=n };
                    var reward = ServerReward(dto);
                    passed &= reward.icon && reward.icon.name == aircraft.id && reward.icon != p.icon
                        && seen.Add(reward.icon) && !reward.isPlane && !reward.plane && reward.shardCount == n;
                    cards.Add(reward);
                }
                passed &= seen.Count == 14;
                var single = cards.Find(item => item.rarity == GachaRarity.SSR);
                PresentRewards(new List<GachaResultItem>{single},true);
                while (pendingRewards != null) yield return null;
                yield return new WaitForSecondsRealtime(.65f);
                passed &= factoryResultGrid.childCount == 1;
                Shot("single");
                factoryResultOverlay.gameObject.SetActive(false);
                var whole = ServerReward(new GachaPullItemDTO {kind="aircraft", aircraftId="Anvil",
                    name="Anvil", rarity="A", isNew=true});
                passed &= whole.isPlane && whole.icon == FindPlaneByAsset("Anvil").icon;
                var ten = cards.GetRange(0,9);
                ten.Add(whole);
                ShowGachaResults(ten,true);
                yield return new WaitForSecondsRealtime(1f);
                passed &= factoryResultGrid.childCount == 10;
                Shot("ten");
                factoryResultOverlay.gameObject.SetActive(false);
                SetStep(MenuStep.Workshop);
                OpenWorkshop(true);
                foreach(var p in mm.config.planes)
                {
                    SelectWorkPlane(System.Array.IndexOf(workList,p));
                    passed &= shardPlane.sprite == ShardIcon(p.name) && actionArt.sprite == shardPlane.sprite;
                }
                yield return null;
                Shot("assembly");
                Debug.Log($"SHARD QA icons={seen.Count} ok={passed}");
                Application.Quit(passed ? 0 : 1);
                yield break;
            }
            // Local disposable API fixture only. It contains no real accounts.
            if(AuthClient.ServerUrl=="http://127.0.0.1:18765" && System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-factoryApiTest")>=0)
            {
                string id="QA"+System.Guid.NewGuid().ToString("N").Substring(0,9);
                bool ok=false;
                yield return AuthClient.Register(id,id+"@example.invalid",System.Guid.NewGuid().ToString("N"),(success,msg)=>ok=success);
                if(ok)yield return AuthClient.FetchBootstrap((success,msg)=>ok=success);
                if(!ok){Debug.LogError("FACTORY API login failed");Application.Quit(1);yield break;}
                ApplyServerBootstrapToUI();
                ok=AuthClient.OwnedAircrafts.Length==3 && !AuthClient.Owns("Inferno") && StdSelectable.Length==8 && LimSelectable.Length==3;
                SetStep(MenuStep.Aircraft);Pick(System.Array.FindIndex(mm.config.planes,p=>p.name=="Inferno"));
                ok &= mm.config.planes[MatchManager.Selected].name!="Inferno";
                yield return null; Shot("locked");
                SetStep(MenuStep.Factory);
                factoryIsLimited=true;RefreshFactory();
                SelectFactoryTarget("PhantomX",true);
                while(factoryPullBusy)yield return null;
                ok &= limTargetAsset=="PhantomX";
                yield return null;Shot("banner");
                if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-delayTest")>=0)
                {
                    double started=Time.realtimeSinceStartupAsDouble;
                    DoGachaPull(1);
                    double elapsed=(Time.realtimeSinceStartupAsDouble-started)*1000;
                    ok &= waitingDraw && summonOverlay.gameObject.activeInHierarchy && pendingRewards==null;
                    Debug.Log($"DRAW instant={elapsed:F2}ms wait={waitingDraw} ok={ok}");
                    DoGachaPull(10);
                    yield return new WaitForSecondsRealtime(2.12f);
                    ok &= waitingDraw && pendingRewards==null && !summonBadge.gameObject.activeSelf;
                    Shot("charge");
                    while(factoryPullBusy)yield return null;
                    ok &= pendingRewards==null && AuthClient.HasPending && !summonOverlay.gameObject.activeSelf;
                    Debug.Log($"DRAW lost response ok={ok} pending={AuthClient.HasPending}");
                    Shot("retry");
                    SetStep(MenuStep.LobbyHub);
                    SetStep(MenuStep.Factory);
                    DoGachaPull(1);
                    while(factoryPullBusy)yield return null;
                    ok &= !AuthClient.HasPending && pendingRewards!=null && limTickets==3 && AuthClient.RecentLogs.Length==1;
                    SkipSummon();
                    yield return null;
                    ok &= factoryResultGrid.childCount==1;
                    factoryResultOverlay.gameObject.SetActive(false);
                    SetFactoryTab(false);
                    DoGachaPull(10);
                    SkipSummon();
                    ok &= waitingDraw && !factoryResultOverlay.gameObject.activeSelf && pendingRewards==null;
                    while(factoryPullBusy)yield return null;
                    yield return null;
                    ok &= !AuthClient.HasPending && stdTickets==2 && AuthClient.RecentLogs.Length==2 &&
                        factoryResultGrid.childCount==10 && factoryResultOverlay.gameObject.activeSelf;
                    yield return new WaitForSecondsRealtime(.8f);
                    Shot("ten");
                    factoryResultOverlay.gameObject.SetActive(false);
                    OpenHistoryModal();
                    ok &= gachaHistory.Count==11;
                    factoryInfoModal.gameObject.SetActive(false);
                    SetFactoryTab(true);
                    DoGachaPull(10);
                    while(factoryPullBusy) yield return null;
                    ok &= !AuthClient.HasPending && !waitingDraw && pendingRewards==null && !summonOverlay.gameObject.activeSelf &&
                          limTickets==3 && AuthClient.RecentLogs.Length==2;
                    Debug.Log($"DRAW complete ok={ok} std={stdTickets} lim={limTickets} logs={AuthClient.RecentLogs.Length}");
                    Application.Quit(ok?0:1);yield break;
                }
                DoGachaPull(1);
                while(factoryPullBusy)yield return null;
                ok &= pendingRewards!=null && highlights.Count==1 && highlights[0].plane && highlights[0].plane.name=="PhantomX" &&
                    AuthClient.GetItemQty("ticket_lim")==3 && AuthClient.Owns("PhantomX") && !AuthClient.HasPending;
                yield return new WaitForSecondsRealtime(2.8f);Shot("online");
                yield return AuthClient.Equip("PhantomX",(success,msg)=>ok &= success);
                Debug.Log($"FACTORY API ok={ok} owned={AuthClient.OwnedAircrafts.Length} equipped={AuthClient.CurrentProfile.selectedAircraftId} tickets={limTickets}");
                Application.Quit(ok?0:1);yield break;
            }
            var alloy = new GachaResultItem { name="Thép hàng không", sub="+120 Hợp kim" };
            var batch = new List<GachaResultItem>();
            foreach (var id in new[]{"Kite","PhantomX","Seraph","Inferno","Mirage","Anvil","XichUng"})
            {
                var p = FindPlaneByAsset(id);
                batch.Add(new GachaResultItem { name=p.title, plane=p, icon=p.icon, isPlane=true,
                    rarity=PlaneTier(id), isNew=true, sub="Phi cơ mới!" });
            }
            batch.Add(batch[0]); batch.Add(alloy); batch.Add(alloy);
            PresentRewards(batch,true);
            int last = -1;
            while (pendingRewards != null)
            {
                if (last != revealIndex && celebrated && revealTime > 1.49f)
                {
                    last = revealIndex;
                    Debug.Log("REVEAL " + highlights[last].plane.name);
                    Shot(highlights[last].plane.name);
                }
                yield return null;
            }
            yield return new WaitForSecondsRealtime(.9f);
            Shot("results");
            Debug.Log("REVEAL cards=" + factoryResultGrid.childCount);
            factoryResultOverlay.gameObject.SetActive(false);
            PresentRewards(new List<GachaResultItem>{alloy},false);
            yield return new WaitForSecondsRealtime(.84f);
            Shot("material");
            while (pendingRewards != null) yield return null;
            yield return null;
            Debug.Log("REVEAL material=" + factoryResultGrid.childCount);
            factoryResultOverlay.gameObject.SetActive(false);
            PresentRewards(batch,true);
            yield return new WaitForSecondsRealtime(.35f);
            SkipSummon();
            yield return null;
            Debug.Log("REVEAL skip=" + factoryResultGrid.childCount + " visible=" + factoryResultOverlay.gameObject.activeSelf);
            factoryResultOverlay.gameObject.SetActive(false);
            yield return new WaitForSecondsRealtime(.5f);
            Shot("restored");
            Application.Quit();
        }
    }
}
#endif
