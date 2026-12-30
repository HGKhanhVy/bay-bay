using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BayBay
{
    public partial class HUD
    {
        Button confirm;
        Image rolePill;
        bool previewOnly;
        Text filterHint;
        readonly List<int> filterIds = new();

        void BuildRoleFilters()
        {
            foreach (var row in filterBgs)
            {
                row.gameObject.SetActive(false);
                Destroy(row.gameObject);
            }
            filterBgs.Clear();
            filterIds.Clear();
            AddRoleFilter(null, mm.config.planes.Length);
            foreach (var item in AircraftCatalogSync.Roles)
            {
                int count = mm.config.planes.Count(p => p.roleId == item.id);
                if (item.active && count > 0) AddRoleFilter(item, count);
            }
            if (!filterHint)
                filterHint = Txt(hangarScreen, Vector2.up, new Vector2(68,-710),new Vector2(303,116),
                    "",19,Dim,TextAnchor.UpperLeft);
        }

        void AddRoleFilter(AircraftRoleDTO info, int count)
        {
            int id = info?.id ?? 0;
            var tint = info?.Accent ?? new Color(.64f,.56f,1f);
            var bg = Img(hangarScreen,Vector2.up,new Vector2(64,-228-67*filterBgs.Count),new Vector2(284,56),Glass);
            bg.name = "Role_" + (info?.code ?? "All");
            bg.raycastTarget = true;
            var button = bg.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            button.onClick.AddListener(() => { Sfx.PlayUI(Sfx.Click); ApplyFilter(id); });
            var left = new Vector2(0,.5f);
            var icon = Rect(info?.icon ?? "All",bg.transform,left,new Vector2(16,0),Vector2.one*32);
            RoleIcon(icon,info?.icon,tint);
            Txt(bg.transform,left,new Vector2(63,0),new Vector2(161,46),info?.name ?? "Tất cả",22,Color.white,TextAnchor.MiddleLeft,true);
            Txt(bg.transform,new Vector2(1,.5f),new Vector2(-18,0),new Vector2(42,38),count.ToString(),20,
                Color.Lerp(tint,Color.white,.42f),TextAnchor.MiddleRight,true);
            filterBgs.Add(bg);
            filterIds.Add(id);
        }

        void RoleIcon(Transform icon,string key,Color tint)
        {
            void Bar(float x,float y,float w,float h,float degrees=0)
            {
                var line=Img(icon,Mid,new Vector2(x,y),new Vector2(w,h),tint);
                line.sprite=null;
                line.transform.localRotation=Quaternion.Euler(0,0,degrees);
            }
            switch(key)
            {
                case "Icon_Fighter":
                    for(int i=-1;i<=1;i+=2){Bar(6*i,5,17,4,-36*i);Bar(6*i,-4,17,4,-36*i);}
                    break;
                case "Icon_Tank":
                    Bar(0,11,24,4);Bar(0,2,4,14);
                    for(int i=-1;i<=1;i+=2){Bar(11*i,4,4,15);Bar(6*i,-8,16,4,42*i);}
                    break;
                case "Icon_Assassin":
                    Bar(0,0,5,29,-32);Bar(0,0,5,29,32);
                    Bar(-6,-7,12,3,-32);Bar(6,-7,12,3,32);
                    break;
                case "Icon_Support":
                    Bar(0,0,8,26);Bar(0,0,26,8);
                    break;
                case "Icon_Marksman":
                    var ring=Img(icon,Mid,Vector2.zero,Vector2.one*23,tint);
                    ring.sprite=ringSprite;ring.type=Image.Type.Simple;
                    for(int i=-1;i<=1;i+=2){Bar(i*12,0,9,3);Bar(0,i*12,3,9);}
                    Bar(0,0,4,4);
                    break;
                case "Icon_Artillery":
                    Bar(-4,4,22,7,48);Bar(6,3,16,5,48);Bar(0,-10,25,5);
                    break;
                default:
                    for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)Bar(i*7,j*7,10,10);
                    break;
            }
        }

        void ApplyFilter(int id)
        {
            if (equipping) return;
            var planes=mm.config.planes;
            var matches=Enumerable.Range(0,planes.Length).Where(i=>id==0 || planes[i].roleId==id).ToArray();
            if (matches.Length==0) return;
            filterRole=id;
            var info=AircraftCatalogSync.Role(id);
            filterHint.text=info?.description ?? "";
            for(int i=0;i<filterBgs.Count;i++)
            {
                var tint = info?.Accent ?? new Color(.6f,.46f,1);
                filterBgs[i].color=filterIds[i]==id ? Color.Lerp(Glass,tint,.46f) : Glass;
            }
            float spacing=id==0 ? Mathf.Min(172,1832f/planes.Length) : 172;
            for(int i=0;i<cardRects.Count;i++)
            {
                int col=System.Array.IndexOf(matches,i);
                cardRects[i].gameObject.SetActive(col>=0);
                if(col<0)continue;
                cardRects[i].localScale=Vector3.one*(id==0?1:1.12f);
                cardRects[i].anchoredPosition=new Vector2((col-(matches.Length-1)*.5f)*spacing,24);
            }
            int current=MatchManager.Selected;
            int first=System.Array.FindIndex(matches,i=>mm.CanFly(i));
            int next=matches.Contains(current) && mm.CanFly(current) ? current : matches[Mathf.Max(0,first)];
            if(next==current && !previewOnly && mm.CanFly(current))Pick(current,false);
            else ChooseCard(next);
        }

        void ChooseCard(int i)
        {
            if(equipping || (filterRole!=0 && mm.config.planes[i].roleId!=filterRole))return;
            previewOnly=!mm.CanFly(i);
            if(previewOnly)
            {
                mm.ShowPlane(i,true);
                DisplayPlane(i);
                SetConfirm(false);
            }
            else Pick(i);
        }

        void SetConfirm(bool canStart)
        {
            confirm.interactable=canStart;
            confirmLabel.text=!canStart ? "CHƯA MỞ KHÓA" : !NetGame.I.Joined ? trialChoice != TrialMap.None ? "BAY THỬ" : ExpeditionRun.Stage != null ? "XUẤT KÍCH" : "VÀO TRẬN" :
                NetGame.I.Picking ? "CHỌN PHI CƠ" : NetGame.IsHost ? "VÀO PHÒNG CHỜ" : "SẴN SÀNG";
        }
    }
}
