using UnityEngine;
using UnityEngine.UI;

namespace BayBay
{
    public partial class HUD
    {
        RectTransform arenaWait;
        Text waitTitle,waitRule,waitDetail,waitCount,waitCancel;
        Image[] waitSeats;
        GameObject roomPlaneCard;
        bool lockPending;
        int pendingRound;

        void ArenaAction(string id,string label,float x,bool gold,System.Action click)
        {
            var border=PanelAt(arenaScreen,id,x,828,352,90,gold?ArenaGold:new Color(.25f,.9f,1),23);
            var face=PanelAt(border.transform,"Face",4,4,344,82,gold?new Color(1,.94f,.37f):new Color(.13f,.58f,.92f),20);
            face.bottom=gold?new Color(1,.66f,.02f):new Color(.36f,.44f,.8f);
            var caption=Txt(face.transform,Mid,Vector2.zero,new Vector2(333,70),label,35,gold?ArenaInk:Color.white,TextAnchor.MiddleCenter,true);
            caption.fontStyle=FontStyle.BoldAndItalic;
            caption.GetComponent<Shadow>().enabled=!gold;
            ArenaClick(border,click);
        }

        void BuildWait()
        {
            arenaWait=Full("ArenaWait",canvas);
            arenaWait.gameObject.AddComponent<Image>().color=FlightUI.Scrim;
            var box=Rect("Progress",arenaWait,Mid,Vector2.zero,new Vector2(970,500));
            box.gameObject.AddComponent<FlightReveal>();
            PanelAt(box,"Rim",0,0,970,500,FlightUI.Cyan,34);
            var bg=PanelAt(box,"Body",3,3,964,494,FlightUI.Surface,32);
            bg.bottom=new Color(.43f,.44f,.58f);
            PanelAt(box,"Accent",323,-2,324,8,ArenaGold,4);
            Text Line(int y,int h,string caption,int size,Color color) =>
                Txt(box,Mid,new Vector2(0,y),new Vector2(910,h),caption,size,color,TextAnchor.MiddleCenter,true);
            waitTitle=Line(155,80,"",49,Color.white);
            waitTitle.fontStyle=FontStyle.BoldAndItalic;
            waitRule=Line(83,48,"",28,new Color(.44f,.85f,1));
            waitCount=Line(9,62,"",39,ArenaGold);
            waitSeats=new Image[10];
            for(int i=0;i<10;i++) waitSeats[i]=Img(box,Mid,Vector2.zero,Vector2.one,Color.white);
            waitDetail=Line(-95,48,"",24,Color.white);
            var cancel=BtnSmall(box,Mid,new Vector2(0,-178),new Vector2(320,66),"",Slate,()=>NetGame.I.Leave(),26);
            cancel.name="ArenaCancel";
            waitCancel=cancel.GetComponentInChildren<Text>();
        }

        internal void RefreshArenaWait()
        {
            var net=NetGame.I;
            if (!net) return;
            bool loading=net.Phase==ArenaPhase.Loading;
            if (!net.Picking || net.Round!=pendingRound || net.Ready) lockPending=false;
            if (!net.Searching && !loading && !(net.Picking && (net.Ready || lockPending)))
            {
                if (arenaWait) arenaWait.gameObject.SetActive(false);
                return;
            }
            if (!arenaWait) BuildWait();
            arenaWait.gameObject.SetActive(true);
            arenaWait.SetAsLastSibling();
            arenaWait.GetChild(0).localScale=Vector3.one*Mathf.Min(1,canvas.rect.width/1050,canvas.rect.height/550);
            bool queue=net.Searching;
            int total=queue?net.Arena.Capacity:net.Humans;
            int count=queue?Mathf.Max(1,net.Humans):net.Confirmed;
            waitTitle.text=queue?"ĐANG GHÉP CẶP":loading?"ĐANG TẢI TRẬN":"CHỜ CHỌN PHI CƠ";
            waitRule.text=net.Arena.Summary;
            waitCount.text=$"{count} / {total} "+(queue?"phi công":loading?"đã tải xong":"đã chọn");
            int secs=Mathf.FloorToInt(Time.unscaledTime-net.SearchStarted);
            waitDetail.text=queue?$"Chờ đủ người chơi   •   {secs/60:00}:{secs%60:00}":
                loading?"Trận đấu sẽ bắt đầu khi tất cả đã tải xong.":
                lockPending?"Đang xác nhận phi cơ...":"Bạn đã chọn "+mm.config.planes[net.Room[net.MySeat].plane].title+". Đang chờ các phi công khác.";
            waitCancel.text=queue?"HỦY GHÉP CẶP":"RỜI PHÒNG";
            for (int i=0;i<waitSeats.Length;i++)
            {
                var slot=waitSeats[i];
                slot.gameObject.SetActive(i<total);
                if (i>=total) continue;
                float stride=704f/total;
                slot.rectTransform.anchoredPosition=new Vector2((i-(total-1)*.5f)*stride,-45);
                slot.rectTransform.sizeDelta=new Vector2(stride-10,14);
                slot.color=i<count?new Color(.15f,.94f,.98f):new Color(.14f,.22f,.39f);
            }
        }
    }
}
