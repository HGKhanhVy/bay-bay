#if DEVELOPMENT_BUILD || UNITY_EDITOR
using UnityEngine;
using System.Collections;

namespace BayBay
{
    public partial class HUD
    {
        // Exercise the actual menu builders offline. No purchases or matchmaking.
        internal IEnumerator ReviewFlightUI(System.Action<string> shot,string mode)
        {
            yield return new WaitForSecondsRealtime(.6f);
            var layer=GetComponent<Canvas>();
            layer.renderMode=RenderMode.ScreenSpaceCamera;
            layer.worldCamera=Camera.main;
            layer.planeDistance=Camera.main.nearClipPlane+.02f;
            IEnumerator Capture(string id)
            {
                yield return new WaitForSecondsRealtime(.45f);
                Canvas.ForceUpdateCanvases();
                Debug.Log("Flight UI "+id+" "+canvas.rect.size);
                foreach(var cam in Camera.allCameras)
                    if(cam!=Camera.main && cam.targetTexture)cam.Render();
                shot(id);
            }
            if(mode=="race")
            {
                NetGame.I.SetMode(GameMode.RaceSpeed);
                mm.StartMatch(0);
                yield return Capture("race");
                yield break;
            }
            SetStep(MenuStep.Auth);
            yield return Capture("auth");
            SetStep(MenuStep.LobbyHub);
            yield return Capture("island");
            SetStep(MenuStep.Modes);
            yield return Capture("practice");
            mixPanel.SetAsLastSibling();
            mixPanel.gameObject.SetActive(true);
            yield return Capture("settings");
            if(mode=="graphics")
            {
                int[] saved=new int[5];
                for(int i=0;i<5;i++)saved[i]=FlightGraphics.Get(i);
                for(int test=0;test<4;test++)
                {
                    for(int i=0;i<5;i++)VideoChange(i,i==4?test:Mathf.Min(test,2),false);
                    yield return Capture("scale"+test);
                    float start=Time.realtimeSinceStartup;
                    for(int frame=0;frame<30;frame++)yield return null;
                    Debug.Log($"UI frame sample preset={test} ms={(Time.realtimeSinceStartup-start)*1000/30:F2} {videoInfo.text}");
                }
                for(int i=0;i<5;i++)VideoChange(i,saved[i],false);
            }
            mixPanel.gameObject.SetActive(false);
            OpenTrialMaps();
            yield return Capture("maps");
            OpenArena();
            yield return Capture("arena");
            SetStep(MenuStep.Aircraft);
            yield return Capture("pick");
            fleetNext.onClick.Invoke();
            yield return Capture("page2");
            if(fleetMatches.Length>FleetSize && !cardRects[FleetSize].gameObject.activeSelf)
                Debug.LogError("Fleet pagination failed");
            if(filterIds.Count>1)ApplyFilter(filterIds[1]);
            yield return Capture("filtered");
            SetStep(MenuStep.Modes);
            OpenExpedition();
            yield return Capture("expedition");
            SetStep(MenuStep.Modes);
            OpenBosses();
            yield return Capture("boss");
            LeaveBosses();
            SetStep(MenuStep.Factory);
            yield return Capture("factory");
            SetStep(MenuStep.Workshop);
            yield return Capture("workshop");
            OpenWorkshop(true);
            yield return Capture("assembly");
            OpenWorkshop(false,true);
            yield return Capture("materials");
            SetStep(MenuStep.Modes);
            NetGame.I.SetMode(GameMode.Battle);
            mm.StartMatch(0);
            yield return Capture("combat");
            yield return new WaitForSecondsRealtime(3);
            mm.TogglePause();
            yield return Capture("pause");
            mm.TogglePause();
            Debug.Log("Flight UI review complete");
        }
    }
}
#endif
