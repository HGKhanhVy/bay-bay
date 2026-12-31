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
            var panel=Sheet(mixPanel,Mid,Vector2.zero,new Vector2(704,636),true);
            Txt(panel.transform,Top,new Vector2(0,-42),new Vector2(600,54),"ÂM THANH & HIỆU ỨNG",FlightUI.Heading,Color.white,TextAnchor.MiddleCenter,true);
            string[] names={"Nhạc nền","Động cơ & gió","Hiệu ứng","Giao diện & cảnh báo","Chất lượng VFX"};
            string[] tiers={"Thấp","Vừa","Cao"};
            for(int i=0;i<names.Length;i++)
            {
                int j=i;
                float y=154-i*80;
                Img(panel.transform,Mid,new Vector2(0,y),new Vector2(644,70),Glass);
                Txt(panel.transform,Mid,new Vector2(-141,y),new Vector2(326,64),names[i],24,Color.white,TextAnchor.MiddleLeft);
                var value=Txt(panel.transform,Mid,new Vector2(163,y),new Vector2(126,60),"",24,FlightUI.Cyan,TextAnchor.MiddleCenter,true);
                void Change(int delta){
                    if(j==4){Sfx.SetQuality(Sfx.Quality+delta);value.text=tiers[Sfx.Quality];}
                    else {Sfx.SetLevel(j,Sfx.Level(j)+delta*10);value.text=Sfx.Level(j)+"%";}
                }
                Change(0);
                BtnSmall(panel.transform,Mid,new Vector2(52,y),new Vector2(72,56),"−",Slate,()=>Change(-1),30);
                BtnSmall(panel.transform,Mid,new Vector2(274,y),new Vector2(72,56),"+",Slate,()=>Change(1),30);
            }
            BtnSmall(panel.transform,Bottom,new Vector2(0,34),new Vector2(260,60),"HOÀN TẤT",Gold,()=>{
                PlayerPrefs.Save();mixPanel.gameObject.SetActive(false);
            },24);
            mixPanel.gameObject.SetActive(false);
        }
    }
}
