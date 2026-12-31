using Text = TMPro.TextMeshProUGUI;
using UnityEngine;
using UnityEngine.UI;

namespace BayBay
{
    // Color values are sRGB, shared by all partial HUD screens.
    internal static class FlightUI
    {
        internal static readonly Color Night = new Color32(8,15,28,255);
        internal static readonly Color Surface = new Color32(20,35,52,249);
        internal static readonly Color Steel = new Color32(38,60,80,255);
        internal static readonly Color Line = new Color32(66,108,143,255);
        internal static readonly Color Cyan = new Color32(50,213,255,255);
        internal static readonly Color Selected = new Color32(10,78,103,255);
        internal static readonly Color Primary = new Color32(250,204,21,255);
        internal static readonly Color Muted = new Color32(168,189,212,255);
        internal static readonly Color Scrim = new Color32(4,10,22,201);
        internal static readonly Color Success = new Color32(79,236,162,255);
        internal static readonly Color Danger = new Color32(255,104,104,255);
        internal const int Label=20, Body=24, Action=28, Heading=36;

        // Nine-sliced sprite. The diagonal stays the same size on long buttons.
        static Sprite trim;
        internal static Sprite Trim
        {
            get
            {
                if (trim) return trim;
                var t=new Texture2D(96,96,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
                for(int y=0;y<96;y++)
                for(int x=0;x<96;x++)
                {
                    float edge=Mathf.Min(x,95-x)+Mathf.Min(y,95-y);
                    t.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(edge-29.5f)));
                }
                t.Apply(true,true);
                trim=Sprite.Create(t,new Rect(0,0,96,96),Vector2.one*.5f,300,0,SpriteMeshType.FullRect,Vector4.one*36);
                return trim;
            }
        }

        internal static Button Connect(Graphic face)
        {
            face.raycastTarget=true;
            if(face is Image image && image.type==Image.Type.Sliced)image.sprite=Trim;
            var btn=face.gameObject.AddComponent<FlightButton>();
            btn.targetGraphic=face;
            var c=btn.colors;
            c.normalColor=Color.white;
            c.highlightedColor=new Color(1.22f,1.22f,1.22f);
            c.selectedColor=Color.white;
            c.pressedColor=new Color(.7f,.81f,.9f);
            c.disabledColor=new Color(.65f,.72f,.79f);
            c.fadeDuration=.12f;
            btn.colors=c;
            return btn;
        }
    }

    // Animate the button and its content together. Do not change layout or the hit area.
    internal sealed class FlightButton : Button
    {
        CanvasGroup group;
        float targetAlpha=1;
        protected override void DoStateTransition(SelectionState state,bool instant)
        {
            base.DoStateTransition(state,instant);
            if(!gameObject.activeInHierarchy)return;
            if(!group && !TryGetComponent(out group)) group=gameObject.AddComponent<CanvasGroup>();
            targetAlpha=state==SelectionState.Disabled ? .52f : state==SelectionState.Pressed ? .72f : 1;
            if(instant) group.alpha=targetAlpha;
        }
        void Update()
        {
            if(group && group.alpha!=targetAlpha)
                group.alpha=Mathf.MoveTowards(group.alpha,targetAlpha,Time.unscaledDeltaTime*5);
        }
    }

    internal sealed class FlightReveal : MonoBehaviour
    {
        CanvasGroup group;
        void OnEnable()=>Replay();
        internal void Replay()
        {
            if(!TryGetComponent(out group)) group=gameObject.AddComponent<CanvasGroup>();
            group.alpha=0;
        }
        void Update()
        {
            if(group.alpha<1)group.alpha=Mathf.Min(1,group.alpha+Time.unscaledDeltaTime*7);
        }
    }

    public partial class HUD
    {
        static void FitLabel(Text t,int min,int max)
        {
            t.fontSizeMin=min;
            t.fontSizeMax=Mathf.Max(min,max*FlightGraphics.Scale);
            t.enableAutoSizing=true;
            t.overflowMode=TMPro.TextOverflowModes.Ellipsis;
        }

        Image Sheet(Transform parent,Vector2 anchor,Vector2 pos,Vector2 size,bool animate=false)
        {
            var surface=Img(parent,anchor,pos,size,FlightUI.Surface);
            surface.sprite=FlightUI.Trim;
            Flat(Img(surface.transform,Top,Vector2.zero,new Vector2(size.x-28,3),FlightUI.Line));
            Flat(Img(surface.transform,Top,Vector2.zero,new Vector2(Mathf.Min(116,size.x*.32f),4),FlightUI.Cyan));
            if(animate)surface.gameObject.AddComponent<FlightReveal>();
            return surface;
        }

        Button ActionButton(Transform parent,Vector2 anchor,Vector2 pos,Vector2 size,string label,Color fill,System.Action action,int font)
        {
            var face=Img(parent,anchor,pos,size,fill);
            face.sprite=FlightUI.Trim;
            var button=FlightUI.Connect(face);
            button.onClick.AddListener(()=>{Sfx.PlayUI(Sfx.Click);action();});
            bool bright=fill==FlightUI.Primary || fill==FlightUI.Cyan;
            var text=Txt(face.transform,Mid,Vector2.zero,size-new Vector2(12,0),label,font,bright?Ink:Color.white,TextAnchor.MiddleCenter,true);
            FitLabel(text,Mathf.Max(11,font*3/4),font);
            if(bright)NoShadow(text);
            return button;
        }

        static void CheckMark(Image mark)
        {
            mark.color=FlightUI.Cyan;
            for(int i=0;i<2;i++)
            {
                var bar=Rect("Tick",mark.transform,Mid,new Vector2(i==0?-4:3,i==0?-2:0),new Vector2(i==0?9:16,4)).gameObject.AddComponent<Image>();
                bar.color=Ink; bar.raycastTarget=false;
                bar.transform.localRotation=Quaternion.Euler(0,0,i==0?-45:45);
            }
        }
    }
}
