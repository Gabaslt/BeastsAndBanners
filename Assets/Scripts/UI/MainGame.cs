using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using BeastsAndBanners.Core;
using BeastsAndBanners.World;
using BeastsAndBanners.Heroes;
using BeastsAndBanners.Combat;
using BeastsAndBanners.Audio;

namespace BeastsAndBanners.UI
{
    public sealed partial class MainGame:MonoBehaviour
    {
        private readonly Color Ink=new Color(.045f,.11f,.13f,.98f),PanelColor=new Color(.08f,.18f,.21f,.97f),Tile=new Color(.12f,.25f,.29f),Gold=new Color(.91f,.69f,.33f),Muted=new Color(.70f,.82f,.80f),White=new Color(.94f,.94f,.87f);
        Transform world,body,heroStage;WorldMapView map;GameObject wolf,previewWolf;RectTransform safe,drawer,top,bottom,statusPanel,replayOverlay;
        Text resource,summary,status;Camera cam;TownCamera cameraControl;GameManager g;Font font;
        AudioDirector audioDirector;Text soundLabel;int audioRound;
        BattleReplayView replay;BattleResultData replayReport;Text replayCount,replayRound,replayTitle,replayPause;
        int displayedStars=-1,displayedElement=-9,selectedTab=0,activeView=-1,trainingCount=10;
        string selectedBuilding="",selectedSite="meadow_hunt",uiMessage="";
        readonly int[] plan=new int[4];
        readonly Dictionary<string,BuildingEvolutionVisual> cityEvolution=new Dictionary<string,BuildingEvolutionVisual>();
        bool drawerOpen=true,refreshing;
        readonly List<Action> bindings=new List<Action>();readonly List<Button> nav=new List<Button>();
        Sprite square;Canvas canvas;
        GameState S=>onlineMode&&onlineProjection!=null?onlineProjection:g.State;
        private void Start(){
            Application.targetFrameRate=60;QualitySettings.vSyncCount=0;
            if(GameManager.Instance==null)new GameObject("GameManager").AddComponent<GameManager>();
            g=GameManager.Instance;world=new GameObject("Kingdom_World").transform;WorldBuilder.Build(world);BuildingInteractable.AttachToCity(world,GameManager.Buildings);
            foreach(var name in GameManager.Buildings){var t=world.Find(name);if(t!=null){var evolution=t.GetComponent<BuildingEvolutionVisual>();if(evolution!=null)cityEvolution[name]=evolution;}}
            var mapObject=new GameObject("Alpine_Voyage_Map");map=mapObject.AddComponent<WorldMapView>();map.Initialize();mapObject.SetActive(false);
            CreateHeroStage();SetupCamera();audioDirector=gameObject.AddComponent<AudioDirector>();SetupRealm();SetupGeography();SetupUI();DefaultPlan();g.OnStateChanged+=Refresh;ShowView(0);Refresh();
        }
        private void OnDestroy(){if(realm!=null)realm.Changed-=RealmChanged;if(g!=null)g.OnStateChanged-=Refresh;if(cameraControl!=null)cameraControl.Tapped-=WorldTapped;}
        private void CreateHeroStage(){
            heroStage=new GameObject("Hero showcase").transform;
            WorldMapView.Shape(heroStage,PrimitiveType.Cylinder,"Stone plinth",new Vector3(0,-.10f,0),new Vector3(2.65f,.10f,2.65f),new Color(.31f,.38f,.40f));
            WorldMapView.Shape(heroStage,PrimitiveType.Cylinder,"Bronze rim",new Vector3(0,-.035f,0),new Vector3(2.42f,.025f,2.42f),Gold);
            var sun=new GameObject("Hero key light").AddComponent<Light>();sun.transform.SetParent(heroStage,false);sun.type=LightType.Directional;sun.intensity=1.6f;sun.color=new Color(1,.92f,.79f);sun.transform.rotation=Quaternion.Euler(37,-34,0);sun.shadows=LightShadows.Soft;
            var fill=new GameObject("Hero fill light").AddComponent<Light>();fill.transform.SetParent(heroStage,false);fill.type=LightType.Directional;fill.intensity=.55f;fill.color=new Color(.43f,.73f,1);fill.transform.rotation=Quaternion.Euler(15,155,0);
            heroStage.gameObject.SetActive(false);
        }
        private void SetupCamera(){
            cam=Camera.main;if(cam==null){cam=new GameObject("Main Camera").AddComponent<Camera>();cam.gameObject.AddComponent<AudioListener>();}
            cam.tag="MainCamera";cam.orthographic=true;cam.orthographicSize=10.2f;cam.transform.position=new Vector3(8,10,-11);cam.transform.rotation=Quaternion.Euler(38,-35,0);
            cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.13f,.27f,.29f);cam.farClipPlane=80;
            cameraControl=cam.gameObject.AddComponent<TownCamera>();cameraControl.Tapped+=WorldTapped;
        }
        void ShowView(int view){
            if(view==activeView)return;activeView=view;
            world.gameObject.SetActive(view==0);map.gameObject.SetActive(view==1);heroStage.gameObject.SetActive(view==2);realmMap.gameObject.SetActive(view==4);
            if(view==0)cameraControl.Configure(new Vector3(8,10,-11),Quaternion.Euler(38,-35,0),9.8f,5,4.5f,12);
            else if(view==1)cameraControl.Configure(new Vector3(10,15,-15),Quaternion.Euler(40,-34,0),12.8f,8,4.5f,15);
            else if(view==2){
                var position=new Vector3(2.9f,2.4f,-5.0f);cameraControl.Configure(position,Quaternion.LookRotation(new Vector3(0,.55f,0)-position),2.45f,.5f,1.5f,3.8f);
            }else if(view==4){
                var position=new Vector3(11,17,-18);cameraControl.Configure(position,Quaternion.LookRotation(-position),13.6f,12,5,19);
            }else{
                var position=new Vector3(4.4f,9.7f,-13.2f);cameraControl.Configure(position,Quaternion.LookRotation(new Vector3(0,.0f,0)-position),8.3f,3,5.0f,12);
            }
            cam.backgroundColor=view==2?new Color(.055f,.10f,.16f):new Color(.13f,.27f,.29f);
            if(view==1)map.Refresh(S,selectedSite,ViewNowTicks);else if(view==4)RefreshGeoMap();
        }
        void WorldTapped(Vector2 screen){
            if(selectedTab==6||(activeView!=0&&activeView!=1&&activeView!=4))return;
            var hits=Physics.RaycastAll(cam.ScreenPointToRay(screen),120);
            Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
            foreach(var hit in hits){
                if(activeView==0){
                    var b=hit.collider.GetComponentInParent<BuildingInteractable>();if(b==null)continue;
                    selectedBuilding=b.Id;selectedTab=0;drawerOpen=true;BuildingInteractable.Highlight(world,selectedBuilding);BuildDrawer();Refresh();return;
                }else if(activeView==4){
                    var rallyMarker=hit.collider.GetComponentInParent<RealmRallyMarker>();if(rallyMarker!=null){SelectGeo("fort:"+rallyMarker.TargetFort);return;}
                    var node=hit.collider.GetComponentInParent<RealmMapNode>();if(node==null)continue;SelectGeo(node.Key);return;
                }else{
                    var n=hit.collider.GetComponentInParent<WorldNode>();if(n==null)continue;SelectSite(n.Site.Id);return;
                }
            }
        }
        private void SetupUI(){
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var tex=Texture2D.whiteTexture;square=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.5f),100);
            var go=new GameObject("Game_UI",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(720,1280);scaler.matchWidthOrHeight=.5f;
            if(EventSystem.current==null)new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
            safe=Rect(go.transform,"Safe area",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);ApplySafeArea();
            top=Panel(safe,"HUD",new Vector2(0,1),Vector2.one,new Vector2(0,-122),Vector2.zero,Ink);
            resource=TextAt(top,"Resources","",new Vector2(.02f,.36f),new Vector2(.98f,.95f),Vector2.zero,Vector2.zero,24,White,TextAnchor.MiddleCenter);
            summary=TextAt(top,"Summary","",new Vector2(.02f,.03f),new Vector2(.77f,.34f),Vector2.zero,Vector2.zero,20,Gold,TextAnchor.MiddleCenter);
            var sound=ButtonAt(top,audioDirector.Enabled?"Sound on":"Sound off",new Vector2(.78f,.035f),new Vector2(.98f,.33f),()=>{audioDirector.Toggle();Refresh();},15);
            soundLabel=sound.GetComponentInChildren<Text>();
            bottom=Panel(safe,"Tab bar",Vector2.zero,new Vector2(1,0),Vector2.zero,new Vector2(0,83),Ink);
            string[] tabs={"City","Army","Heroes","Study","Map","Quests","Realm"};
            for(int i=0;i<tabs.Length;i++){int ix=i;var b=ButtonAt(bottom,tabs[i],new Vector2(i/(float)tabs.Length+.004f,.08f),new Vector2((i+1)/(float)tabs.Length-.004f,.92f),()=>Switch(ix),18);nav.Add(b);}
            statusPanel=Panel(safe,"Action status",new Vector2(.025f,0),new Vector2(.975f,0),new Vector2(0,86),new Vector2(0,134),new Color(.04f,.10f,.12f,.90f));
            statusPanel.GetComponent<Image>().raycastTarget=false;
            status=TextAt(statusPanel,"Text","",Vector2.zero,Vector2.one,new Vector2(4,2),new Vector2(-4,-2),20,White,TextAnchor.MiddleCenter);
            drawer=Panel(safe,"Control drawer",new Vector2(.022f,0),new Vector2(.978f,.48f),new Vector2(0,137),Vector2.zero,PanelColor);
            BuildDrawer();
        }
        Rect lastSafe;
        void LateUpdate(){if(Screen.safeArea!=lastSafe)ApplySafeArea();}
        void ApplySafeArea(){if(safe==null||Screen.width==0||Screen.height==0)return;lastSafe=Screen.safeArea;safe.anchorMin=new Vector2(lastSafe.xMin/Screen.width,lastSafe.yMin/Screen.height);safe.anchorMax=new Vector2(lastSafe.xMax/Screen.width,lastSafe.yMax/Screen.height);safe.offsetMin=Vector2.zero;safe.offsetMax=Vector2.zero;}
        void Switch(int index){
            uiMessage="";if(selectedTab==index)drawerOpen=!drawerOpen;else drawerOpen=true;
            selectedTab=index;ShowView(index==4?(UseGeography?4:1):index==2?2:0);BuildDrawer();Refresh();
        }
        void BuildDrawer(){
            for(int i=drawer.childCount-1;i>=0;i--){var child=drawer.GetChild(i).gameObject;child.SetActive(false);Destroy(child);}
            bindings.Clear();drawer.anchorMax=new Vector2(.978f,drawerOpen?(selectedTab==6?.85f:.49f):0);
            drawer.offsetMax=drawerOpen?Vector2.zero:new Vector2(0,188);drawer.offsetMin=new Vector2(0,137);
            for(int i=0;i<nav.Count;i++)nav[i].GetComponent<Image>().color=i==selectedTab&&drawerOpen?new Color(.25f,.43f,.43f):Tile;
            string[] titles={"Kingdom","Army & Hospital","Wolf • Evolution","Academy",UseGeography?"Shared realm":"Alpine frontier","Quest journal","Online realm"};
            TextAt(drawer,"Title",selectedTab==0&&!string.IsNullOrEmpty(selectedBuilding)?selectedBuilding:titles[selectedTab],new Vector2(.035f,1),new Vector2(.76f,1),new Vector2(0,-48),Vector2.zero,27,Gold,TextAnchor.MiddleLeft);
            ButtonAt(drawer,drawerOpen?"−":"+",new Vector2(.84f,1),new Vector2(.98f,1),()=>{drawerOpen=!drawerOpen;BuildDrawer();Refresh();},28,new Vector2(0,-44),new Vector2(0,-4));
            if(!drawerOpen)return;
            var scroll=Rect(drawer,"Scrollable controls",new Vector2(.025f,0),new Vector2(.975f,1),new Vector2(0,7),new Vector2(0,-52));
            var sr=scroll.gameObject.AddComponent<ScrollRect>();sr.horizontal=false;sr.vertical=true;sr.movementType=ScrollRect.MovementType.Clamped;
            var view=Rect(scroll,"Viewport",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);view.gameObject.AddComponent<RectMask2D>();sr.viewport=view;
            var content=Rect(view,"Content",new Vector2(0,1),Vector2.one,Vector2.zero,Vector2.zero);content.pivot=new Vector2(.5f,1);sr.content=content;
            var layout=content.gameObject.AddComponent<VerticalLayoutGroup>();layout.spacing=7;layout.padding=new RectOffset(3,3,3,3);layout.childControlWidth=true;layout.childControlHeight=true;layout.childForceExpandWidth=true;layout.childForceExpandHeight=false;
            var fitter=content.gameObject.AddComponent<ContentSizeFitter>();fitter.verticalFit=ContentSizeFitter.FitMode.PreferredSize;body=content;
            switch(selectedTab){case 0:City();break;case 1:Army();break;case 2:Hero();break;case 3:Research();break;case 4:if(UseGeography)GeographicDrawer();else Explore();break;case 5:Quests();break;case 6:Realm();break;}
        }
        void City(){
            Live(()=> "Construction  "+Queue(S.construction),44,Gold);
            if(!string.IsNullOrEmpty(selectedBuilding)){
                BuildingRow(selectedBuilding);
                Live(()=> BuildingDescription(selectedBuilding),62,Muted);
                Row(()=> "All buildings",()=> "Browse your settlement.", "Browse",()=>{selectedBuilding="";BuildingInteractable.Highlight(world,"");BuildDrawer();Refresh();});
            }else foreach(var name in GameManager.Buildings)BuildingRow(name);
        }
        void BuildingRow(string building){
            Row(()=> building+"  •  L"+S.Level(building),()=> S.Level(building)>=25?"Max level":ModeBuildWood(building)+" wood   "+ModeBuildStone(building)+" stone   •   "+ModeBuildTime(building)+"s",
            "Upgrade",()=>ModeUpgrade(building),()=> CanGameAct()&&!S.construction.Active&&S.Level(building)<25&&(building=="Town Hall"||S.Level(building)<S.townHallLevel)&&S.wood>=ModeBuildWood(building)&&S.stone>=ModeBuildStone(building));
        }
        string BuildingDescription(string building){
            switch(building){
                case "Town Hall":return "Unlocks new sites, building levels and expedition capacity.";
                case "Barracks":return "Increases troop training capacity and unlocks siege crews with the Forge.";
                case "Farm":return "Produces food continuously.";
                case "Lumber Mill":return "Produces timber for construction.";
                case "Quarry":return "Produces stone for construction.";
                case "Forge":return "Unlocks siege crews and supports the settlement.";
                case "Academy":return "Unlocks additional technology levels.";
                case "Hospital":return "Increases the number of wounded units healed per treatment.";
                default:return "";
            }
        }
        void Army(){
            Live(()=> "Training  "+Queue(S.training),39,Gold);
            Live(()=> "Home army "+S.Army+"   •   deployed "+S.march.Army+"   •   wounded "+S.Wounded,42,White);
            SliderRow("Training quantity",()=>trainingCount,()=>ModeTrainingCapacity,value=>{trainingCount=Mathf.Max(1,value);Refresh();},1);
            foreach(var type in GameManager.Troops){
                string troop=type;Row(()=>troop+"  •  "+ModeTroopCount(troop),
                ()=>troop=="Siege"&&!ModeSiegeUnlocked?"Barracks 3 and Forge 2 required":trainingCount*g.TroopFood(troop)+" food • "+trainingCount*g.TroopWood(troop)+" wood • "+trainingCount*g.TroopGold(troop)+" gold",
                "Train",()=>ModeTrain(troop,trainingCount),()=>CanGameAct()&&!S.training.Active&&(troop!="Siege"||ModeSiegeUnlocked)&&trainingCount>=1&&trainingCount<=ModeTrainingCapacity&&S.food>=trainingCount*g.TroopFood(troop)&&S.wood>=trainingCount*g.TroopWood(troop)&&S.gold>=trainingCount*g.TroopGold(troop));
            }
            Row(()=> "Hospital  •  "+S.Wounded+" wounded",()=>Queue(S.healing),"Heal",ModeHeal,()=>CanGameAct()&&!S.healing.Active&&S.Wounded>0&&S.food>=Mathf.Min(10*S.hospitalLevel,S.Wounded)*3);
        }
        void Hero(){
            Live(()=> "WOLF  •  "+S.wolfStars+" ★  •  L"+S.wolfLevel,44,Gold);
            Live(()=> "Evolution  "+S.wolfParts+"/5   |   Shards "+S.wolfShards+"  |  "+Element(S.wolfElement),39,White);
            Row(()=> "Activate fragment",()=> "Requires "+ModePartCost+" shards per fragment","Evolve",ModeEvolve,()=>CanGameAct()&&S.wolfStars<5&&S.wolfShards>=ModePartCost&&(S.wolfStars==0||S.wolfElement>=0));
            Row(()=> "Hero XP: "+S.wolfXp,()=> "Next level needs "+(S.wolfLevel*35)+" XP","Level up",ModeLevelHero,()=>CanGameAct()&&S.wolfLevel<60&&S.wolfXp>=S.wolfLevel*35);
            Live(()=> "Awaken one element after the first star",39,Muted);
            string[] elements={"Water","Fire","Earth","Air"},effects={"Army defence +4.5%","Attack +8%","Army defence +8%","Attack +5%"};
            for(int i=0;i<4;i++){int id=i;Row(()=>elements[id]+"  •  "+effects[id],()=> S.wolfElement==id?"Active":S.wolfElement>=0?"Locked":S.wolfStars==0?"First star required":"Available",
                "Choose",()=>ModeChooseElement(id),()=>CanGameAct()&&S.wolfStars>0&&S.wolfElement<0);}
        }
        string Element(int i)=>i==0?"Water":i==1?"Fire":i==2?"Earth":i==3?"Air":"Unawakened";
        void Research(){
            Live(()=> "Research  "+Queue(S.research),44,Gold);
            foreach(var tech in GameManager.Technologies){string t=tech;Row(()=>t+"  •  L"+S.Tech(t),
                ()=> (t=="Agriculture"?"Production":t=="Engineering"?"Build speed":"Combat strength")+"  •  "+(100*(S.Tech(t)+1))+" wood / "+(60*(S.Tech(t)+1))+" gold",
                "Research",()=>ModeResearch(t),()=>CanGameAct()&&!S.research.Active&&S.Tech(t)<S.academyLevel*2&&S.wood>=100*(S.Tech(t)+1)&&S.gold>=60*(S.Tech(t)+1));}
        }
        void SelectSite(string id){selectedSite=id;selectedTab=4;drawerOpen=true;DefaultPlan();ShowView(1);BuildDrawer();Refresh();}
        int Available(int i)=>i==0?S.infantry:i==1?S.cavalry:i==2?S.archers:S.siege;
        int PlanTotal=>plan[0]+plan[1]+plan[2]+plan[3];
        void DefaultPlan(){
            if(g==null)return;int total=S.Army,capacity=Mathf.Min(total,ModeMarchCapacity);
            for(int i=0;i<4;i++)plan[i]=total<=0?0:Mathf.FloorToInt(Available(i)*(capacity/(float)total));
            for(int i=0;i<4&&PlanTotal<capacity;i++){int n=Mathf.Min(capacity-PlanTotal,Available(i)-plan[i]);plan[i]+=Mathf.Max(0,n);}
        }
        void AdjustPlan(int index,int value){
            int available=Mathf.Min(Available(index),ModeMarchCapacity-(PlanTotal-plan[index]));plan[index]=Mathf.Clamp(value,0,Mathf.Max(0,available));Refresh();
        }
        void Explore(){
            if(HasGeography)Row(()=> "Shared realm map",()=> "Nearby settlements and alliance territories.","Map",()=>ToggleGeography(true));
            Live(()=> "Stamina "+S.stamina+"/100  •  secured camps "+S.campaignProgress+"/6",43,Gold);
            Live(()=> MarchLabel(),45,White);
            Row(()=> "Recall expedition",()=> IsRallyMarch?"Withdraw before the rally departs.":"Return outbound troops without rewards or stamina refund.", "Recall",ModeRecall,CanModeRecall);
            var site=WorldCatalog.Find(selectedSite);
            if(site!=null){
                Live(()=> site.Name+"  •  L"+site.Level+"  •  "+site.Kind.ToString(),46,Gold);
                Live(()=> WorldCatalog.Requirement(site,S)+"  |  "+(site.Combat?site.Enemy+" opposing units • "+site.Stamina+" stamina":"Gather supplies")+
                    "  |  "+site.TravelSeconds+"s each way",52,Muted);
                Live(()=> "Troops selected "+PlanTotal+" / "+ModeMarchCapacity,36,White);
                foreach(int index in new[]{0,1,2,3}){int id=index;SliderRow(GameManager.Troops[id],()=>plan[id],
                    ()=>Mathf.Min(Available(id),Mathf.Max(0,ModeMarchCapacity-(PlanTotal-plan[id]))),value=>AdjustPlan(id,value),0);}
                Row(()=> "Dispatch expedition",()=> "Troops leave the home army until they return.","March",()=>ModeMarch(site.Id),
                ()=>CanGameAct()&&!S.march.Active&&WorldCatalog.Unlocked(site,S)&&!WorldCatalog.Cleared(site,S)&&S.stamina>=site.Stamina&&PlanTotal>0&&PlanTotal<=ModeMarchCapacity);
                Row(()=> "Use available troops",()=> "Fill expedition to its capacity.","Fill",()=>{DefaultPlan();Refresh();},()=>!S.march.Active&&S.Army>0);
            }
            Row(()=>S.lastReport==null?"Latest encounter":S.lastReport.siteName+"  •  "+(S.lastReport.victory?"Victory":"Defeat"),
                ()=>S.lastReport==null?"A battle report appears when an expedition returns.":"Own losses "+S.lastReport.PlayerLost+"  •  Enemy losses "+S.lastReport.enemyLost,
                "Replay",OpenReplay,()=>S.lastReport!=null);
            foreach(var s in WorldCatalog.Sites){var target=s;Row(()=>target.Name+"  •  L"+target.Level,()=>WorldCatalog.Requirement(target,S)+"  |  "+target.Kind,"Inspect",()=>SelectSite(target.Id));}
        }
        string MarchLabel(){
            var m=S.march;if(!m.Active)return "Expedition  •  Ready";
            if(m.siteId=="realm_rally")return (m.phase==3?"Rally gathering: ":m.phase==1?"Rally outbound: ":"Rally returning: ")+ViewSecondsUntil(m.phase==2?m.returnAt:m.arrival)+"s";
            var name=WorldCatalog.Find(m.siteId)?.Name??(m.siteId=="realm_raid"?"Rival settlement":m.siteId=="realm_fort"?"Territory outpost":"Expedition");int seconds=ViewSecondsUntil(m.phase==1?m.arrival:m.returnAt);
            return (m.phase==1?"Outbound: ":"Returning: ")+name+"   "+seconds+"s";
        }
        void Quests(){
            Row(()=> "Daily supply chest",()=> "Resources, shards and stamina", "Claim",ModeDaily,()=>CanGameAct()&&S.lastRewardDay!=ViewNowTicks()/TimeSpan.TicksPerDay);
            foreach(var q in QuestCatalog.All){var quest=q;
                Row(()=>quest.Title+"  "+quest.Progress(S)+"/"+quest.Target,
                    ()=>quest.Claimed(S)?"Reward received":quest.Description+"  •  "+quest.Shards+" shards",
                    "Claim",()=>ModeQuest(quest.Id),()=>CanGameAct()&&quest.Completed(S)&&!quest.Claimed(S));}
        }
        void OpenReplay(){OpenReplay(S.lastReport, false);}
        void OpenReplay(BattleResultData report,bool isOnline){
            if(replay!=null||report==null)return;
            var obj=new GameObject("Battle replay");var view=obj.AddComponent<BattleReplayView>();
            if(!view.Initialize(report)){Destroy(obj);uiMessage="The saved report could not be replayed.";Refresh();return;}
            replay=view;replayReport=report;replayIsOnline=isOnline;audioRound=0;ShowView(3);top.gameObject.SetActive(false);bottom.gameObject.SetActive(false);drawer.gameObject.SetActive(false);statusPanel.gameObject.SetActive(false);
            replayOverlay=Rect(safe,"Battle HUD",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            var header=Panel(replayOverlay,"Report header",new Vector2(0,1),Vector2.one,new Vector2(0,-150),Vector2.zero,Ink);
            replayTitle=TextAt(header,"Title",replayReport.siteName,new Vector2(.03f,.63f),new Vector2(.97f,.98f),Vector2.zero,Vector2.zero,29,Gold,TextAnchor.MiddleCenter);
            replayRound=TextAt(header,"Round","",new Vector2(.03f,.30f),new Vector2(.97f,.64f),Vector2.zero,Vector2.zero,24,White,TextAnchor.MiddleCenter);
            replayCount=TextAt(header,"Troops","",new Vector2(.03f,.01f),new Vector2(.97f,.30f),Vector2.zero,Vector2.zero,22,Muted,TextAnchor.MiddleCenter);
            var footer=Panel(replayOverlay,"Replay controls",Vector2.zero,new Vector2(1,0),Vector2.zero,new Vector2(0,112),Ink);
            var pause=ButtonAt(footer,"Pause",new Vector2(.025f,.16f),new Vector2(.32f,.84f),()=>replay?.TogglePause(),22);
            replayPause=pause.GetComponentInChildren<Text>();
            ButtonAt(footer,"Finish",new Vector2(.345f,.16f),new Vector2(.655f,.84f),()=>replay?.Skip(),22);
            ButtonAt(footer,"Return",new Vector2(.68f,.16f),new Vector2(.975f,.84f),CloseReplay,22);
            replay.Changed+=UpdateReplay;UpdateReplay();
        }
        void UpdateReplay(){
            if(replay==null)return;
            replayRound.text=replay.Finished?(replayReport.victory?(replayIsOnline?"ATTACKER WINS":"VICTORY"):(replayIsOnline?"DEFENDER WINS":"DEFEAT")):"Round "+Mathf.Min(replayReport.rounds.Count,replay.Round+1)+" / "+replayReport.rounds.Count;
            replayCount.text=(replayIsOnline?"Attacker ":"Your army ")+replay.PlayerRemaining+(replayIsOnline?"  •  Defender ":"  •  Rival army ")+replay.EnemyRemaining;
            replayPause.text=replay.Paused?"Resume":"Pause";
            if(replay.Round>audioRound){audioRound=replay.Round;if(!replay.Finished)audioDirector.Round();else audioDirector.Confirm();}
        }
        void CloseReplay(){
            if(replay==null)return;replay.Changed-=UpdateReplay;replay.gameObject.SetActive(false);Destroy(replay.gameObject);replay=null;replayReport=null;
            if(replayOverlay!=null){replayOverlay.gameObject.SetActive(false);Destroy(replayOverlay.gameObject);}
            top.gameObject.SetActive(true);bottom.gameObject.SetActive(true);drawer.gameObject.SetActive(true);statusPanel.gameObject.SetActive(true);
            ShowView(selectedTab==6?0:UseGeography?4:1);BuildDrawer();Refresh();
        }
        string Queue(TimedJob q){if(!q.Active)return "Ready";int s=ViewSecondsUntil(q.endsAt);return q.target+"   "+(s/60).ToString("00")+":"+(s%60).ToString("00");}
        void Refresh(){
            if(resource==null||g==null||refreshing)return;refreshing=true;
            try{
            trainingCount=Mathf.Clamp(trainingCount,1,ModeTrainingCapacity);
            for(int i=0;i<4;i++)plan[i]=Mathf.Clamp(plan[i],0,Available(i));
            resource.text="FOOD "+Compact(S.food)+"    WOOD "+Compact(S.wood)+"\nSTONE "+Compact(S.stone)+"    GOLD "+Compact(S.gold);
            summary.text="Town Hall "+S.townHallLevel+"   •   Army "+(S.Army+S.march.Army)+"   •   Wolf "+S.wolfStars+"★";
            status.text=uiMessage!=""?uiMessage:g.LastMessage;if(selectedTab==6)RefreshRealmHud();else if(onlineMode)UpdateModeHud();if(soundLabel!=null)soundLabel.text=audioDirector.Enabled?"Sound on":"Sound off";
            if(wolf==null||previewWolf==null||displayedStars!=S.wolfStars||displayedElement!=S.wolfElement){
                if(wolf!=null)Destroy(wolf);if(previewWolf!=null)Destroy(previewWolf);
                wolf=WolfVisual.Create(S.wolfStars,world,new Vector3(-.2f,0,-2.4f),.8f,S.wolfElement);
                previewWolf=WolfVisual.Create(S.wolfStars,heroStage,Vector3.zero,1.0f,S.wolfElement);
                displayedStars=S.wolfStars;displayedElement=S.wolfElement;
            }
            foreach(var entry in cityEvolution)entry.Value.SetLevel(S.Level(entry.Key));
            if(activeView==1)map.Refresh(S,selectedSite,ViewNowTicks);else if(activeView==4)RefreshGeoMap();
            foreach(var bind in bindings)bind();
            }finally{refreshing=false;}
        }
        static string Compact(int x)=>x>=1000000?(x/1000000f).ToString("0.#")+"M":x>=10000?(x/1000f).ToString("0.#")+"K":x.ToString();
        void Live(Func<string> data,float height,Color color){
            var rt=Rect(body,"Live label",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);var e=rt.gameObject.AddComponent<LayoutElement>();e.preferredHeight=height;
            var t=TextAt(rt,"Text","",Vector2.zero,Vector2.one,new Vector2(8,2),new Vector2(-8,-2),20,color,TextAnchor.MiddleLeft);
            bindings.Add(()=>{if(t!=null)t.text=data();});
        }
        void Row(Func<string> title,Func<string> detail,string button,Action action,Func<bool> enabled=null){
            var rt=Rect(body,"Action row",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);var e=rt.gameObject.AddComponent<LayoutElement>();e.preferredHeight=79;
            var im=rt.gameObject.AddComponent<Image>();im.color=Tile;im.sprite=square;
            var t=TextAt(rt,"Name","",new Vector2(.018f,.45f),new Vector2(.72f,1),Vector2.zero,Vector2.zero,23,White,TextAnchor.MiddleLeft);
            var d=TextAt(rt,"Details","",new Vector2(.025f,.05f),new Vector2(.72f,.46f),Vector2.zero,Vector2.zero,17,Muted,TextAnchor.MiddleLeft);
            var b=ButtonAt(rt,button,new Vector2(.74f,.13f),new Vector2(.98f,.87f),()=>{uiMessage="";action();},20);
            bindings.Add(()=>{if(t!=null)t.text=title();if(d!=null)d.text=detail();if(b!=null&&enabled!=null)b.interactable=enabled();});
        }
        void SliderRow(string title,Func<int> current,Func<int> max,Action<int> setter,int min){
            var rt=Rect(body,"Quantity "+title,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);var e=rt.gameObject.AddComponent<LayoutElement>();e.preferredHeight=55;
            var label=TextAt(rt,"Quantity label","",new Vector2(.02f,0),new Vector2(.39f,1),Vector2.zero,Vector2.zero,20,White,TextAnchor.MiddleLeft);
            var bar=Rect(rt,"Slider",new Vector2(.43f,.1f),new Vector2(.98f,.9f),Vector2.zero,Vector2.zero);
            Panel(bar,"Track",new Vector2(0,.39f),new Vector2(1,.61f),Vector2.zero,Vector2.zero,Ink);
            var fillArea=Rect(bar,"Fill Area",new Vector2(.02f,.39f),new Vector2(.98f,.61f),Vector2.zero,Vector2.zero);
            var fill=Panel(fillArea,"Fill",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,Gold);
            var handleArea=Rect(bar,"Handle Area",new Vector2(.03f,0),new Vector2(.97f,1),Vector2.zero,Vector2.zero);
            var handle=Panel(handleArea,"Handle",new Vector2(0,0),new Vector2(0,1),new Vector2(-11,4),new Vector2(11,-4),White);
            var slider=bar.gameObject.AddComponent<Slider>();slider.fillRect=fill;slider.handleRect=handle;slider.targetGraphic=handle.GetComponent<Image>();slider.direction=Slider.Direction.LeftToRight;
            slider.wholeNumbers=true;slider.minValue=min;slider.maxValue=Mathf.Max(min,max());slider.SetValueWithoutNotify(Mathf.Clamp(current(),min,(int)slider.maxValue));
            bool updating=false;
            slider.onValueChanged.AddListener(value=>{if(updating)return;label.text=title+"  "+(int)value;setter((int)value);});
            bindings.Add(()=>{if(slider==null)return;updating=true;try{int high=Mathf.Max(min,max());slider.maxValue=high;slider.SetValueWithoutNotify(Mathf.Clamp(current(),min,high));slider.interactable=high>min;label.text=title+"  "+(int)slider.value;}finally{updating=false;}});
        }
        RectTransform Rect(Transform parent,string name,Vector2 amin,Vector2 amax,Vector2 offMin,Vector2 offMax){
            var obj=new GameObject(name,typeof(RectTransform));obj.transform.SetParent(parent,false);var r=obj.GetComponent<RectTransform>();r.anchorMin=amin;r.anchorMax=amax;r.offsetMin=offMin;r.offsetMax=offMax;return r;
        }
        RectTransform Panel(Transform parent,string name,Vector2 amin,Vector2 amax,Vector2 offMin,Vector2 offMax,Color c){
            var r=Rect(parent,name,amin,amax,offMin,offMax);var img=r.gameObject.AddComponent<Image>();img.sprite=square;img.color=c;return r;
        }
        Text TextAt(Transform parent,string name,string s,Vector2 amin,Vector2 amax,Vector2 offMin,Vector2 offMax,int size,Color color,TextAnchor align){
            var r=Rect(parent,name,amin,amax,offMin,offMax);var t=r.gameObject.AddComponent<Text>();t.text=s;t.font=font;t.supportRichText=false;t.fontSize=size;t.color=color;t.alignment=align;t.raycastTarget=false;
            t.resizeTextForBestFit=true;t.resizeTextMinSize=Mathf.Max(13,size-6);t.resizeTextMaxSize=size;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;return t;
        }
        Button ButtonAt(Transform parent,string title,Vector2 amin,Vector2 amax,Action action,int size,Vector2? min=null,Vector2? max=null){
            var r=Panel(parent,"Button "+title,amin,amax,min??Vector2.zero,max??Vector2.zero,new Color(.18f,.37f,.38f));var b=r.gameObject.AddComponent<Button>();b.targetGraphic=r.GetComponent<Image>();
            var colors=b.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(.92f,.96f,.95f);colors.pressedColor=new Color(.74f,.85f,.82f);colors.disabledColor=new Color(.5f,.57f,.57f);b.colors=colors;
            TextAt(r,"Label",title,Vector2.zero,Vector2.one,new Vector2(4,2),new Vector2(-4,-2),size,White,TextAnchor.MiddleCenter);b.onClick.AddListener(()=>{if(audioDirector!=null)audioDirector.Tap();action();});return b;
        }
    }
}
