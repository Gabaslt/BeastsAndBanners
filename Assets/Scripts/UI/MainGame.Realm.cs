using System;
using UnityEngine;
using UnityEngine.UI;
using BeastsAndBanners.Online;
using BeastsAndBanners.Core;

namespace BeastsAndBanners.UI
{
    public sealed partial class MainGame
    {
        RealmClient realm;
        string realmUrl="",realmName="",realmPassword="",allianceName="",chatDraft="";
        int realmSection,raidId;
        readonly int[] onlinePlan=new int[4];
        bool replayIsOnline;
        float nextRealmSync;
        void SetupRealm(){
            realm=gameObject.AddComponent<RealmClient>();realm.Changed+=RealmChanged;
            realmUrl=PlayerPrefs.GetString("bnb_realm_endpoint","");
        }
        void RealmChanged(){
            if(realm.Connected&&RealmClient.EndpointValid(realmUrl,out var url))PlayerPrefs.SetString("bnb_realm_endpoint",url);
            if(!realm.Connected){realmPassword="";raidId=0;realmSection=0;}
            UpdateProjection();nextRealmSync=Time.unscaledTime+(onlineMode?5:10);
            if((selectedTab==6||(selectedTab==4&&HasGeography))&&replay==null&&drawer!=null){
                if(selectedTab==4&&activeView!=(UseGeography?4:1))ShowView(UseGeography?4:1);
                var old=drawer.GetComponentInChildren<ScrollRect>();
                float position=old==null?1:old.verticalNormalizedPosition;
                BuildDrawer();Refresh();Canvas.ForceUpdateCanvases();
                var current=drawer.GetComponentInChildren<ScrollRect>();
                if(current!=null)current.verticalNormalizedPosition=Mathf.Clamp01(position);
            }else if(onlineMode&&replay==null)Refresh();
        }
        bool OnlineReady()=>realm!=null&&realm.Connected&&!realm.Busy&&!realm.HasPending&&realm.Snapshot?.state!=null;
        void OnlineAct(RealmAction a){realm.Act(a);Refresh();}
        void OnlineSync(){nextRealmSync=Time.unscaledTime+10;realm.Sync();Refresh();}
        void AutoSyncRealm(){
            if(!realm.Connected||realm.Busy||realm.HasPending||replay!=null||(!onlineMode&&(!drawerOpen||selectedTab!=6))||Time.unscaledTime<nextRealmSync)return;
            // Never destroy a focused input/keyboard while a player is composing a message.
            if(body!=null)foreach(var field in body.GetComponentsInChildren<InputField>())if(field.isFocused)return;
            nextRealmSync=Time.unscaledTime+(onlineMode?5:10);realm.Sync();
        }
        void RefreshRealmHud(){
            var online=realm.Snapshot;
            if(online==null){resource.text="ONLINE REALM";summary.text=realm.Connected?"Synchronize to continue":"Not connected"; }
            else{
                var s=online.state;
                resource.text="FOOD "+Compact(s.food)+"    WOOD "+Compact(s.wood)+"\nSTONE "+Compact(s.stone)+"    GOLD "+Compact(s.gold);
                summary.text="ONLINE • "+online.name+" • Hall "+s.hall;
            }
            status.text=realm.Busy?"Contacting realm…":realm.Message;AutoSyncRealm();
        }
        void InputRow(string title,string value,Action<string> setter,int limit,InputField.ContentType type=InputField.ContentType.Standard){
            var rt=Rect(body,"Input "+title,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            rt.gameObject.AddComponent<LayoutElement>().preferredHeight=79;
            TextAt(rt,"Label",title,new Vector2(.02f,.57f),new Vector2(.98f,.99f),Vector2.zero,Vector2.zero,20,Muted,TextAnchor.MiddleLeft);
            var box=Panel(rt,"Field",new Vector2(.02f,.03f),new Vector2(.98f,.59f),Vector2.zero,Vector2.zero,Ink);
            var field=box.gameObject.AddComponent<InputField>();field.targetGraphic=box.GetComponent<Image>();field.characterLimit=limit;
            var input=TextAt(box,"Value","",Vector2.zero,Vector2.one,new Vector2(10,4),new Vector2(-10,-4),20,White,TextAnchor.MiddleLeft);
            input.resizeTextForBestFit=false;input.horizontalOverflow=HorizontalWrapMode.Overflow;input.verticalOverflow=VerticalWrapMode.Truncate;
            field.textComponent=input;field.lineType=InputField.LineType.SingleLine;field.contentType=type;field.text=value??"";
            field.onValueChanged.AddListener(v=>setter(v));
            bindings.Add(()=>{if(field!=null)field.interactable=!realm.Busy;});
        }
        void ConnectRealm(bool register){
            var pw=realmPassword;realmPassword="";
            realm.Connect(realmUrl,realmName,pw,register);
            // Remove the password from visible UI memory immediately after dispatch.
            BuildDrawer();Refresh();
        }
        void Section(int section){realmSection=section;raidId=0;BuildDrawer();Refresh();}
        string OnlineTimer(long when)=>when<=0?"Ready":realm.SecondsUntil(when)>0?realm.SecondsUntil(when)+"s":"Sync to finish";
        void Realm(){
            if(!realm.Connected){
                Live(()=>"Shared online realm",46,Gold);
                Live(()=>"Online progression is separate from your offline campaign. Connect to a configured realm server.",77,Muted);
                if(onlineMode)Row(()=>"Offline campaign",()=>"Your separate local kingdom remains available.","Return",()=>SetOnlineMode(false));
                InputRow("Realm HTTPS address",realmUrl,v=>realmUrl=v,200);
                InputRow("Username",realmName,v=>realmName=v,20);
                InputRow("Password (10+ characters)",realmPassword,v=>realmPassword=v,128,InputField.ContentType.Password);
                Row(()=>"Existing account",()=>"Sign in securely.", "Sign in",()=>ConnectRealm(false),()=>!realm.Busy);
                Row(()=>"New account",()=>"Create a new online settlement.", "Register",()=>ConnectRealm(true),()=>!realm.Busy);
                return;
            }
            Row(()=>"Realm connection",()=>realm.Busy?"Synchronizing":realm.HasPending?"An action needs confirmation.":"Refresh server state.","Sync",OnlineSync,()=>!realm.Busy);
            if(realm.HasPending)Row(()=>"Unconfirmed action",()=>"Retry with the same request ID; it cannot apply twice.","Retry",()=>{realm.Retry();Refresh();},()=>!realm.Busy);
            Row(()=>"Account",()=>realm.Snapshot?.name??realmName,"Sign out",()=>{realm.Logout();Refresh();},()=>!realm.Busy);
            var online=realm.Snapshot;
            if(onlineMode)Row(()=>"Offline campaign",()=>"Switch to your independent local kingdom.","Return",()=>SetOnlineMode(false));
            if(online?.state==null){Live(()=>"Sign-in succeeded; synchronize to load your settlement.",65,Muted);return;}
            // A compact menu of real server-backed systems, separate from single-player progress.
            Row(()=>"Online kingdom",()=>OnlineProjectionReady()?"3D city, heroes, research and frontier":"Requires the current realm protocol","Enter",()=>SetOnlineMode(true),()=>OnlineProjectionReady()&&!realm.Busy);
            Row(()=>"Alliance",()=>string.IsNullOrEmpty(online.allianceName)?"Find allies":online.allianceName,"Open",()=>Section(1));
            Row(()=>"Rival settlements",()=>realmSection==2?"Selected":"Choose a target and deploy","Open",()=>Section(2));
            Row(()=>"Battle records",()=>realmSection==3?"Selected":"Reports and recorded replays","Open",()=>Section(3));
            Row(()=>"Realm rankings",()=>"Player scores and Hall levels","Open",()=>Section(4));
            switch(realmSection){case 0:OnlineSettlement(online);break;case 1:OnlineAlliance(online);break;case 2:OnlineOpponents(online);break;case 3:OnlineReports(online);break;case 4:OnlineRankings(online);break;}
        }
        void OnlineSettlement(RealmResponse online){
            var s=online.state;
            Live(()=>"Town Hall "+s.hall+" • Army "+RealmClient.Sum(s.troops),44,Gold);
            Live(()=>"Shield • "+(s.shieldUntil>realm.ServerNow?OnlineTimer(s.shieldUntil):"Inactive"),42,Muted);
            if(OnlineProjectionReady()){
                Live(()=>"Wolf "+s.wolfStars+"★ • L"+s.wolfLevel+" • Camps "+s.campaignProgress+"/6",44,White);
                Live(()=>"Use the online kingdom button to build, recruit, research, evolve heroes and dispatch PvE expeditions in the same 3D interface.",83,Muted);
            }else Live(()=>"This realm does not provide the current city protocol. Synchronize or update the server.",66,Muted);
        }
        void OnlineAlliance(RealmResponse online){
            Live(()=>online.allianceId==0?"Find an alliance":online.allianceName,46,Gold);
            if(online.allianceId==0){
                InputRow("New alliance name",allianceName,v=>allianceName=v,20);
                Row(()=>"Found an alliance",()=>"100 gold • 20 members maximum","Create",()=>OnlineAct(new RealmAction{action="create_alliance",name=allianceName}),()=>OnlineReady()&&allianceName.Trim().Length>=3&&online.state.gold>=100);
                foreach(var group in online.alliances??Array.Empty<RealmAlliance>()){var target=group;Row(()=>target.name,()=>target.members+"/20 members","Join",()=>OnlineAct(new RealmAction{action="join_alliance",target=target.id}),()=>OnlineReady()&&target.members<20);}
                return;
            }
            Row(()=>"Membership",()=>online.state.march?.kind=="rally"?"Rally troops must return first":online.owner==online.selfId?"Owner • succession by member ID":"Member","Leave",()=>OnlineAct(new RealmAction{action="leave_alliance"}),()=>OnlineReady()&&online.state.march?.kind!="rally");
            Row(()=> "Alliance rallies",()=> (online.rallies?.Length??0)+" active rally groups","Map",()=>OpenRallyMap(),()=>OnlineProjectionReady());
            foreach(var member in online.members??Array.Empty<RealmPlayer>()){var m=member;Row(()=>m.name+" • Hall "+m.hall,()=>m.buildAt>0?"Construction "+OnlineTimer(m.buildAt):"No construction","Help",()=>OnlineAct(new RealmAction{action="help",target=m.id}),()=>OnlineReady()&&m.canHelp&&realm.SecondsUntil(m.buildAt)>1);}
            InputRow("Alliance message",chatDraft,v=>chatDraft=v,240);
            Row(()=>"Alliance chat",()=>"Visible only to members","Send",()=>{var msg=chatDraft;chatDraft="";OnlineAct(new RealmAction{action="chat",text=msg});},()=>OnlineReady()&&!string.IsNullOrWhiteSpace(chatDraft));
            foreach(var message in online.chat??Array.Empty<RealmChat>()){var m=message;Live(()=>m.name+": "+m.text,100,White);}
        }
        void OnlineOpponents(RealmResponse online){
            var s=online.state;
            Live(()=>s.HasMarch?"Expedition • "+s.march.phase+" • "+OnlineTimer(s.march.due):"Expedition ready • cooldown "+OnlineTimer(s.raidCooldown),43,Gold);
            if(s.HasMarch)Row(()=>"Recall",()=>"Return outbound troops without combat.","Recall",()=>OnlineAct(new RealmAction{action="recall"}),()=>OnlineReady()&&s.march.kind!="rally"&&s.march.phase=="outbound"&&realm.SecondsUntil(s.march.due)>0);
            if(s.hall<2){Live(()=>"Upgrade Hall to level 2 to unlock rival settlements.",65,Muted);return;}
            if(raidId>0){
                RealmPlayer selected=null;foreach(var p in online.targets??Array.Empty<RealmPlayer>())if(p.id==raidId)selected=p;
                if(selected!=null){
                    var target=selected;int capacity=s.hall*40;
                    for(int i=0;i<4;i++)onlinePlan[i]=Mathf.Clamp(onlinePlan[i],0,RealmClient.Unit(s.troops,i));
                    Live(()=>target.name+" • Hall "+target.hall+" • "+(target.shieldUntil>realm.ServerNow?"Protected":"Available"),50,Gold);
                    Live(()=>"Selected "+RealmClient.Sum(onlinePlan)+" / "+capacity,42,White);
                    for(int i=0;i<4;i++){int ix=i;SliderRow(GameManager.Troops[ix],()=>onlinePlan[ix],
                        ()=>Mathf.Min(RealmClient.Unit(s.troops,ix),Mathf.Max(0,capacity-(RealmClient.Sum(onlinePlan)-onlinePlan[ix]))),
                        n=>{onlinePlan[ix]=n;Refresh();},0);}
                    Row(()=>"Dispatch raid",()=>"Your shield ends; troops can be lost in combat.","March",()=>OnlineAct(new RealmAction{action="raid",target=target.id,troops=(int[])onlinePlan.Clone()}),
                        ()=>OnlineReady()&&!s.HasMarch&&realm.ServerNow>=s.raidCooldown&&target.shieldUntil<=realm.ServerNow&&RealmClient.Sum(onlinePlan)>0&&RealmClient.Sum(onlinePlan)<=capacity);
                }
            }
            foreach(var rival in online.targets??Array.Empty<RealmPlayer>()){
                var p=rival;Row(()=>p.name+" • Hall "+p.hall,()=>p.shieldUntil>realm.ServerNow?"Protected":p.army+" home troops","Inspect",
                    ()=>{raidId=p.id;int remaining=s.hall*40;for(int i=0;i<4;i++){onlinePlan[i]=Mathf.Min(remaining,RealmClient.Unit(s.troops,i));remaining-=onlinePlan[i];}BuildDrawer();Refresh();});
            }
        }
        void OnlineReports(RealmResponse online){
            Live(()=>"Recent battles",46,Gold);
            if(online.reports==null||online.reports.Length==0){Live(()=>"No resolved raids yet.",42,Muted);return;}
            foreach(var report in online.reports){var r=report;Row(()=>r.attacker+" vs "+r.defender,
                ()=>(r.victory?"Attacker won":"Defender held")+" • "+r.playerLost+"/"+r.enemyLost+" losses",
                "Replay",()=>OpenReplay(r.Replay(),true),()=>r.rounds!=null&&r.rounds.Length>0&&r.playerComposition!=null&&r.enemyComposition!=null&&r.playerLossComposition!=null);}
        }
        void OnlineRankings(RealmResponse online){
            int rank=0;
            foreach(var player in online.rankings??Array.Empty<RealmPlayer>()){var p=player;int ix=++rank;Live(()=>ix+". "+p.name+" • "+p.points+" pts • Hall "+p.hall,56,p.id==online.selfId?Gold:White);}
        }
    }
}
