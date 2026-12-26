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
