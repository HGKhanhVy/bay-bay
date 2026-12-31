using Text = TMPro.TextMeshProUGUI;
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BayBay
{
    public partial class HUD
    {
        readonly Text[] branchLevel=new Text[3], matStock=new Text[5], matLabels=new Text[9];
        readonly Image[] matTypes=new Image[9], matTiers=new Image[5], matPics=new Image[5];
        readonly string[] materialNames={"Lõi động cơ","Hợp kim giáp","Chip hỏa lực","Đá Cuồng Phong","Đá Thiết Thành",
            "Đá Hư Ảnh","Đá Sinh Mệnh","Đá Ưng Nhãn","Đá Hủy Diệt"};
        static readonly string[] PartKeys={"engine","armor","weapon","stone1","stone2","stone3","stone4","stone5","stone6"};
        static readonly string[] Roman={"I","II","III","IV","V"};
        static readonly Color[] Quality={Color.white,new(.42f,1,.58f),new(.35f,.78f,1),new(.84f,.53f,1),new(1,.81f,.21f)};
        RectTransform matPage;
        Text workStatus,branchHint,matTitle,matRecipe,matSummary,matAmount,workConfirmLabel;
        Button workConfirm,matDirect;
        int materialIndex,sourceTier=1,mergeCount=1;
        bool workBusy;
        AuthClient.WorkOrder pendingWork;

        static int MaxStar(PlaneData p)=>PlaneTier(p.name) switch{GachaRarity.SSR=>5,GachaRarity.S=>4,_=>3};
        static int ShardPrice(PlaneData p)=>MaxStar(p) switch{5=>80,4=>50,_=>30};
        static int WorkshopStock(string id)=>AuthClient.LoggedIn?AuthClient.GetItemQty(id):PlayerPrefs.GetInt("BB_practice_"+id,0);
        static void SavePracticeItem(string id,int qty)=>PlayerPrefs.SetInt("BB_practice_"+id,WorkshopStock(id)+qty);
        static int Copies(PlaneData p)=>WorkshopStock("copy_"+p.name);
        int ShardCount(PlaneData p)=>WorkshopStock("shard_"+p.name)+(WorkRecord(p)?.shards??0);
        static int Stock(int part,int tier)=>WorkshopStock(PartKeys[part]+"_"+tier);
        static int LevelOf(PlayerAircraftDTO record,int i)=>WorkshopStats.Level(record,i);
        static bool Ready(PlayerAircraftDTO record)=>record!=null && LevelOf(record,0)==record.star*10 &&
            LevelOf(record,1)==record.star*10 && LevelOf(record,2)==record.star*10;

        string Changes(PlaneData p,PlayerAircraftDTO record,int part)
        {
            var from=new WorkshopStats(record);
            var to=new WorkshopStats(record,part);
            string Pair(float v,float f,float t)=>$"{v*f:0.##} → {v*t:0.##}";
            var engine=$"Tốc độ {Pair(p.speed,from.speed,to.speed)}   •   Xoay {Pair(p.turn,from.turn,to.turn)}";
            var hp="Máu "+Pair(p.maxHp,from.hp,to.hp);
            var attack="Sát thương "+Pair(p.damage,from.damage,to.damage);
            if(p.roleId==4)attack+=$"   •   Hỗ trợ {from.support*100:0.##} → {to.support*100:0.##}%";
            return part switch{0=>engine,1=>hp,2=>attack,_=>engine+"\n"+hp+"   •   "+attack};
        }

        void UpdateBranches()
        {
            var p=workList[workIndex];
            var r=WorkRecord(p);
            int star=Math.Max(1,r?.star??1),top=star*10;
            workCode.text=$"{PlaneTier(p.name)}   •   BẬC {Roman[star-1]} / {Roman[MaxStar(p)-1]}    •    CẤP {r?.level??1}";
            int done=0;
            for(int i=0;i<3;i++)
            {
                int level=LevelOf(r,i);
                branchLevel[i].text=$"{level}/{top}";
                branchLevel[i].color=level==top?Quality[1]:WIce;
                if(level==top)done++;
            }
            workStatus.text=$"Đạt trần {done}/3   •   Bản phụ {Copies(p)}";
            bool full=done==3,cap=LevelOf(r,workPart)>=top;
            bool promote=full && star<MaxStar(p);
            promotionPanel.gameObject.SetActive(promote);
            foreach(var row in workRows)row.gameObject.SetActive(!promote);
            if(promote)ShowPromotion(p,star);
            else for(int i=0;i<3;i++)ShowUpgrade(i,LevelOf(r,i),star);
            workAction.text=full?(star==MaxStar(p)?"TỐI ĐA":"ĐỘT PHÁ"):cap?"ĐẠT TRẦN":"NÂNG CẤP";
            var stats=new WorkshopStats(r);
            var next=new WorkshopStats(r,workPart);
            string hint=workPart switch {
                0=>$"Tốc độ   {p.speed*stats.speed:0.##} → {p.speed*next.speed:0.##}",
                1=>$"Máu   {p.maxHp*stats.hp:0.##} → {p.maxHp*next.hp:0.##}",
                _=>$"Sát thương   {p.damage*stats.damage:0.##} → {p.damage*next.damage:0.##}"};
            workActionBtn.interactable=!cap || promote;
            LayoutWorkActions(!full);
            branchHint.text=full?(star==MaxStar(p)?"Đã hoàn thiện phi cơ":$"Cần {star} bản phụ để lên bậc {Roman[star]}")
                :cap?"Nâng các bộ phận còn lại để đột phá":hint;
        }

        void BuildMaterials()
        {
            matPage=Rect("Materials",workshop,Mid,new Vector2(0,-42),new Vector2(1920,996));
            var bg=Full("Material backdrop",matPage).gameObject.AddComponent<Image>();
            bg.color=new Color(.01f,.045f,.10f,1);
            var left=WBox(matPage,-648,0,526,926,WInk).transform;
            WText(left,0,404,450,"KHO NGUYÊN LIỆU",32,WIce,true);
            for(int i=0;i<9;i++)
            {
                int slot=i;
                var row=matTypes[i]=WBox(left,0,324-i*88-(i>=3?23:0),480,77,WBlue);
                Wire(row,materialNames[i],()=>{materialIndex=slot;mergeCount=1;RefreshMaterials();});
                WArt(row.transform,-185,0,i<3?85:62,i<3?72:62,MaterialIcon(i));
                matLabels[i]=WText(row.transform,50,0,344,materialNames[i],27,Color.white,true);
            }
            var right=WBox(matPage,278,0,1260,926,WInk).transform;
            matTitle=WText(right,0,370,1150,"",40,Color.white);
            WText(right,0,297,1140,"Chọn cấp đang có để ghép  •  3 nguyên liệu cùng loại đổi được 1 cấp cao hơn",24,WMuted);
            for(int i=0;i<5;i++)
            {
                int t=i+1;
                var card=matTiers[i]=WBox(right,(i-2)*231,114,208,260,WLine);
                Wire(card,"Tier "+t,()=>{sourceTier=t;mergeCount=1;RefreshMaterials();});
                var face=WBox(card.transform,0,0,199,251,WBlue);
                WText(face.transform,0,87,180,"CẤP "+Roman[i],24,Quality[i]);
                // Successive grades add a luminous bezel and paired wing strokes.
                if(t>=2)
                {
                    var glow=WArt(face.transform,0,8,189,156,factoryGlowSprite);
                    var tint=Quality[i];
                    tint.a=.12f+i*.08f;
                    glow.color=tint;
                }
                if(t>=3)
                {
                    var ring=WArt(face.transform,0,8,124,124,ringSprite);
                    ring.color=Color.Lerp(WBlue,Quality[i],.54f);
                }
                if(t>=4)
                    for(int sign=-1;sign<=1;sign+=2)
                    for(int j=0;j<t-3;j++)
                        WBox(face.transform,sign*(65+7*j),12-15*j,27-j*6,7,Quality[i]).transform.localRotation=Quaternion.Euler(0,0,sign*37);
                matPics[i]=WArt(face.transform,0,9,142,106,partArt[0]);
                for(int pip=0;pip<t;pip++)
                    WBox(face.transform,(pip-i*.5f)*21,-60,15,7,Quality[i]);
                matStock[i]=WText(face.transform,0,-88,184,"",27,Color.white);
            }
            matRecipe=WText(right,0,-98,1140,"",33,WIce);
            matSummary=WText(right,0,-165,1120,"",24,WMuted);
            matAmount=WText(right,-35,-264,170,"",32,Color.white);
            void Control(int x,int width,string text,Action action)
            {
                var el=WBox(right,x,-264,width,70,WBlue);
                Wire(el,text,action);
                WText(el.transform,0,0,width-8,text,25,Color.white);
            }
            Control(-182,84,"−",()=>{mergeCount--;RefreshMaterials();});
            Control(103,84,"+",()=>{mergeCount++;RefreshMaterials();});
            Control(243,152,"Tối đa",()=>{mergeCount=10000;RefreshMaterials();});
            var craft=WBox(right,0,-381,510,92,Gold);
            matDirect=Wire(craft,"Merge",DescribeWork);
            NoShadow(WText(craft.transform,0,0,492,"GHÉP NGUYÊN LIỆU",33,WInk));
        }

        void RefreshMaterials()
        {
            for(int i=0;i<9;i++)
            {
                matTypes[i].color=i==materialIndex?new Color(.04f,.32f,.41f):WBlue;
                matLabels[i].color=i==materialIndex?WIce:Color.white;
            }
            matTitle.text=materialNames[materialIndex].ToUpperInvariant()+(materialIndex<3?"":"   /   "+AircraftCatalogSync.Role(materialIndex-2)?.name);
            for(int i=0;i<5;i++)
            {
                matTiers[i].color=i+1==sourceTier?WIce:WLine;
                matPics[i].sprite=MaterialIcon(materialIndex);
                matPics[i].color=materialIndex<3?Quality[i]:Color.white;
                matStock[i].text="× "+Stock(materialIndex,i+1);
            }
            int have=Stock(materialIndex,sourceTier);
            int max=sourceTier<5?Math.Min(have/3,10000):0;
            mergeCount=Mathf.Clamp(mergeCount,1,Math.Max(1,max));
            matAmount.text=sourceTier==5?"—":mergeCount.ToString();
            matRecipe.text=sourceTier==5?"Cấp V là cấp cao nhất":$"{mergeCount*3} cấp {Roman[sourceTier-1]}    →    {mergeCount} cấp {Roman[sourceTier]}";
            matSummary.text=!AuthClient.LoggedIn?"Đăng nhập để ghép và lưu nguyên liệu":sourceTier==5?"Chọn một cấp thấp hơn để ghép":
                max==0?$"Còn thiếu {3-have} nguyên liệu cùng cấp":$"Sau khi ghép còn {have-3*mergeCount} cấp {Roman[sourceTier-1]}   •   Có {Stock(materialIndex,sourceTier+1)+mergeCount} cấp {Roman[sourceTier]}";
            matDirect.interactable=max>0 && AuthClient.LoggedIn;
            matDirect.image.color=matDirect.interactable?Gold:Slate;
            var caption=matDirect.GetComponentInChildren<Text>();
            caption.color=matDirect.interactable?Ink:Color.white;
            caption.text=!AuthClient.LoggedIn?"CẦN ĐĂNG NHẬP":sourceTier==5?"ĐÃ TỐI ĐA":max==0?"THIẾU NGUYÊN LIỆU":"GHÉP NGUYÊN LIỆU";
        }

        string sessionMatch;
        void TrackSupply(bool start)
        {
            if(!AuthClient.LoggedIn || AuthClient.CurrentProfile==null)return;
            if(start)sessionMatch=null;
            else if(string.IsNullOrEmpty(sessionMatch))return;
            var order=new AuthClient.WorkOrder{action=start?"start":"finish",match=sessionMatch,version=AuthClient.CurrentProfile.workshopVersion};
            StartCoroutine(AuthClient.Workshop(order,(quote,error)=>{
                if(!this||quote==null)return;
                sessionMatch=start?AuthClient.CurrentProfile?.supply?.match:null;
                if(!start && end && end.gameObject.activeInHierarchy)
                    WText(end,0,-189,1040,quote.message,22,WIce);
            }));
        }
        Text supplyLabel,supplyHint;
        static int Chests=>AuthClient.GetItemQty("supply")+AuthClient.GetItemQty("supply_bonus");
        void ShowSupply(PlaneData p)
        {
            var supply=AuthClient.CurrentProfile?.supply;
            int count=supply?.day==DateTime.UtcNow.AddHours(7).ToString("yyyy-MM-dd")?supply.completed:0;
            supplyLabel.text=$"Tiếp tế hôm nay   {count}/3 trận   •   {Chests} hòm";
            supplyHint.text=!AuthClient.LoggedIn?"Luyện tập  •  Đăng nhập để lưu nâng cấp":Chests==0?"Xem nhiệm vụ nhận linh kiện và mảnh":$"Nhận mảnh {p.title} và đá vai trò  ›";
        }
        void SupplyDetails()
        {
            if(workBusy || workList.Length==0)return;
            var p=workList[workIndex];
            workDialog.gameObject.SetActive(true);
            dialogIcon.sprite=ShardIcon(p.name);
            GradeMark(dialogIcon,0);
            if(Chests>0){
                // The chest grants fragments for this selected aircraft, plus role stones.
                RequestWork(new AuthClient.WorkOrder{version=AuthClient.CurrentProfile.workshopVersion,
                    aircraft=p.name,action="claim",preview=true},"Mảnh "+p.title+" và đá "+AircraftCatalogSync.RoleName(p)+"   •   Chọn phi cơ khác ở tab Ghép phi cơ để đổi mục tiêu.");
                return;
            }
            workConfirm.gameObject.SetActive(false);
            dialogTitle.text="Tiếp tế hằng ngày";
            dialogBody.text="Hoàn thành trận từ 45 giây khi đăng nhập.\n\nTrận 1    +4 Lõi động cơ I\nTrận 2    +4 Hợp kim giáp I và +4 Chip hỏa lực I\nTrận 3    +1 hòm chọn 4 mảnh và 2 đá vai trò I\n\n"+
                $"Mỗi 7 ngày hoàn thành đủ 3 trận được thêm 12 mảnh.\nTiến độ    {AuthClient.CurrentProfile?.supply?.days??0}/7 ngày   •   Làm mới lúc 0 giờ Việt Nam.";
        }

        void DescribeQuickUpgrade()
        {
            if(workBusy || assembly || matPage.gameObject.activeSelf)return;
            var p=workList[workIndex];
            var record=WorkRecord(p);
            if(Ready(record))return;
            dialogIcon.sprite=p.icon;
            GradeMark(dialogIcon,0);
            workDialog.gameObject.SetActive(true);
            RequestWork(new AuthClient.WorkOrder{
                action="upgradeAll",aircraft=p.name,preview=true,
                version=AuthClient.CurrentProfile?.workshopVersion??0
            },"");
        }

        string QuickUpgradeDetails(PlayerAircraftDTO record,UpgradeLevelsDTO target)
        {
            string Row(int i,int next)
            {
                int current=LevelOf(record,i);
                string value=current==next?$"{current}  (giữ nguyên)":$"{current} → <color=#65F7DC>{next}</color>";
                return $"{PartNames[i]}   {value}";
            }
            return $"{Row(0,target.engine)}\n{Row(1,target.armor)}\n{Row(2,target.weapon)}"+
                $"\n<color=#FFC45D>Giới hạn cấp {record.star*10}   •   Không tự đột phá</color>";
        }

        void DescribeWork()
        {
            if(workBusy)return;
            var order=new AuthClient.WorkOrder{version=AuthClient.CurrentProfile?.workshopVersion??0,preview=true};
            string detail="";
            if(matPage.gameObject.activeSelf)
            {
                order.action="merge";order.part=PartKeys[materialIndex];order.tier=sourceTier;order.count=mergeCount;
                dialogIcon.sprite=MaterialIcon(materialIndex);
                GradeMark(dialogIcon,sourceTier+1);
            }
            else
            {
                var p=workList[workIndex];
                var r=WorkRecord(p);
                order.aircraft=p.name;
                order.action=assembly?(r==null?"assemble":"copy"):Ready(r)?"promote":"upgrade";
                order.part=PartKeys[workPart];
                dialogIcon.sprite=actionArt.sprite;
                GradeMark(dialogIcon,0);
                if(!assembly)detail=Changes(p,r,order.action=="promote"?3:workPart);
                else detail=r==null?"Mở khóa ở cấp 1":"Bản phụ dùng để đột phá. Phi cơ chính được giữ nguyên.";
            }
            workDialog.gameObject.SetActive(true);
            RequestWork(order,detail);
        }

        void CommitWork()
        {
            if(workBusy||pendingWork==null)return;
            var order=pendingWork;
            order.preview=false;
            RequestWork(order,"");
        }

        void RequestWork(AuthClient.WorkOrder order,string detail)
        {
            workBusy=true;
            pendingWork=null;
            workConfirm.gameObject.SetActive(false);
            dialogTitle.text=order.preview?"Đang kiểm tra kho…":"Đang xác nhận…";
            dialogBody.text=detail;
            StartCoroutine(AuthClient.Workshop(order,(quote,error)=>{
                if(!this)return;
                workBusy=false;
                if(quote==null)
                {
                    dialogTitle.text="Chưa thể thực hiện";
                    dialogBody.text=error;
                    RefreshWorkbench();
                    return;
                }
                if(order.preview)
                {
                    dialogTitle.text=quote.message;
                    if(order.action=="upgradeAll")
                    {
                        order.target=quote.target;
                        var record=WorkRecord(workList[workIndex]);
                        if(record==null || order.target==null)
                        {
                            dialogBody.text="Hãy tải lại Xưởng để kiểm tra cấp phi cơ.";
                            return;
                        }
                        detail=QuickUpgradeDetails(record,order.target);
                    }
                    var lines=quote.costs.Select(x=>{
                        string color=x.have>=x.need?"#65F7DC":"#FF9578";
                        var name=order.action=="merge"?x.name:x.name.Replace(order.aircraft,workList[workIndex].title);
                        return $"{name}   <color={color}>{x.have}/{x.need}</color>";
                    }).ToArray();
                    string costs=string.Join("\n",Enumerable.Range(0,(lines.Length+1)/2).Select(i=>string.Join("     •     ",lines.Skip(i*2).Take(2))));
                    dialogBody.text=detail+"\n\nĐang có / Cần dùng\n"+costs+(quote.canPay?"":"\n\n<color=#FFC45D>Chưa đủ nguyên liệu</color>");
                    pendingWork=quote.canPay?order:null;
                    workConfirmLabel.text=order.action switch{
                        "promote"=>"ĐỘT PHÁ","upgradeAll"=>"NÂNG CẤP NHANH",_=>"XÁC NHẬN"};
                    workConfirm.gameObject.SetActive(quote.canPay);
                    return;
                }
                RefreshWorkbench();
                CloseWork();
                Sfx.PlayUI("Door",.65f);
                if(!matPage.gameObject.activeSelf)factoryStage3D.TriggerShockwave(WIce,32);
                if(order.action=="assemble")
                {
                    OpenWorkshop(false);
                    SelectWorkPlane(Array.FindIndex(workList,p=>p.name==order.aircraft));
                }
            }));
        }

        void RefreshWorkbench()
        {
            if(AuthClient.LoggedIn)ApplyServerBootstrapToUI(true);
            if(matPage.gameObject.activeSelf)RefreshMaterials();
            else if(workList.Length>0)SelectWorkPlane(workIndex);
        }
    }
}
