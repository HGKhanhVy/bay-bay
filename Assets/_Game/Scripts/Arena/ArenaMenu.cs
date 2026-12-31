using InputField = TMPro.TMP_InputField;
using Text = TMPro.TextMeshProUGUI;
using UnityEngine;
using UnityEngine.UI;

namespace BayBay
{
    public partial class HUD
    {
        RectTransform arenaScreen;
        InputField arenaCode;
        Text arenaSummary, arenaNotice;
        CanvasGroup arenaControls;
        Texture arenaIcons;
        GameObject raceOverride;
        readonly ArenaPlate[] arenaFrames = new ArenaPlate[3];
        readonly GameObject[] arenaTicks = new GameObject[3];
        readonly ArenaPlate[] arenaButtons = new ArenaPlate[9];
        readonly Text[] arenaLabels = new Text[9];
        int arenaTab, teamSize=3;
        bool teamDeath=true, duelDeath=true;
        RaceChoice raceChoice;
        bool arenaEntry;
        static bool returnArena;
        internal static void ReturnFromArena()
        {
            if (MatchManager.I && MatchManager.I.State!=MatchState.Menu) returnArena=true;
        }
        static readonly Color ArenaGold = FlightUI.Primary;
        static readonly Color ArenaInk = FlightUI.Night;
        static readonly Color[] ArenaTints = {new(.95f,.45f,.18f),new(.26f,.72f,1),new(.83f,.55f,1)};
        ArenaRules Choice => arenaTab switch
        {
            2 => new ArenaRules(-1,false,raceChoice),
            1 => new ArenaRules(1,duelDeath),
            _ => new ArenaRules(teamSize,teamDeath)
        };

        ArenaPlate PanelAt(Transform parent,string id,float x,float y,float w,float h,Color c,float cut=0)
        {
            var rt=Rect(id,parent,Vector2.up,new Vector2(x,-y),new Vector2(w,h));
            var face=rt.gameObject.AddComponent<ArenaPlate>();
            face.cut=cut;face.color=c;face.raycastTarget=false;
            return face;
        }

        // The approved art sheet supplies decorative badges only.
        ArenaPlate Badge(string id,int x,int y,int w,int h,int dx=-1,int dy=-1)
        {
            var a=PanelAt(arenaScreen,id,dx<0?x:dx,dy<0?y:dy,w,h,Color.white);
            a.art=arenaIcons;
            a.uv=new Rect(x/1672f,1-(y+h)/941f,w/1672f,h/941f);
            return a;
        }

        static void ArenaClick(ArenaPlate p, System.Action action)
        {
            p.raycastTarget=true;
            var b=FlightUI.Connect(p);
            b.targetGraphic=p;
            b.onClick.AddListener(()=>{Sfx.PlayUI(Sfx.Click); action();});
        }

        void OpenArena()
        {
            var net=NetGame.I;
            if(net.Busy || NetGame.Online) return;
            SetExpStage(null,1);
            arenaEntry=true;
            if(!arenaScreen) BuildArenaMenu();
            SetStep(MenuStep.Arena);
            arenaNotice.text="";
            DrawArena();
        }

        void BuildArenaMenu()
        {
            arenaScreen=Rect("Arena",layout,Mid,Vector2.zero,new Vector2(1672,941));
            arenaScreen.localScale=Vector3.one*(1080f/941);
            arenaControls=arenaScreen.gameObject.AddComponent<CanvasGroup>();
            arenaScreen.gameObject.AddComponent<FlightReveal>();
            arenaIcons=Resources.Load<Texture2D>("Arena/Ornaments");
            var jets=Resources.Load<Texture2D>("Arena/Squadrons");
            var bg=PanelAt(arenaScreen,"Hangar",-2500,-1500,6672,3941,ArenaInk);
            bg.raycastTarget=true;
            var hangar=PanelAt(arenaScreen,"Flight deck",0,0,1672,941,new Color(.12f,.22f,.38f));
            hangar.art=Resources.Load<Texture2D>("Workshop/Hangar");
            hangar.bottom=new Color(.32f,.51f,.79f);
            PanelAt(arenaScreen,"Navigation",0,0,1672,80,ArenaInk);
            PanelAt(arenaScreen,"Line",0,78,1672,2,new Color(.17f,.37f,.68f));
            ArenaClick(Badge("ArenaBack",30,8,99,64),Back);
            Badge("Trophy",140,2,166,73);
            void Caption(Transform target,string value,int fs,float width)
            {
                var text=Txt(target,Mid,Vector2.zero,new Vector2(width,fs*1.42f),value,fs,Color.white,TextAnchor.MiddleCenter,true);
                text.fontStyle=TMPro.FontStyles.Italic;
            }
            Caption(PanelAt(arenaScreen,"Title",308,4,363,70,Color.clear).transform,"ĐẤU TRƯỜNG",48,360);
            Badge("Stripes",676,15,56,48);
            PanelAt(arenaScreen,"Code trim",1114,15,274,53,new Color(.33f,.56f,.86f),8);
            arenaCode=Field(arenaScreen,Vector2.up,new Vector2(1116,-17),new Vector2(270,49),"Mã phòng",26,4,true);
            arenaCode.name="ArenaCode";
            arenaCode.onSubmit.AddListener(_=>JoinArena());
            var join=PanelAt(arenaScreen,"ArenaJoin",1402,11,242,57,FlightUI.Cyan,10);
            Caption(PanelAt(join.transform,"Join",3,3,236,51,FlightUI.Selected,8).transform,"VÀO PHÒNG",28,223);
            ArenaClick(join,JoinArena);

            for (int i=0;i<3;i++)
            {
                int tab=i;
                int x=84+507*i;
                var frame=arenaFrames[i]=PanelAt(arenaScreen,"ArenaTab"+i,x,115,488,668,ArenaTints[i],30);
                ArenaClick(frame,()=>{arenaTab=tab; DrawArena();});
                var card=PanelAt(frame.transform,"Inset",4,4,480,660,new Color(.075f,.10f,.24f),27);
                card.bottom=new Color(.38f,.57f,.65f);
                var art=PanelAt(frame.transform,"Key art",6,6,476,377,Color.white,25);
                art.art=jets;
                art.uv=new Rect(i/3f+.0015f,.077f,.3303f,.794f);
                var fade=PanelAt(frame.transform,"Blend",6,274,476,109,Color.white);
                fade.color=new Color(.05f,.07f,.172f);
                fade.top=new Color(1,1,1,0);
                Badge("Mode emblem",x+23,482,91,65);
                var name=PanelAt(frame.transform,"Mode name",120,365,350,68,Color.clear);
                Txt(name.transform,Mid,Vector2.zero,new Vector2(350,68),i==0?"ĐẤU ĐỘI":i==1?"ĐẤU ĐƠN":"ĐUA PHI CƠ",44,Color.white,TextAnchor.MiddleLeft,true).fontStyle=TMPro.FontStyles.Italic;
                PanelAt(frame.transform,"Rule line",20,436,448,2,FlightUI.Line);
                Badge("Shuffle",x+30,559,58,40);
                var rule=PanelAt(frame.transform,"Map",99,440,370,45,Color.clear);
                Txt(rule.transform,Mid,Vector2.zero,new Vector2(370,45),i==2?"Luật đua ngẫu nhiên":"Bản đồ ngẫu nhiên",26,Color.white,TextAnchor.MiddleLeft,true);
                var tick=Badge("Selected",504,127,49,43,x+412,127);
                tick.cut=6;
                arenaTicks[i]=tick.gameObject;
            }
            var overrideRule=PanelAt(arenaScreen,"Fixed race",1196,556,373,42,new Color(.047f,.09f,.208f));
            raceOverride=overrideRule.gameObject;
            Txt(overrideRule.transform,Mid,Vector2.zero,new Vector2(365,40),"Luật đua tự chọn",26,Color.white,TextAnchor.MiddleLeft,true).fontStyle=TMPro.FontStyles.Italic;
            Option(0,104,623,230,"3 vs 3",()=>{arenaTab=0;teamSize=3;});
            Option(1,343,623,210,"5 vs 5",()=>{arenaTab=0;teamSize=5;});
            Option(2,104,697,230,"Sinh tử",()=>{arenaTab=0;teamDeath=true;});
            Option(3,343,697,210,"Phá nhà",()=>{arenaTab=0;teamDeath=false;});
            var duel=PanelAt(arenaScreen,"Duel",615,623,445,58,FlightUI.Selected,12);
            Caption(duel.transform,"1 vs 1",34,401);
            ArenaClick(duel,()=>{arenaTab=1;DrawArena();});
            Option(4,615,697,213,"Sinh tử",()=>{arenaTab=1;duelDeath=true;});
            Option(5,842,697,216,"Phá nhà",()=>{arenaTab=1;duelDeath=false;});
            Option(6,1122,623,444,"Luật ngẫu nhiên",()=>{arenaTab=2;raceChoice=RaceChoice.Random;});
            Option(7,1122,697,215,"Có đạo cụ",()=>{arenaTab=2;raceChoice=RaceChoice.Items;});
            Option(8,1349,697,217,"Không đạo cụ",()=>{arenaTab=2;raceChoice=RaceChoice.Speed;});
            PanelAt(arenaScreen,"Footer rim",38,831,1573,84,new Color(.26f,.48f,.83f),20);
            var foot=PanelAt(arenaScreen,"Settings",40,833,1569,80,ArenaInk,19);
            Badge("Squadron",69,838,124,71);
            arenaSummary=Txt(foot.transform,Mid,new Vector2(-265,0),new Vector2(686,60),"",29,Color.white,TextAnchor.MiddleLeft,true);
            ArenaAction("ArenaCreate","TẠO PHÒNG",910,true,CreateArena);
            ArenaAction("ArenaRandom","GHÉP TRẬN",1282,false,()=>{
                if (step==MenuStep.Arena) NetGame.I.FindMatch(Choice);
            });
            var info=PanelAt(arenaScreen,"ArenaStatus",203,782,1266,45,ArenaInk,14);
            arenaNotice=Txt(info.transform,Mid,Vector2.zero,new Vector2(1240,42),"",22,Color.white);
            arenaNotice.transform.parent.gameObject.SetActive(false);
        }

        void Option(int index,int x,int y,int w,string label,System.Action act)
        {
            var edge=PanelAt(arenaScreen,"Option"+index,x,y,w,58,new Color(.45f,.59f,.89f),13);
            var fill=arenaButtons[index]=PanelAt(edge.transform,"Fill",2,2,w-4,54,ArenaInk,11);
            arenaLabels[index]=Txt(fill.transform,Mid,Vector2.zero,new Vector2(w-7,52),label,index==8?24:28,Color.white,TextAnchor.MiddleCenter,true);
            arenaLabels[index].fontStyle=TMPro.FontStyles.Italic;
            ArenaClick(edge,()=>{act();DrawArena();});
        }

        void DrawArena()
        {
            for(int i=0;i<3;i++)
            {
                bool on=arenaTab==i;
                arenaFrames[i].color=on?FlightUI.Cyan:ArenaTints[i];
                arenaTicks[i].SetActive(on);
            }
            for(int i=0;i<arenaButtons.Length;i++)
            {
                bool on=i<2 ? arenaTab==0 && i==(teamSize==3?0:1) :
                    i<4 ? arenaTab==0 && i==(teamDeath?2:3) :
                    i<6 ? arenaTab==1 && i==(duelDeath?4:5) :
                    i==6+(int)raceChoice;
                bool selected=on && (i<6 || arenaTab==2);
                arenaButtons[i].color=selected?FlightUI.Cyan:on?new Color(.63f,.27f,.95f):new Color(.105f,.15f,.32f);
                arenaButtons[i].bottom=selected?new Color(.59f,.93f,1):new Color(.4f,.37f,.55f);
                arenaButtons[i].SetVerticesDirty();
                arenaLabels[i].color=selected?Color.black:Color.white;
            }
            raceOverride.SetActive(raceChoice!=RaceChoice.Random);

            arenaSummary.fontStyle=TMPro.FontStyles.Italic;
            arenaSummary.text=Choice.Summary.Replace("   /   ","      /      ");
            ArenaStatus("");
        }

        void ArenaStatus(string message)
        {
            arenaControls.interactable=!NetGame.I.Busy;
            arenaNotice.text=message;
            arenaNotice.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(message));
        }

        void JoinArena()
        {
            if(step==MenuStep.Arena && !NetGame.I.Busy && !NetGame.Online)
                NetGame.I.Join(arenaCode.text);
        }

        void CreateArena()
        {
            if(step!=MenuStep.Arena || NetGame.I.Busy || NetGame.Online)return;
            NetGame.I.Create(Choice);
        }
    }
}
