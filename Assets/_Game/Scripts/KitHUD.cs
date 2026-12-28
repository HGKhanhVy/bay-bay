using UnityEngine;
using UnityEngine.UI;

namespace BayBay
{
    public partial class HUD
    {
        readonly Image[] dial=new Image[4];
        readonly Text[] kitTimer=new Text[4];
        Text combatInfo;
        bool ultReady;
        static readonly string[] bindings={"Q","E","C","SPACE"};
        static readonly int[] slotsByColumn={2,0,1,3};

        // Small vector pictograms stay sharp at every canvas scale.
        void Glyph(Transform parent, SkillId id,Color c)
        {
            void Stroke(float x,float y,float len,float rot)
            {
                var bar=Img(parent,Mid,new Vector2(x,y),new Vector2(len,3.8f),c);
                bar.transform.localRotation=Quaternion.Euler(0,0,rot);
            }
            switch(id)
            {
                case SkillId.Guard:case SkillId.Shield:case SkillId.Resonate:case SkillId.Absorb:case SkillId.Thermal:case SkillId.Fortress:
                    Stroke(0,14,27,0);
                    for(int s=-1;s<=1;s+=2){Stroke(s*12,5,20,90);Stroke(s*6,-10,18,s*42);}
                    if(id!=SkillId.Guard)Stroke(0,3,12,90);
                    break;
                case SkillId.HealPulse:case SkillId.RepairLink:case SkillId.Hive:case SkillId.Sanctuary:case SkillId.Link:case SkillId.Prism:
                    Stroke(0,0,30,0);Stroke(0,0,30,90);
                    if(id!=SkillId.HealPulse)for(int s=-1;s<=1;s+=2)Stroke(s*11,10,11,45*s);
                    break;
                case SkillId.Roll:case SkillId.SideSlip:case SkillId.Dive:case SkillId.Overdrive:
                    for(int s=-1;s<=1;s+=2){Stroke(-6,7*s,18,-45*s);Stroke(7,7*s,18,-45*s);} break;
                case SkillId.Cloak:case SkillId.Scope:case SkillId.Echo:case SkillId.PhaseShift:case SkillId.Night:
                    for(int s=-1;s<=1;s+=2){Stroke(-9,6*s,22,32*s);Stroke(9,6*s,22,-32*s);}
                    Img(parent,Mid,Vector2.zero,Vector2.one*9,c,true);break;
                default:
                    int n=3+(int)id%5;
                    for(int j=0;j<n;j++){
                        float a=j*360f/n;
                        Stroke(11*Mathf.Cos(a*Mathf.Deg2Rad),11*Mathf.Sin(a*Mathf.Deg2Rad),15,a+(int)id%3*20);
                    }
                    break;
            }
        }
        void BuildKit(PlaneController p,bool racing)
        {
            var area=Img(game,racing?new Vector2(0,1):Bottom,racing?new Vector2(36,-452):new Vector2(0,26),
                new Vector2(714,146),new Color(.023f,.039f,.093f,.88f)).rectTransform;
            if(racing)area.localScale=Vector3.one*.9f;
            for(int col=0;col<4;col++)
            {
                int i=slotsByColumn[col];
                var skill=p.Skill(i);
                var c=i==3?Gold:Color.Lerp(p.AbilityColor,Color.white,.36f);
                float x=col*172-258;
                var root=Img(area,Mid,new Vector2(x,9),Vector2.one*(i==3?78:64),new Color(.08f,.12f,.21f),true);
                Glyph(root.transform,skill.id,c);
                var arc=dial[i]=Img(root.transform,Mid,Vector2.zero,root.rectTransform.sizeDelta,c);
                arc.sprite=ringSprite;arc.type=Image.Type.Filled;arc.fillMethod=Image.FillMethod.Radial360;
                kitTimer[i]=Txt(root.transform,Mid,Vector2.zero,new Vector2(70,42),"",21,Color.white,TextAnchor.MiddleCenter,true);
                var key=Img(area,Mid,new Vector2(x,-23),new Vector2(i==3?78:38,24),c);
                var hot=Txt(key.transform,Mid,Vector2.zero,key.rectTransform.sizeDelta,racing&&i==3?"V":bindings[i],18,Ink,TextAnchor.MiddleCenter,true);
                NoShadow(hot);
                var label=Txt(area,Mid,new Vector2(x,-51),new Vector2(168,30),skill.title,19,Color.white,TextAnchor.MiddleCenter,true);
                label.resizeTextForBestFit=true; label.resizeTextMinSize=15; label.resizeTextMaxSize=19;
            }
            combatInfo=Txt(area,Mid,new Vector2(0,57),new Vector2(680,26),"",18,Color.white,TextAnchor.MiddleCenter,true);
            ultReady=false;
        }
        void KitFrame(PlaneController p,Racer r=null)
        {
            bool racing=r!=null;
            for(int i=0;i<4;i++)
            {
                float wait=racing?RaceManager.I.SkillWait(r,i):p.CooldownLeft(i);
                float full=racing?RaceManager.Duration(r,i):p.Skill(i).cooldown;
                float fill=Mathf.Clamp01(1-wait/full);
                bool charging=i==3 && !racing && !p.CanCast(3);
                if(charging)fill=Mathf.Min(fill,p.Charge*.01f);
                dial[i].fillAmount=fill;
                kitTimer[i].text=charging?$"{Mathf.FloorToInt(p.Charge)}%":wait>0?Mathf.CeilToInt(wait).ToString():"";
                var hub=dial[i].transform.parent;
                for(int j=0;j<hub.childCount-2;j++)
                    if(hub.GetChild(j).gameObject.activeSelf!=(fill>=1))hub.GetChild(j).gameObject.SetActive(fill>=1);
                if(i!=3)continue;
                bool ready=fill>=1;
                if(!ultReady && ready)Sfx.PlayUI("WinTone",.48f);
                ultReady=ready;
                dial[i].color=ready?Color.Lerp(Gold,Color.white,.5f+.5f*Mathf.Sin(Time.time*6)):Gold;
            }
            if(racing){combatInfo.text="C  /  NÉ HOẶC ĐỠ     •     V  /  TUYỆT KỸ";return;}
            string note=p.Guarding ? "GIÁP "+(p.GuardSide switch {-1=>"TRÁI",1=>"PHẢI",2=>"SAU",_=>"TRƯỚC"}) :
                p.Jammed?"NHIỄU RADAR":p.Recast?"SPACE • LAO TỚI DẤU":p.data.passive;
            if(p.Barrier>0)note+=$"   +{p.Barrier:0} GIÁP";
            if(p.data.name=="Inferno")note+=$"    {p.Heat*100:0}% NHIỆT";
            if(p.data.name=="BoNgua")note+=$"    C ×{p.Charges}";
            combatInfo.text=note;
        }
    }
}
