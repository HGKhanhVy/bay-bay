using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Text = TMPro.TextMeshProUGUI;

namespace BayBay
{
    internal static class FlightGraphics
    {
        static readonly string[] Keys={"UiQuality","SceneResolution","MSAA","ModelQuality","UiScale"};
        static readonly int[] Defaults={1,2,2,1,1};
        static readonly float[] Sizes={.9f,1,1.1f,1.25f};
        static readonly float[] Resolution={.65f,.8f,1};
        static readonly string[] Levels={"Tiêu chuẩn","Cao","Siêu nét"};
        static readonly int[] Options=new int[5];
        static UniversalRenderPipelineAsset pipeline;
        public static float Scale=>Sizes[Options[4]];
        public static float RenderScale=>Resolution[Options[1]];
        static int Samples=>1<<Options[2];
        static int revision;
        public static int Revision=>revision;
        public static int Get(int row)=>Options[row];
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void BayBayDensity(int quality);
#endif
        public static void Init()
        {
            for(int i=0;i<Options.Length;i++)
                Options[i]=Mathf.Clamp(PlayerPrefs.GetInt("Flight."+Keys[i],Defaults[i]),0,i==4?3:2);
            pipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
#if UNITY_EDITOR
            if(pipeline && UnityEditor.EditorUtility.IsPersistent(pipeline))
                QualitySettings.renderPipeline=pipeline=Object.Instantiate(pipeline);
#endif
            Apply();
        }
        public static void Set(int row,int index,bool persist=true)
        {
            index=Mathf.Clamp(index,0,row==4?3:2);
            if(index==Options[row])return;
            Options[row]=index;
            if(persist)PlayerPrefs.SetInt("Flight."+Keys[row],index);
            Apply();
        }
        static void Apply()
        {
            revision++;
#if UNITY_WEBGL && !UNITY_EDITOR
            BayBayDensity(Options[0]);
#endif
            Shader.SetGlobalFloat("_FlightCrisp",.13f*Options[0]);
            if(pipeline)
            {
                if(pipeline.renderScale!=RenderScale)pipeline.renderScale=RenderScale;
                if(pipeline.msaaSampleCount!=Samples)pipeline.msaaSampleCount=Samples;
            }
            QualitySettings.lodBias=.85f+Options[3]*.65f;
        }
        public static string Value(int row)=>row switch
        {
            1=>Mathf.RoundToInt(RenderScale*100)+"%",
            2=>Samples==1?"Tắt":"MSAA "+Samples+"x",
            4=>Mathf.RoundToInt(Scale*100)+"%",
            _=>Levels[Options[row]]
        };

        // Keep the texture identity used by RawImage. Size only visible preview stages.
        public static void Preview(Camera camera,RenderTexture rt,int w,int h,ref Vector3Int last)
        {
            var state=new Vector3Int(Screen.width,Screen.height,Revision);
            if(state==last && rt.IsCreated())return;
            last=state;
            float fit=Mathf.Min(Screen.width/1920f,Screen.height/1080f);
            float factor=Options[3] switch {0=>.8f,1=>1.2f,_=>1.65f};
            int max=Mathf.Min(SystemInfo.maxTextureSize,Options[3] switch {0=>1024,1=>1920,_=>2560});
            int width=Mathf.Clamp(Mathf.RoundToInt(w*fit*factor/8)*8,640,max);
            int height=Mathf.RoundToInt(width*(float)h/w);
            var desc=rt.descriptor;
            desc.width=width;desc.height=height;desc.msaaSamples=Samples;
            int msaa=SystemInfo.GetRenderTextureSupportedMSAASampleCount(desc);
            if(rt.IsCreated() && rt.width==width && rt.height==height && rt.antiAliasing==msaa)return;
            camera.targetTexture=null;
            rt.Release();
            rt.width=width;rt.height=height;rt.antiAliasing=msaa;
            rt.Create();
            camera.targetTexture=rt;
        }
    }

    public partial class HUD
    {
        readonly Text[] videoValues=new Text[5];
        Text videoInfo;
        int displayW,displayH;
        void VideoChange(int row,int index,bool persist=true)
        {
            float old=FlightGraphics.Scale;
            FlightGraphics.Set(row,index,persist);
            if(old!=FlightGraphics.Scale)
            {
                // Resize the contents within the design grid, including hidden tabs.
                foreach(var label in GetComponentsInChildren<Text>(true))
                    if(label.enableAutoSizing)label.fontSizeMax=label.fontSizeMax/old*FlightGraphics.Scale;
            }
            displayW=0;
            RefreshDisplay();
        }
        void RefreshDisplay()
        {
            if(!videoInfo || (displayW==Screen.width && displayH==Screen.height))return;
            displayW=Screen.width;displayH=Screen.height;
            var k=FlightGraphics.RenderScale;
            videoInfo.text=$"Giao diện  {displayW} × {displayH}     •     Cảnh 3D  {Mathf.RoundToInt(k*displayW)} × {Mathf.RoundToInt(k*displayH)}";
            for(int i=0;i<videoValues.Length;i++)videoValues[i].text=FlightGraphics.Value(i);
        }
    }
}
