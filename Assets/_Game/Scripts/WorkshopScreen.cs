using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BayBay
{
    public partial class HUD
    {
        static readonly Color WInk = new(.022f,.068f,.145f,.995f);
        static readonly Color WBlue = new(.065f,.142f,.245f,.97f);
        static readonly Color WLine = new(.20f,.37f,.54f);
        static readonly Color WIce = new(.13f,1,.99f);
        static readonly Color WMuted = new(.70f,.81f,.92f);
        static readonly string[] PartNames = {"Động cơ","Giáp","Vũ khí"};
        RectTransform workshop;
        FactoryViewportInput preview;
        PlaneData[] workList;
        int workIndex, workPart;
        bool assembly;
        int PageSize => assembly ? 4 : 5;
        readonly Sprite[] partArt = new Sprite[4], roleStones = new Sprite[6];
        readonly Image[] workTabs = new Image[3], workRows = new Image[3];
        readonly Text[] tabTitles = new Text[3];
        readonly Image[] tileRims = new Image[5], tileFaces = new Image[5], tileIcons = new Image[5];
        readonly Text[] tileNames = new Text[5], tileCounts = new Text[5];
        readonly GameObject[] tileMarks = new GameObject[5];
        readonly Image[] tileShards = new Image[5];
        RectTransform upgradeView, shardView, workDialog;
        Image workRoleMark, shardPlane, actionArt, dialogIcon;
        Text workCode, workName, workRole, workAction, shardCount, shardState, dialogTitle, dialogBody, workSound;
        Button workPrev, workNext, workActionBtn, quickUpgradeBtn;
        Image actionFill;
        Image formPicker;
        readonly Image[] formChoices = new Image[5];
        Text formLabel, poseLabel;
        int previewStar;
        bool deployed;

        Image WBox(Transform parent, float x, float y, float w, float h, Color c)
            => Img(parent, Mid, new Vector2(x,y),new Vector2(w,h),c);

        Text WText(Transform parent, float x, float y, float width, string label, int size,
            Color color, bool left=false)
        {
            var t=Txt(parent,Mid,new Vector2(x,y),new Vector2(width,size*1.5f),label,size,color,
                left?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter,true);
            t.fontStyle=FontStyle.Italic;
            t.resizeTextForBestFit=true;
            t.resizeTextMinSize=size;
            t.resizeTextMaxSize=size*2;
            return t;
        }

        static Button Wire(Image panel, string label, Action action)
        {
            panel.name=label;
            panel.raycastTarget=true;
            var button=panel.gameObject.AddComponent<Button>();
            button.targetGraphic=panel;
            button.navigation=new Navigation{mode=Navigation.Mode.None};
            button.onClick.AddListener(()=>{Sfx.PlayUI(Sfx.Click);action();});
            return button;
        }

        Image WArt(Transform parent, float x, float y, float w, float h, Sprite sprite)
        {
            var pic=WBox(parent,x,y,w,h,Color.white);
            pic.sprite=sprite;
            pic.preserveAspect=true;
            pic.type=Image.Type.Simple;
            return pic;
        }

        void WArrow(Transform parent,float x,float y,int direction,Color c,float size=21)
        {
            for(int sign=-1;sign<=1;sign+=2)
                WBox(parent,x,y+sign*size*.31f,size,size*.27f,c).transform.localRotation=
                    Quaternion.Euler(0,0,-direction*sign*42);
        }

        void EnsureParts()
        {
            if(partArt[0] && roleStones[0])return;
            var stones=Resources.Load<Texture2D>("Workshop/RoleStones");
            // Content bounds in the source PNG, measured from the upper left.
            void Stone(int role,int x,int y,int width,int height)
            {
                float sx=stones.width/1536f, sy=stones.height/1024f;
                var region=new UnityEngine.Rect(x*sx,stones.height-(y+height)*sy,width*sx,height*sy);
                var sprite=Sprite.Create(stones,region,Mid,100,0,SpriteMeshType.FullRect);
                sprite.name=PartKeys[role+2];
                roleStones[role-1]=sprite;
            }
            Stone(1,50,39,477,437);
            Stone(2,552,12,434,480);
            Stone(3,1036,19,437,454);
            Stone(4,40,516,471,462);
            Stone(5,523,499,489,484);
            Stone(6,1050,485,444,505);

            var atlas=Resources.Load<Texture2D>("Workshop/Parts");
            int w=atlas.width/2,h=atlas.height/2;
            for(int i=0;i<4;i++)
                partArt[i]=Sprite.Create(atlas,new UnityEngine.Rect(i%2*w,(1-i/2)*h,w,h),Mid,100,0,SpriteMeshType.FullRect);
        }

        Sprite MaterialIcon(int index)=>index<3?partArt[index]:roleStones[index-3];

        void BuildWorkshop()
        {
            EnsureParts();
            workshop=Full("Workshop",layout);
            var backing=Full("Backdrop",workshop);
            backing.offsetMin=Vector2.one*-4000;
            backing.offsetMax=Vector2.one*4000;
            backing.gameObject.AddComponent<Image>().color=WInk;
            var bg=Full("Sky dock",workshop).gameObject.AddComponent<RawImage>();
            bg.texture=Resources.Load<Texture2D>("Workshop/Hangar");
            bg.raycastTarget=false;
            var shadow=WArt(workshop,-250,-92,1190,365,factoryGlowSprite);
            shadow.color=new Color(.005f,.018f,.073f,.94f);
            shadow.preserveAspect=false;
            // Keep the Gacha render texture's pixel aspect while cropping the
            // unused top and bottom of its 4:3 frame for the wider workbench.
            var window=Rect("Turntable",workshop,Mid,new Vector2(-264,86),new Vector2(1312,746));
            var view=window.gameObject.AddComponent<RawImage>();
            view.texture=factoryStage3D.OutputTexture;
            float visibleHeight=window.rect.height/window.rect.width*view.texture.width/view.texture.height;
            view.uvRect=new UnityEngine.Rect(0,(1-visibleHeight)*.5f,1,visibleHeight);
            preview=window.gameObject.AddComponent<FactoryViewportInput>();
            preview.stage=factoryStage3D;
            var tip=WBox(workshop,-264,-231,499,48,new Color(.02f,.05f,.11f,.78f));
            var orbit=WArt(tip.transform,-210,0,51,18,ringSprite);
            orbit.preserveAspect=false;
            WArrow(tip.transform,-194,4,1,Color.white,10);
            WArrow(tip.transform,-226,-4,-1,Color.white,10);
            WText(tip.transform,25,1,427,"Kéo để xoay   •   Bấm để bay một vòng",21,Color.white);
            BuildWorkshopHeader();
            BuildWorkbench();
            BuildWorkCards();
            var supply=WBox(workshop,-669,394,515,86,WInk);
            Wire(supply,"Daily supplies",SupplyDetails);
            supplyLabel=WText(supply.transform,0,17,482,"",22,WIce);
            supplyHint=WText(supply.transform,0,-16,482,"",19,Color.white);
            formPicker=WBox(workshop,19,394,710,78,WInk);
            formLabel=WText(formPicker.transform,-247,0,204,"",22,WIce);
            for(int i=0;i<5;i++)
            {
                int stage=i+1;
                var button=formChoices[i]=WBox(formPicker.transform,-100+i*60,0,54,53,WBlue);
                WText(button.transform,0,0,52,Roman[i],22,Color.white);
                Wire(button,"Form "+stage,()=>ShowForm(stage,false));
            }
            var pose=WBox(formPicker.transform,258,0,164,53,WBlue);
            poseLabel=WText(pose.transform,0,0,158,"Triển khai",20,Color.white);
            Wire(pose,"Deploy",()=>ShowForm(previewStar,!deployed));
            BuildMaterials();
            BuildWorkDialog();
        }

        void ShowForm(int star, bool open)
        {
            var p=workList[workIndex];
            previewStar=AircraftEvolution.Stage(p.name,star);
            deployed=open && previewStar>1;
            formLabel.text=previewStar==WorkRecord(p)?.star ? "Đang sở hữu" : "Xem trước";
            int count=AircraftEvolution.MaxStage(p.name);
            for(int i=0;i<formChoices.Length;i++)
            {
                formChoices[i].gameObject.SetActive(i<count);
                formChoices[i].rectTransform.anchoredPosition=new Vector2(-100+i*60+(5-count)*30,0);
                formChoices[i].color=i+1==previewStar ? new Color(.02f,.51f,.58f) : WBlue;
            }
            poseLabel.transform.parent.gameObject.SetActive(previewStar>1);
            poseLabel.text=deployed ? "Thu gọn" : "Triển khai";
            factoryStage3D.ShowPlane(p,PlaneTier(p.name)==GachaRarity.SSR,previewStar);
            factoryStage3D.PreviewDeployment(deployed);
        }

        void BuildWorkshopHeader()
        {
            var bar=WBox(workshop,0,500,1920,80,WInk);
            Flat(bar);
            WBox(bar.transform,0,-39,1920,2,WLine);
            var back=WBox(bar.transform,-890,0,86,49,WBlue);
            Wire(back,"Back",LeaveWorkshop);
            WArrow(back.transform,0,0,-1,Color.white,21);
            // Crossed spanners
            for(int i=-1;i<=1;i+=2)
            {
                var tool=Rect("Wrench",bar.transform,Mid,new Vector2(-785,0),Vector2.one*50);
                tool.localRotation=Quaternion.Euler(0,0,i*44);
                WBox(tool,0,0,8,47,Color.white);
                Img(tool,Mid,new Vector2(0,18),Vector2.one*18,Color.white,true);
                Img(tool,Mid,new Vector2(0,23),Vector2.one*10,WInk,true);
                WArt(tool,0,-21,14,14,ringSprite);
            }
            WText(bar.transform,-555,2,390,"XƯỞNG CHẾ TẠO",36,Color.white,true);
            for(int i=0;i<3;i++)
            {
                int index=i;
                var tab=WBox(bar.transform,-197+i*329,0,326,77,Color.clear);
                Wire(tab,"Workshop tab "+i,()=>OpenWorkshop(index==1,index==2));
                WBox(tab.transform,-162,0,2,44,WLine).transform.localRotation=Quaternion.Euler(0,0,-14);
                if(i==0)WArt(tab.transform,-132,1,43,43,LoadUIIcon("Icon_Hangar"));
                else WArt(tab.transform,-132,0,48,48,partArt[i==1?3:0]);
                tabTitles[i]=WText(tab.transform,23,1,266,i==0?"Phi cơ của tôi":i==1?"Ghép phi cơ":"Ghép nguyên liệu",27,Color.white);
                workTabs[i]=WBox(tab.transform,0,-36,295,7,WIce);
                var glow=WArt(workTabs[i].transform,0,9,386,54,factoryGlowSprite);
                glow.color=new Color(0,.9f,1,.35f);
                glow.preserveAspect=false;
            }
            var sound=WBox(bar.transform,717,0,158,49,WBlue);
            workSound=WText(sound.transform,0,0,149,"",21,Color.white);
            Wire(sound,"Audio",()=>{ToggleSound();workSound.text=muted?"Bật âm":"Tắt âm";});
            var settings=WBox(bar.transform,870,0,126,49,WBlue);
            WText(settings.transform,0,0,113,"Cài đặt",21,Color.white);
            Wire(settings,"Settings",()=>{mixPanel.SetAsLastSibling();mixPanel.gameObject.SetActive(true);});
        }

        void BuildWorkbench()
        {
            var rim=WBox(workshop,679,90,513,700,WIce);
            var body=WBox(rim.transform,0,0,507,694,WInk).transform;
            workCode=WText(body,0,300,428,"",25,WMuted,true);
            workName=WText(body,0,245,430,"",60,Color.white,true);
            workRoleMark=WBox(body,-195,178,42,38,WBlue);
            workRole=WText(body,48,178,369,"",27,Color.white,true);
            WBox(body,0,136,436,2,WLine);
            upgradeView=Full("Parts",body);
            workStatus=WText(upgradeView,-77,106,302,"",22,WMuted,true);
            WText(upgradeView,161,106,140,"Có / Cần",22,WMuted);
            BuildPromotionTable();
            for(int i=0;i<3;i++)
            {
                int index=i;
                var row=WBox(upgradeView,0,41-i*94,464,87,WLine);
                workRows[i]=row;
                Wire(row,PartNames[i],()=>FocusPart(index));
                var tile=WBox(row.transform,0,0,457,80,WBlue);
                WArt(tile.transform,-183,0,89,78,partArt[i]);
                WText(tile.transform,-47,17,170,PartNames[i],25,Color.white,true);
                branchLevel[i]=WText(tile.transform,47,17,87,"",21,WIce);
                partCostName[i]=WText(tile.transform,-12,-17,241,"",21,WMuted,true);
                var stock=WBox(tile.transform,160,0,117,55,WInk);
                partCostQty[i]=WText(stock.transform,0,0,110,"",24,WIce);
            }
            branchHint=WText(upgradeView,0,-205,452,"",21,WMuted);
            shardView=Full("Assembly",body);
            WText(shardView,0,96,430,"Mảnh phi cơ",30,Color.white,true);
            var aura=WArt(shardView,0,-45,405,340,factoryGlowSprite);
            aura.color=new Color(.04f,.77f,1,.39f);
            shardPlane=WArt(shardView,0,-33,218,218,null);
            shardCount=WText(shardView,0,-176,435,"",29,WIce);
            shardState=WText(shardView,0,-211,431,"",20,WMuted);
            var cta=WBox(body,0,-279,466,94,new Color(1,.90f,.33f));
            workActionBtn=Wire(cta,"Workshop action",DescribeWork);
            var fill=actionFill=WBox(cta.transform,0,0,459,87,Color.white);
            fill.sprite=MakeVertGradSprite(new Color(1,.55f,0),new Color(1,.85f,.09f));
            fill.type=Image.Type.Simple;
            actionArt=WArt(fill.transform,-167,0,69,69,partArt[0]);
            workAction=WText(fill.transform,32,1,325,"",39,WInk);
            NoShadow(workAction);

            var quick=WBox(upgradeView,109,-279,248,94,WIce);
            quickUpgradeBtn=Wire(quick,"Quick upgrade",DescribeQuickUpgrade);
            var quickFill=WBox(quick.transform,0,0,241,87,Color.white);
            quickFill.sprite=MakeVertGradSprite(new Color(.02f,.23f,.36f),new Color(.02f,.43f,.54f));
            quickFill.type=Image.Type.Simple;
            WText(quickFill.transform,0,0,236,"NÂNG CẤP NHANH",22,Color.white);
        }

        // Assembly, promotion and max level keep the full-width action.
        void LayoutWorkActions(bool split)
        {
            quickUpgradeBtn.gameObject.SetActive(split);
            var button=(RectTransform)workActionBtn.transform;
            button.anchoredPosition=new Vector2(split?-130:0,-279);
            button.sizeDelta=new Vector2(split?206:466,94);
            actionFill.rectTransform.sizeDelta=new Vector2(split?199:459,87);
            actionFill.color=workActionBtn.interactable?Color.white:new Color(.55f,.60f,.68f);
            actionArt.rectTransform.anchoredPosition=new Vector2(split?-73:-167,0);
            actionArt.rectTransform.sizeDelta=Vector2.one*(split?46:69);
            workAction.rectTransform.anchoredPosition=new Vector2(split?22:32,1);
            // Txt renders supersampled at half scale.
            workAction.rectTransform.sizeDelta=new Vector2(split?144:325,58)*2f;
            workAction.resizeTextMaxSize=split?46:78;
        }

        void BuildWorkCards()
        {
            var strip=WBox(workshop,0,-415,1920,250,WInk);
            Flat(strip);
            WBox(strip.transform,0,124,1920,2,WLine);
            for(int i=0;i<5;i++)
            {
                int slot=i;
                var rim=WBox(strip.transform,0,0,344,204,WLine);
                tileRims[i]=rim;
                Wire(rim,"Aircraft "+i,()=>SelectWorkPlane(workIndex/PageSize*PageSize+slot));
                tileFaces[i]=WBox(rim.transform,0,0,338,198,WBlue);
                var face=tileFaces[i].transform;
                tileIcons[i]=WArt(face,0,23,278,139,null);
                tileNames[i]=WText(face,0,-67,293,"",30,Color.white);
                tileCounts[i]=WText(face,0,-79,300,"",20,WMuted);
                tileShards[i]=WArt(face,-157,51,72,72,null);
                var mark=WBox(face,130,69,44,36,WIce);
                tileMarks[i]=mark.gameObject;
                WBox(mark.transform,-8,-3,13,5,WInk).transform.localRotation=Quaternion.Euler(0,0,-42);
                WBox(mark.transform,5,0,24,5,WInk).transform.localRotation=Quaternion.Euler(0,0,45);
            }
            for(int d=-1;d<=1;d+=2)
            {
                int dir=d;
                var arrow=WBox(strip.transform,910*d,0,76,166,WBlue);
                var btn=Wire(arrow,"Page "+d,()=>ChangeWorkPage(dir));
                WArrow(arrow.transform,0,0,d,WIce,35);
                if(d<0)workPrev=btn;
                else workNext=btn;
            }
        }

        void BuildWorkDialog()
        {
            workDialog=Full("Work details",workshop);
            var dim=workDialog.gameObject.AddComponent<Image>();
            dim.color=new Color(.005f,.017f,.05f,.76f);
            Wire(dim,"Details",CloseWork);
            var box=WBox(workDialog,0,0,864,730,WIce);
            box.raycastTarget=true;
            var inset=WBox(box.transform,0,0,858,724,WInk);
            dialogIcon=WArt(inset.transform,0,288,133,120,null);
            dialogTitle=WText(inset.transform,0,192,800,"",32,Color.white);
            dialogBody=Txt(inset.transform,Mid,new Vector2(0,-51),new Vector2(794,408),"",24,WMuted,TextAnchor.MiddleCenter);
            dialogBody.resizeTextForBestFit=true;
            dialogBody.resizeTextMinSize=26;
            dialogBody.resizeTextMaxSize=46;
            BtnSmall(inset.transform,Mid,new Vector2(-160,-296),new Vector2(245,63),"Đóng",WLine,CloseWork,24);
            var confirm=WBox(inset.transform,145,-296,300,63,WIce);
            workConfirm=Wire(confirm,"Confirm",CommitWork);
            workConfirmLabel=WText(confirm.transform,0,0,292,"XÁC NHẬN",25,WInk);
            NoShadow(workConfirmLabel);
            workDialog.gameObject.SetActive(false);
        }

        void CloseWork(){if(!workBusy)workDialog.gameObject.SetActive(false);}
        void LeaveWorkshop()
        {
            if(workBusy)return;
            if(workDialog.gameObject.activeSelf)CloseWork();
            else SetStep(MenuStep.LobbyHub);
        }

        bool HasAirframe(PlaneData p)=>AuthClient.LoggedIn?AuthClient.Owns(p.name):ownedPlanes.Contains(p.name);
        PlayerAircraftDTO WorkRecord(PlaneData p)=>AuthClient.LoggedIn?
            Array.Find(AuthClient.OwnedAircrafts,a=>a!=null && a.aircraftId==p.name):null;

        void OpenWorkshop(bool shards,bool materials=false)
        {
            if(workBusy)return;
            if(!workshop) BuildWorkshop();
            workshop.gameObject.SetActive(true);
            workDialog.gameObject.SetActive(false);
            workSound.text=muted?"Bật âm":"Tắt âm";
            assembly=shards;
            matPage.gameObject.SetActive(materials);
            formPicker.gameObject.SetActive(false);
            workPart=0;
            for(int i=0;i<3;i++)
            {
                bool active=i==(materials?2:assembly?1:0);
                tabTitles[i].color=active?Color.white:WMuted;
                workTabs[i].gameObject.SetActive(active);
            }
            if(materials){RefreshMaterials();return;}
            workList=assembly
                ? mm.config.planes.OrderBy(HasAirframe).ThenByDescending(ShardCount).ToArray()
                : mm.config.planes.Where(HasAirframe).ToArray();
            upgradeView.gameObject.SetActive(!assembly);
            shardView.gameObject.SetActive(assembly);
            if(workList.Length==0)
            {
                workCode.text="KHO PHI CƠ";
                workName.text="Kho trống";
                workRole.text="Chưa có phi cơ";
                workRoleMark.gameObject.SetActive(false);
                upgradeView.gameObject.SetActive(false);
                workActionBtn.gameObject.SetActive(false);
                preview.gameObject.SetActive(false);
                foreach(var rim in tileRims)rim.gameObject.SetActive(false);
                workPrev.gameObject.SetActive(false);
                workNext.gameObject.SetActive(false);
                return;
            }
            preview.gameObject.SetActive(true);
            workActionBtn.gameObject.SetActive(true);
            workRoleMark.gameObject.SetActive(true);
            int selected=Array.IndexOf(workList,mm.config.planes[MatchManager.Selected]);
            SelectWorkPlane(assembly?0:Math.Max(0,selected));
        }

        void ChangeWorkPage(int direction)
        {
            int pages=(workList.Length+PageSize-1)/PageSize;
            SelectWorkPlane((workIndex/PageSize+pages+direction)%pages*PageSize);
        }

        void SelectWorkPlane(int index)
        {
            if(index<0 || index>=workList.Length)return;
            workIndex=index;
            var p=workList[index];
            var record=WorkRecord(p);
            ShowSupply(p);
            var role=AircraftCatalogSync.Role(p.roleId);
            string prefix=p.role.Split(' ')[0];
            workCode.text=prefix.Contains("-")?prefix:assembly?"BẢN THIẾT KẾ":"ĐÃ SỞ HỮU";
            workName.text=p.title.ToUpperInvariant();
            workRole.text=AircraftCatalogSync.RoleName(p);
            foreach(Transform child in workRoleMark.transform)Destroy(child.gameObject);
            RoleIcon(workRoleMark.transform,role?.icon,role?.Accent??WIce);
            bool supports=AircraftEvolution.Supports(p.name);
            formPicker.gameObject.SetActive(supports);
            if(supports) ShowForm(record?.star??1,false);
            else factoryStage3D.ShowPlane(p, PlaneTier(p.name)==GachaRarity.SSR);
            factoryStage3D.ResetPose();
            if(assembly)
            {
                workActionBtn.interactable=record==null || record.star<MaxStar(p);
                LayoutWorkActions(false);
                shardPlane.sprite=ShardIcon(p.name);
                shardCount.text=$"{ShardCount(p)} / {ShardPrice(p)} mảnh";
                shardState.text=HasAirframe(p)?$"Đã sở hữu  •  {Copies(p)} bản phụ":"Ghép để mở khóa phi cơ";
                actionArt.sprite=shardPlane.sprite;
                workAction.text=!workActionBtn.interactable?"BẬC TỐI ĐA":HasAirframe(p)?"GHÉP BẢN PHỤ":"GHÉP PHI CƠ";
            }
            else FocusPart(workPart);
            int first=index/PageSize*PageSize;
            int visible=Math.Min(PageSize,workList.Length-first);
            float gap=assembly?435:347;
            float width=gap-18;
            for(int i=0;i<tileRims.Length;i++)
            {
                var rim=tileRims[i];
                rim.gameObject.SetActive(i<visible);
                if(i>=visible)continue;
                var model=workList[first+i];
                bool active=first+i==index;
                rim.rectTransform.anchoredPosition=new Vector2((i-(visible-1)*.5f)*gap,0);
                rim.rectTransform.sizeDelta=new Vector2(width,202);
                tileFaces[i].rectTransform.sizeDelta=new Vector2(width-7,195);
                rim.color=active?WIce:WLine;
                tileFaces[i].color=active?new Color(.02f,.26f,.34f):WBlue;
                tileIcons[i].sprite=model.icon;
                tileIcons[i].rectTransform.sizeDelta=new Vector2(265,assembly?116:142);
                tileIcons[i].rectTransform.anchoredPosition=new Vector2(0,assembly?34:20);
                tileNames[i].text=model.title;
                tileNames[i].rectTransform.anchoredPosition=new Vector2(0,assembly?-44:-66);
                tileCounts[i].gameObject.SetActive(assembly);
                if(assembly)
                {
                    tileShards[i].sprite=ShardIcon(model.name);
                    var data=WorkRecord(model);
                    tileCounts[i].text=(data==null?"":"Đã có  •  ")+$"{ShardCount(model)}/{ShardPrice(model)} mảnh";
                }
                tileMarks[i].SetActive(active);
                tileShards[i].gameObject.SetActive(assembly);
            }
            workPrev.gameObject.SetActive(workList.Length>PageSize);
            workNext.gameObject.SetActive(workList.Length>PageSize);
        }

        void FocusPart(int index)
        {
            workPart=index;
            for(int i=0;i<3;i++)
            {
                workRows[i].color=i==index?WIce:WLine;
                workRows[i].transform.GetChild(0).GetComponent<Image>().color=i==index?new Color(.024f,.27f,.34f):WBlue;
            }
            actionArt.sprite=partArt[index];
            UpdateBranches();
        }
    }
}
