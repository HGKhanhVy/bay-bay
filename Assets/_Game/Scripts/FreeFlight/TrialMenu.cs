using Text = TMPro.TextMeshProUGUI;
using UnityEngine;
using UnityEngine.UI;

namespace BayBay
{
    public partial class HUD
    {
        RectTransform trialMaps;
        TrialMap trialChoice;
        Text trialReadout, trialAlert, trialHint;

        void BuildTrialMaps()
        {
            BtnSmall(modeScreen,Vector2.up,new Vector2(618,-112),new Vector2(260,56),
                "Bay thử bản đồ",FlightUI.Selected,OpenTrialMaps,24).name="FreeFlight";
            trialMaps = Full("TrialMaps", layout);
            var bg = WBox(trialMaps,0,0,5000,3200,Ink);
            Flat(bg);
            var top = WBox(trialMaps,0,494,1920,92,WInk);
            var back = WBox(top.transform,-858,0,94,56,WBlue);
            Wire(back,"Back",Back);
            WArrow(back.transform,0,0,-1,Color.white,23);
            WText(top.transform,-405,0,740,"BAY THỬ BẢN ĐỒ",38,Color.white,true);
            WText(top.transform,570,0,680,"LUYỆN TẬP    /    BAY TỰ DO",23,WIce);
            WText(trialMaps,0,352,1500,"Chọn bản đồ",48,Color.white);
            TrialCard(TrialMap.Volcano,-604,"LoLua",new Color(1,.51f,.18f),
                "Núi lửa • 4 cửa hang","Bay xuyên núi, né dung nham và đá nóng.");
            TrialCard(TrialMap.Arctic,0,"Arctic/Preview",new Color(.45f,.86f,1),
                "Phục kích hai tầng","Bổ nhào qua khe để tăng tốc và né radar.");
            TrialCard(TrialMap.Islands,604,"Islands",WIce,
                "Đảo nổi • Không có hiểm họa núi lửa","Luyện nhào lộn giữa các đảo nổi.");
            WText(trialMaps,0,-447,1550,"Không giới hạn thời gian   •   Tự hồi sinh   •   Không tính kết quả trận",24,Dim);
        }

        void TrialCard(TrialMap kind,float x,string art,Color accent,string tag,string detail)
        {
            var card = WBox(trialMaps,x,-28,568,632,FlightUI.Surface);
            Wire(card,"Trial"+kind,()=>{
                if (NetGame.I.Busy || NetGame.I.Joined) return;
                trialChoice=kind;
                editingPlane=false;
                SetStep(MenuStep.Aircraft);
            });
            var pic = WBox(card.transform,0,154,558,314,Color.white);
            var tex=Resources.Load<Texture2D>("FreeFlight/"+art);
            pic.type=Image.Type.Simple;
            pic.sprite=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Mid);
            Flat(WBox(card.transform,0,-4,558,5,accent));
            WText(card.transform,-3,-53,500,TrialFlight.Title(kind).ToUpperInvariant(),33,Color.white,true);
            WText(card.transform,-3,-110,500,tag,22,accent,true);
            WText(card.transform,-3,-159,500,detail,22,Color.white,true);
            var cta=WBox(card.transform,0,-248,492,80,Gold);
            var title=WText(cta.transform,0,0,255,"CHỌN PHI CƠ   ›",23,Ink);
            NoShadow(title);
        }

        void OpenTrialMaps()
        {
            if(NetGame.I.Joined || NetGame.I.Busy)return;
            SetExpStage(null,1);
            SetStep(MenuStep.TrialMaps);
        }

        void BuildTrialBanner()
        {
            var bg=Img(game,Top,new Vector2(0,-22),new Vector2(584,86),Panel);
            trialReadout=WText(bg.transform,0,17,560,"",21,WIce);
            trialHint=WText(bg.transform,0,-17,570,"",18,Color.white);
            trialAlert=Txt(game,Top,new Vector2(0,-134),new Vector2(1040,46),"",27,Gold,TextAnchor.MiddleCenter,true);
        }

        void TrialFrame(PlaneController p)
        {
            var flight=TrialFlight.Active;
            trialReadout.text=$"{TrialFlight.Title(flight.Map).ToUpperInvariant()}   •   {p.Pos.y:0} m   •   {p.Velocity.magnitude:0} m/s";
            trialHint.text=flight.Map==TrialMap.Arctic
                ? (flight.Defense ? "F  Tắt radar" : "F  Tập né radar")+"   •   R  Về điểm đầu   •   Esc  Đổi bản đồ"
                : flight.Map==TrialMap.Volcano
                ? (flight.Defense ? "F  Tắt tên lửa" : "F  Tập né tên lửa")+"   •   R  Về điểm đầu   •   Esc  Đổi bản đồ"
                : "R  Về điểm đầu   •   Esc  Đổi bản đồ";
            trialAlert.text=p.Alive ? flight.Alert : "";
            trialAlert.color=flight.Danger ? new Color(1,.43f,.16f) : Gold;
        }
    }
}
