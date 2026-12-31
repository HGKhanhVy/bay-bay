using Text = TMPro.TextMeshProUGUI;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace BayBay
{
    public partial class HUD
    {
        // Local preview for instant switching. A server quote is still required to spend.
        [Serializable] class RecipePreview
        {
            public int[] steps,parts,stones;
        }

        RecipePreview recipes;
        readonly Text[] partCostName=new Text[3],partCostQty=new Text[3];
        RectTransform promotionPanel;
        readonly Text[] priceHeaders=new Text[3];
        readonly Text[,] promotionQty=new Text[4,3];
        Image promoStone,copyIcon;
        Text promoStoneName,copyName,copyQty;
        static readonly Color CostMissing=new(1,.57f,.44f);
        static void Balance(Text text,int have,int need)
        {
            text.text=need==0?"—":$"{have}/{need}";
            text.color=need==0?WLine:have>=need?Quality[1]:CostMissing;
        }

        static int ItemGrade(string key)
        {
            if(string.IsNullOrEmpty(key))return 0;
            var split=key.Split('_');
            return split.Length==2 && Array.IndexOf(PartKeys,split[0])>=0 &&
                int.TryParse(split[1],out var t) && t>=1 && t<=5 ? t : 0;
        }

        // Attach the grade to an icon, including recycled summon and confirmation views.
        void GradeMark(Image icon,int tier)
        {
            var existing=icon.transform.Find("Material grade");
            if(!existing && tier==0)return;
            if(!existing)
            {
                float h=icon.rectTransform.sizeDelta.y;
                var plate=WBox(icon.transform,h*.39f,-h*.32f,h*.44f,h*.30f,WInk);
                plate.name="Material grade";
                WText(plate.transform,0,0,h*.40f,"",Mathf.RoundToInt(h*.185f),WIce);
                existing=plate.transform;
            }
            existing.gameObject.SetActive(tier>0);
            if(tier==0)return;
            var label=existing.GetComponentInChildren<Text>(true);
            label.text=Roman[tier-1];
            label.color=Quality[tier-1];
        }

        void ShowUpgrade(int part,int level,int star)
        {
            if(level>=star*10)
            {
                partCostName[part].text="Đã đạt trần";
                partCostQty[part].text="Đủ cấp";
                partCostQty[part].color=Quality[1];
                return;
            }
            int k=((star-1)*3+(level-1)%10/3)*2;
            int tier=recipes.steps[k],need=recipes.steps[k+1];
            partCostName[part].text=materialNames[part]+" "+Roman[tier-1];
            Balance(partCostQty[part],Stock(part,tier),need);
        }

        void BuildPromotionTable()
        {
            recipes=JsonUtility.FromJson<RecipePreview>(Resources.Load<TextAsset>("Workshop/RecipePreview").text);
            var panel=promotionPanel=Full("Promotion costs",upgradeView);
            for(int c=0;c<3;c++)
                priceHeaders[c]=WText(panel,22+c*81,66,78,"",20,WIce);
            for(int i=0;i<4;i++)
            {
                var row=WBox(panel,0,22-i*46,465,44,i%2==0?WBlue:WInk).transform;
                var icon=WArt(row,-205,0,46,41,partArt[i]);
                var title=WText(row,-100,0,155,materialNames[i],20,Color.white,true);
                if(i==3){promoStone=icon;promoStoneName=title;}
                for(int c=0;c<3;c++)promotionQty[i,c]=WText(row,22+c*81,0,78,"",21,WIce);
            }
            var spare=WBox(panel,0,-164,465,43,WBlue).transform;
            copyIcon=WArt(spare,-199,0,61,42,null);
            copyName=WText(spare,-33,0,261,"",20,Color.white,true);
            copyQty=WText(spare,182,0,81,"",21,WIce);
        }

        void ShowPromotion(PlaneData p,int star)
        {
            workStatus.text="Đột phá bậc "+Roman[star];
            int role=2+p.roleId;
            actionArt.sprite=promoStone.sprite=MaterialIcon(role);
            promoStoneName.text=materialNames[role];
            copyIcon.sprite=p.icon;
            copyName.text="Bản phụ "+p.title;
            Balance(copyQty,Copies(p),star);
            int col=0;
            for(int t=0;t<5;t++)
            {
                int k=(star-1)*5+t;
                if(recipes.parts[k]==0 && recipes.stones[k]==0)continue;
                priceHeaders[col].text="Cấp "+Roman[t];
                priceHeaders[col].color=Quality[t];
                for(int i=0;i<4;i++)
                    Balance(promotionQty[i,col],Stock(i==3?role:i,t+1),i==3?recipes.stones[k]:recipes.parts[k]);
                col++;
            }
            for(int c=0;c<3;c++)
            {
                priceHeaders[c].gameObject.SetActive(c<col);
                for(int i=0;i<4;i++)promotionQty[i,c].gameObject.SetActive(c<col);
            }
        }
    }
}
