#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BayBay
{
    public partial class HUD
    {
        IEnumerator CheckRoles(string dir)
        {
            var view = new RenderTexture(1280,720,24);
            var camera = Camera.main;
            camera.targetTexture=view;
            var ui=GetComponent<Canvas>();
            ui.renderMode=RenderMode.ScreenSpaceCamera;
            ui.worldCamera=camera;
            ui.planeDistance=camera.nearClipPlane+.05f;
            bool ok=true;
            int[] sizes={14,2,3,3,3,1,2};
            for(int pass=0;pass<2;pass++)
            {
                if(pass==1)
                {
                    if(AuthClient.ServerUrl!="http://127.0.0.1:18765"){ok=false;break;}
                    string qa="QA"+System.Guid.NewGuid().ToString("N").Substring(0,9);
                    bool logged=false;
                    yield return AuthClient.Register(qa,qa+"@example.invalid",System.Guid.NewGuid().ToString("N"),(success,msg)=>logged=success);
                    if(logged)yield return AuthClient.FetchBootstrap((success,msg)=>logged=success);
                    if(!logged || AuthClient.CatalogRoles.Length!=6){ok=false;break;}
                    ApplyServerBootstrapToUI();
                }
                SetStep(MenuStep.Aircraft);
                ok &= filterBgs.Count==7;
                for(int id=0;id<=6;id++)
                {
                    int previous=MatchManager.Selected;
                    filterBgs[id].GetComponent<Button>().onClick.Invoke();
                    yield return null;
                    var visible=Enumerable.Range(0,cards.Count).Where(i=>cardRects[i].gameObject.activeInHierarchy).ToArray();
                    var expected=Enumerable.Range(0,cards.Count)
                        .Where(i=>id==0 || mm.config.planes[i].roleId==id).ToArray();
                    bool can=expected.Any(i=>mm.CanFly(i));
                    bool valid=expected.Length==sizes[id] && filterRole==id
                        && visible.SequenceEqual(expected.Skip(fleetPage*FleetSize).Take(FleetSize))
                        && confirm.interactable==can && (can?visible.Contains(MatchManager.Selected):previous==MatchManager.Selected);
                    int selectedPage=fleetPage;
                    for(int page=0;page*FleetSize<expected.Length;page++)
                    {
                        LayoutFleet(page);
                        var shown=Enumerable.Range(0,cards.Count).Where(i=>cardRects[i].gameObject.activeInHierarchy);
                        valid &= shown.SequenceEqual(expected.Skip(page*FleetSize).Take(FleetSize));
                        valid &= fleetPrev.interactable==(page>0) && fleetNext.interactable==((page+1)*FleetSize<expected.Length);
                    }
                    LayoutFleet(selectedPage);
                    ok &= valid;
                    Debug.Log($"ROLE pass={pass} id={id} ok={valid} selectable={can} planes={string.Join(",",visible.Select(i=>mm.config.planes[i].name))}");
                    if(id==0 || id==3 || id==6){
                        Canvas.ForceUpdateCanvases();
                        var last=RenderTexture.active;
                        camera.Render();
                        RenderTexture.active=view;
                        var tex=new Texture2D(view.width,view.height,TextureFormat.RGB24,false);
                        tex.ReadPixels(new Rect(0,0,view.width,view.height),0,0);
                        File.WriteAllBytes(Path.Combine(dir,$"role-{pass}-{id}.png"),tex.EncodeToPNG());
                        Destroy(tex);
                        RenderTexture.active=last;
                    }
                }
                ApplyFilter(0);
                ok &= !previewOnly && confirm.interactable;
                SetStep(MenuStep.Modes);
            }
            Debug.Log("ROLE CHECK ok="+ok);
            Application.Quit(ok?0:1);
        }
    }
}
#endif
