using UnityEngine;
using UnityEngine.UI;

namespace BayBay
{
    public sealed class FlightOverlay : MaskableGraphic
    {
        static float hit;
        float speed,glitch;
        public static void Hit(){hit=.17f;Sfx.PlayUI("Tick",.38f);}
        protected override void Awake(){base.Awake();hit=0;}
        void Update()
        {
            var mm=MatchManager.I;
            var p=mm?mm.Player:null;
            if(!p || !p.Alive || !MatchManager.Playing){
                if(speed+hit+glitch>0){speed=hit=glitch=0;SetVerticesDirty();}
                return;
            }
            if(!p.Boosting && !p.Slowed && speed+hit+glitch==0)return;
            speed=Mathf.MoveTowards(speed,p.Boosting?1:0,Time.deltaTime*5);
            glitch=p.Slowed?.25f:0;
            hit=Mathf.Max(0,hit-Time.deltaTime);
            SetVerticesDirty();
        }
        static void Strip(VertexHelper vh,Vector2 start,Vector2 end,float width,Color col,float taper)
        {
            var n=Vector2.Perpendicular(end-start).normalized*width;
            int i=vh.currentVertCount;
            var tail=col;tail.a*=taper;
            vh.AddVert(start-n*.2f,tail,Vector2.zero); vh.AddVert(start+n*.2f,tail,Vector2.zero);
            vh.AddVert(end+n,col,Vector2.zero);vh.AddVert(end-n,col,Vector2.zero);
            vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); var ext=rectTransform.rect.size*.5f;
            if(speed>0)for(int i=0;i<18+Sfx.Quality*14;i++){
                float a=i*2.39996f;
                float t=Mathf.Repeat(i*.761f+Time.time*(1.7f+i%5*.27f),1);
                var v=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                v=Vector2.Scale(ext,v/Mathf.Max(Mathf.Abs(v.x),Mathf.Abs(v.y)));
                Strip(vh,v*(.58f+.49f*t),v*(.66f+.66f*t),1+i%4,new Color(.62f,.91f,1,speed*.54f*Mathf.Sin(t*Mathf.PI)),0);
            }
            var center=Vector2.Scale(PlayerInput.Reticle/new Vector2(Screen.width,Screen.height)-Vector2.one*.5f,2*ext);
            if(hit>0)for(int i=0;i<4;i++){
                var v=new Vector2(i%2==0?1:-1,i<2?1:-1);
                Strip(vh,center+v*(8+hit*35),center+v*(16+hit*35),3,new Color(1,.86f,.32f,hit*7),1);
            }
            if(glitch>0)for(int i=0;i<16;i++){
                var v=new Vector2(ext.x*(i%2==0?1:-1),ext.y*(Mathf.Repeat(i*.73f+Mathf.Floor(Time.time*14)*.13f,2)-1));
                Strip(vh,v-new Vector2(v.x*.23f,0),v,i%5+1,new Color(.57f,.21f,1,glitch),0);
            }
        }
    }

    public partial class HUD
    {
        RectTransform mixPanel;
        void BuildMix()
        {
            mixPanel=Cover("Mixer");
            mixPanel.gameObject.AddComponent<Image>().color=FlightUI.Scrim;
            var panel=Sheet(mixPanel,Mid,Vector2.zero,new Vector2(1512,796),true);
            Txt(panel.transform,Top,new Vector2(0,-36),new Vector2(600,60),"CÀI ĐẶT",40,Color.white,TextAnchor.MiddleCenter,true);
            Flat(Img(panel.transform,Mid,new Vector2(0,22),new Vector2(2,514),FlightUI.Line));
            string[] audio={"Nhạc nền","Động cơ & gió","Hiệu ứng","Giao diện & cảnh báo","Chất lượng VFX"};
            string[] video={"Độ nét giao diện","Độ phân giải 3D","Khử răng cưa","Mô hình 3D","Tỉ lệ giao diện"};
            string[] tiers={"Thấp","Vừa","Cao"};
            for(int column=0;column<2;column++)
            {
                bool graphics=column==1;
                float x=graphics?366:-366;
                Txt(panel.transform,Mid,new Vector2(x,253),new Vector2(682,54),graphics?"ĐỒ HỌA":"ÂM THANH & HIỆU ỨNG",30,FlightUI.Cyan,TextAnchor.MiddleLeft,true);
                for(int i=0;i<5;i++)
                {
                    int j=i;
                    float y=175-i*83;
                    var row=Img(panel.transform,Mid,new Vector2(x,y),new Vector2(686,74),Glass).transform;
                    Txt(row,Mid,new Vector2(-166,0),new Vector2(312,62),graphics?video[i]:audio[i],24,Color.white,TextAnchor.MiddleLeft);
                    var value=Txt(row,Mid,new Vector2(167,0),new Vector2(178,58),"",23,FlightUI.Cyan,TextAnchor.MiddleCenter,true);
                    void Change(int delta)
                    {
                        if(graphics){VideoChange(j,FlightGraphics.Get(j)+delta);return;}
                        if(j==4){
                            if(delta!=0)Sfx.SetQuality(Sfx.Quality+delta);
                            value.text=tiers[Sfx.Quality];
                        } else {
                            if(delta!=0)Sfx.SetLevel(j,Sfx.Level(j)+delta*10);
                            value.text=Sfx.Level(j)+"%";
                        }
                    }
                    if(graphics)videoValues[i]=value;else Change(0);
                    BtnSmall(row,Mid,new Vector2(40,0),new Vector2(66,56),"−",Slate,()=>Change(-1),30);
                    BtnSmall(row,Mid,new Vector2(298,0),new Vector2(66,56),"+",Slate,()=>Change(1),30);
                }
            }
            videoInfo=Txt(panel.transform,Mid,new Vector2(366,-232),new Vector2(690,46),"",21,Color.white,TextAnchor.MiddleCenter,true);
            Txt(panel.transform,Mid,new Vector2(-366,-232),new Vector2(690,46),"Giảm độ phân giải 3D để tăng FPS và giữ chữ rõ.",21,FlightUI.Muted);
            RefreshDisplay();
            var done=BtnSmall(panel.transform,Bottom,new Vector2(0,38),new Vector2(302,70),"HOÀN TẤT",Gold,()=>{
                PlayerPrefs.Save();mixPanel.gameObject.SetActive(false);
            },26);
            var label=done.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            label.color=Ink;NoShadow(label);
            mixPanel.gameObject.SetActive(false);
        }
    }
}
