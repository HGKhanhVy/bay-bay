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
            BtnSmall(modeScreen,Vector2.one,new Vector2(-94,-112),new Vector2(260,56),
                "Bay thử map",new Color(.04f,.48f,.64f),OpenTrialMaps,24).name="FreeFlight";
            trialMaps = Full("TrialMaps", layout);
            var bg = WBox(trialMaps,0,0,5000,3200,Ink);
            Flat(bg);
            var top = WBox(trialMaps,0,486,1920,108,WInk);
            var back = WBox(top.transform,-858,0,94,56,WBlue);
            Wire(back,"Back",Back);
            WArrow(back.transform,0,0,-1,Color.white,23);
            WText(top.transform,-405,0,740,"BAY THỬ MAP",38,Color.white,true);
            WText(top.transform,570,0,680,"LUYỆN TẬP    /    BAY TỰ DO",23,WIce);
            WText(trialMaps,0,352,1500,"Chọn bản đồ",48,Color.white);
            TrialCard(TrialMap.Volcano,-432,"LoLua",new Color(1,.51f,.18f),
                "Núi lửa • 4 cửa hang","Bay xuyên núi, né thác dung nham và đá nóng.");
            TrialCard(TrialMap.Islands,432,"Islands",WIce,
                "Đảo nổi • Không có hiểm họa núi lửa","Tập nhào lộn và luồn qua các đảo trên tầng mây.");
            WText(trialMaps,0,-447,1550,"Không giới hạn thời gian   •   Tự hồi sinh   •   Không tính kết quả trận",24,Dim);
        }

        void TrialCard(TrialMap kind,float x,string art,Color accent,string tag,string detail)
        {
            var card = WBox(trialMaps,x,-42,820,656,new Color(.092f,.15f,.255f));
            Wire(card,"Trial"+kind,()=>{
                if (NetGame.I.Busy || NetGame.I.Joined) return;
                trialChoice=kind;
                editingPlane=false;
                SetStep(MenuStep.Aircraft);
            });
            var pic = WBox(card.transform,0,111,810,424,Color.white);
            var tex=Resources.Load<Texture2D>("FreeFlight/"+art);
            pic.type=Image.Type.Simple;
            pic.sprite=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Mid);
            Flat(WBox(card.transform,0,-102,810,5,accent));
            WText(card.transform,-154,-155,438,TrialFlight.Title(kind).ToUpperInvariant(),33,Color.white,true);
            WText(card.transform,-40,-210,670,tag,22,accent,true);
            WText(card.transform,-10,-264,730,detail,23,Color.white,true);
            var cta=WBox(card.transform,238,-164,272,64,accent);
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
            trialHint.text=flight.Map==TrialMap.Volcano
                ? (flight.Defense ? "F  Tắt tên lửa" : "F  Tập né tên lửa")+"   •   R  Về điểm đầu   •   Esc  Đổi map"
                : "R  Về điểm đầu   •   Esc  Đổi map";
            trialAlert.text=p.Alive ? flight.Alert : "";
            trialAlert.color=flight.Danger ? new Color(1,.43f,.16f) : Gold;
        }
    }
}
