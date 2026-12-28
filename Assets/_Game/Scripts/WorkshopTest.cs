#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace BayBay
{
    public partial class HUD
    {
        IEnumerator CheckWorkshop(string dir)
        {
            if(AuthClient.ServerUrl!="http://127.0.0.1:18765"){Application.Quit(1);yield break;}
            string originalName=NetGame.PlayerName;
            var account="QA"+System.Guid.NewGuid().ToString("N").Substring(0,9);
            bool ok=false;
            yield return AuthClient.Register(account,account+"@example.invalid",System.Guid.NewGuid().ToString("N"),(success,msg)=>ok=success);
            if(ok)yield return AuthClient.FetchBootstrap((success,msg)=>ok=success);
            NetGame.PlayerName=originalName;
            PlayerPrefs.Save();
            if(!ok){Debug.LogError("Workshop login failed");Application.Quit(1);yield break;}
            ApplyServerBootstrapToUI();
            var before=AuthClient.OwnedAircrafts.Select(a=>JsonUtility.ToJson(a)).ToArray();
            int equipped=MatchManager.Selected;
            SetStep(MenuStep.LobbyHub);
            SetStep(MenuStep.Workshop);
            var view=new RenderTexture(1280,720,24);
            var camera=Camera.main;
            camera.targetTexture=view;
            var ui=GetComponent<Canvas>();
            ui.renderMode=RenderMode.ScreenSpaceCamera;
            ui.worldCamera=camera;
            ui.planeDistance=camera.nearClipPlane+.05f;
            void Shot(string name)
            {
                Canvas.ForceUpdateCanvases();
                var old=RenderTexture.active;
                foreach(var c in Camera.allCameras)
                    if(c.targetTexture==preview.GetComponent<RawImage>().texture)c.Render();
                camera.Render();
                RenderTexture.active=view;
                var tex=new Texture2D(view.width,view.height,TextureFormat.RGB24,false);
                tex.ReadPixels(new Rect(0,0,view.width,view.height),0,0);
                File.WriteAllBytes(Path.Combine(dir,name+".png"),tex.EncodeToPNG());
                Destroy(tex);
                RenderTexture.active=old;
            }
            yield return null;
            ok &= workList.Length==3 && workList.All(HasAirframe);
            Shot("fleet");
            quickUpgradeBtn.onClick.Invoke();
            yield return new WaitUntil(()=>!workBusy);
            ok &= pendingWork==null && !workConfirm.gameObject.activeSelf && dialogBody.text.Contains("Chưa đủ nguyên liệu");
            Shot("quick-empty");
            Back();
            ok &= partCostQty.All(label=>label.text=="0/1");
            tileRims[2].GetComponent<Button>().onClick.Invoke();
            workRows[1].GetComponent<Button>().onClick.Invoke();
            yield return null;
            ok &= factoryStage3D.DisplayedAircraft==workList[2].name && workPart==1;
            Shot("kite");
            workActionBtn.onClick.Invoke();
            yield return new WaitUntil(()=>!workBusy);
            ok &= workDialog.gameObject.activeSelf;
            Shot("upgrade");
            Back();
            workTabs[2].GetComponentInParent<Button>().onClick.Invoke();
            ok &= matPage.gameObject.activeSelf;
            Shot("materials");
            for(int gem=3;gem<9;gem++)
            {
                matTypes[gem].GetComponent<Button>().onClick.Invoke();
                ok &= matPics.All(pic=>pic.sprite==roleStones[gem-3]) && RewardIcon(PartKeys[gem]+"_2")==roleStones[gem-3];
                Shot("stones-"+gem);
            }
            ok &= roleStones.Distinct().Count()==6;
            matTypes[0].GetComponent<Button>().onClick.Invoke();
            workTabs[1].GetComponentInParent<Button>().onClick.Invoke();
            ok &= assembly && workList.Length==14 && !HasAirframe(workList[0]);
            workNext.onClick.Invoke();
            ok &= workIndex==4;
            workPrev.onClick.Invoke();
            ok &= workIndex==0;
            for(int i=0;i<workList.Length;i++)
            {
                SelectWorkPlane(i);
                yield return null;
                ok &= factoryStage3D.DisplayedAircraft==workList[i].name;
                Shot("assembly-"+factoryStage3D.DisplayedAircraft);
            }
            var mouse=new PointerEventData(EventSystem.current){position=new Vector2(32,32)};
            preview.OnPointerDown(mouse);
            mouse.delta=new Vector2(132,-23);
            mouse.position+=mouse.delta;
            preview.OnDrag(mouse);
            preview.OnPointerUp(mouse);
            ok &= factoryStage3D.WorkshopActive && !factoryStage3D.IsLooping;
            preview.OnPointerDown(mouse);
            preview.OnPointerUp(mouse);
            ok &= factoryStage3D.IsLooping;
            yield return new WaitForSecondsRealtime(.67f);
            Shot("flyby");
            yield return new WaitForSecondsRealtime(1.5f);
            ok &= !factoryStage3D.IsLooping;
            workActionBtn.onClick.Invoke();
            yield return new WaitUntil(()=>!workBusy);
            ok &= workDialog.gameObject.activeSelf;
            Back();Back();
            ok &= step==MenuStep.LobbyHub && !workshop.gameObject.activeSelf && equipped==MatchManager.Selected;
            ok &= before.SequenceEqual(AuthClient.OwnedAircrafts.Select(a=>JsonUtility.ToJson(a)));
            SetStep(MenuStep.Factory);
            yield return null;
            ok &= !factoryStage3D.WorkshopActive &&
                factoryStage3D.DisplayedAircraft==(factoryIsLimited?limTargetAsset:stdTargetAsset);
            Shot("gacha-restored");
            SetStep(MenuStep.LobbyHub);
            // The local fixture is disposable. Spend only its own initial tickets and gold.
            for(int pass=0;pass<6;pass++)
                yield return AuthClient.PullGacha("std_s1",10,(success,resp,error)=>ok &= success);
            ApplyServerBootstrapToUI();
            SetStep(MenuStep.Workshop);
            SupplyDetails();
            Shot("daily");
            Back();
            int part=Enumerable.Range(0,3).OrderByDescending(i=>Stock(i,1)).First();
            int count=Stock(part,1);
            if(count<4)ok=false;
            var chosen=workList[workIndex];
            FocusPart(part);
            workActionBtn.onClick.Invoke();
            yield return new WaitUntil(()=>!workBusy);
            Shot("pay");
            workConfirm.onClick.Invoke();
            yield return new WaitUntil(()=>!workBusy);
            ok &= LevelOf(WorkRecord(chosen),part)==2 && Stock(part,1)==count-1;
            Shot("paid");
            ok &= partCostQty[part].text==$"{count-1}/1";
            OpenWorkshop(false,true);
            matTypes[part].GetComponent<Button>().onClick.Invoke();
            Shot("stock");
            DescribeWork();
            yield return new WaitUntil(()=>!workBusy);
            CommitWork();
            yield return new WaitUntil(()=>!workBusy);
            yield return AuthClient.FetchBootstrap((success,msg)=>ok &= success);
            ok &= Stock(part,1)==count-4 && LevelOf(WorkRecord(chosen),part)==2;
            OpenWorkshop(false);
            SelectWorkPlane(System.Array.IndexOf(workList,chosen));
            int[] levels=Enumerable.Range(0,3).Select(i=>LevelOf(WorkRecord(chosen),i)).ToArray();
            int[] have=Enumerable.Range(0,3).Select(i=>Stock(i,1)).ToArray();
            int[] goals=Enumerable.Range(0,3).Select(i=>System.Math.Min(10,levels[i]+have[i])).ToArray();
            int version=AuthClient.CurrentProfile.workshopVersion;
            quickUpgradeBtn.onClick.Invoke();
            yield return new WaitUntil(()=>!workBusy);
            Shot("quick-preview");
            ok &= pendingWork?.action=="upgradeAll" && workConfirm.gameObject.activeSelf;
            ok &= Enumerable.Range(0,3).All(i=>Stock(i,1)==have[i] && LevelOf(WorkRecord(chosen),i)==levels[i]);
            workConfirm.onClick.Invoke();
            yield return new WaitUntil(()=>!workBusy);
            Shot("quick-result");
            yield return AuthClient.FetchBootstrap((success,msg)=>ok &= success);
            var upgraded=WorkRecord(chosen);
            ok &= upgraded.star==1 && upgraded.level==goals.Min() && AuthClient.CurrentProfile.workshopVersion==version+1;
            ok &= Enumerable.Range(0,3).All(i=>LevelOf(upgraded,i)==goals[i] && Stock(i,1)==have[i]-goals[i]+levels[i]);
            ok &= quickUpgradeBtn.gameObject.activeSelf==!Ready(upgraded);
            if(Ready(upgraded))ok &= workAction.text=="ĐỘT PHÁ" && promotionPanel.gameObject.activeSelf;
            Debug.Log($"QUICK UPGRADE actual={upgraded.upgrades.engine},{upgraded.upgrades.armor},{upgraded.upgrades.weapon} expected={string.Join(",",goals)} star={upgraded.star} ok={ok}");
            SetStep(MenuStep.LobbyHub);
            // Isolated visual fixture for comparing the two approved screens.
            AuthClient.ClearSession();
            ownedPlanes.Clear();
            foreach(var id in new[]{"Seraph","PhantomX","Kite","Anvil","Inferno"})ownedPlanes.Add(id);
            SetStep(MenuStep.Workshop);
            SelectWorkPlane(System.Array.FindIndex(workList,p=>p.name=="Seraph"));
            yield return null;
            Shot("seraph-owned");
            // Synthetic, visual-only check of the widest promotion table.
            workCode.text="SSR   •   BẬC IV / V    •    CẤP 40";
            ShowPromotion(workList[workIndex],4);
            promotionPanel.gameObject.SetActive(true);
            foreach(var row in workRows)row.gameObject.SetActive(false);
            workAction.text="ĐỘT PHÁ";
            branchHint.text="Cần 4 bản phụ để lên bậc V";
            Shot("cost-grid");
            SetStep(MenuStep.LobbyHub);
            Debug.Log("WORKSHOP ok="+ok);
            Application.Quit(ok?0:1);
        }
    }
}
#endif