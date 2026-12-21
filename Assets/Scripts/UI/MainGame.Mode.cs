using System;
using UnityEngine;
using BeastsAndBanners.Core;
using BeastsAndBanners.Online;
using BeastsAndBanners.World;

namespace BeastsAndBanners.UI
{
    public sealed partial class MainGame
    {
        bool onlineMode;
        GameState onlineProjection;
        RealmResponse projectedFrom;
        bool OnlineProjectionReady()=>onlineProjection!=null&&realm!=null&&realm.Connected&&ReferenceEquals(projectedFrom,realm.Snapshot);
        bool CanGameAct()=>!onlineMode||(OnlineProjectionReady()&&OnlineReady());
        long ViewNowTicks(){
            if(!onlineMode)return GameManager.Now;
            // Freeze at the last confirmed server time while disconnected instead of using
            // the phone clock or silently falling back to the local campaign.
            long seconds=OnlineProjectionReady()?realm.ServerNow:(projectedFrom?.serverTime??0);
            return RealmProjection.Ticks(seconds);
        }
        int ViewSecondsUntil(long value)=>(int)Math.Max(0,Math.Min(int.MaxValue,(value-ViewNowTicks()+TimeSpan.TicksPerSecond-1)/TimeSpan.TicksPerSecond));
        void UpdateProjection(){
            var current=realm.Snapshot;
            if(current==null||ReferenceEquals(current,projectedFrom))return;
            if(RealmProjection.TryCreate(current,out var view)){
                bool departed=onlineMode&&onlineProjection!=null&&view.march.phase==1&&(!onlineProjection.march.Active||onlineProjection.march.phase==3);
                onlineProjection=view;projectedFrom=current;
                if(departed&&audioDirector!=null)audioDirector.March();
            }
        }
        void SetOnlineMode(bool enabled){
            if(enabled&&!OnlineProjectionReady())return;
            onlineMode=enabled;showGeography=true;geoSelected="";Array.Clear(geoPlan,0,geoPlan.Length);selectedTab=0;drawerOpen=true;selectedBuilding="";selectedSite="meadow_hunt";uiMessage="";
            BuildingInteractable.Highlight(world,"");DefaultPlan();ShowView(0);BuildDrawer();Refresh();
        }
        void ModeAction(RealmAction action,Func<bool> local){
            if(onlineMode){
                if(CanGameAct())OnlineAct(action);
            }else local();
        }
        int ModeBuildWood(string building)=>150*S.Level(building)*S.Level(building);
        int ModeBuildStone(string building)=>100*S.Level(building)*S.Level(building);
        int ModeBuildTime(string building)=>Mathf.Max(8,Mathf.CeilToInt(S.Level(building)*25/(1+S.engineering*.1f)));
        int ModeTrainingCapacity=>10+S.barracksLevel*10;
        bool ModeSiegeUnlocked=>S.barracksLevel>=3&&S.forgeLevel>=2;
        int ModeTroopCount(string type){
            int ix=Array.IndexOf(GameManager.Troops,type);return ix>=0?Available(ix):0;
        }
        int ModePartCost=>1+S.wolfStars;
        int ModeMarchCapacity=>ExpeditionRules.Capacity(S);
        void ModeUpgrade(string building)=>ModeAction(new RealmAction{action="upgrade",name=building},()=>g.Upgrade(building));
        void ModeTrain(string type,int count)=>ModeAction(new RealmAction{action="train",unit=Array.IndexOf(GameManager.Troops,type),count=count},()=>g.Train(type,count));
        void ModeHeal()=>ModeAction(new RealmAction{action="heal"},g.Heal);
        void ModeEvolve()=>ModeAction(new RealmAction{action="evolve"},g.EvolveWolf);
        void ModeLevelHero()=>ModeAction(new RealmAction{action="hero_level"},g.LevelWolf);
        void ModeChooseElement(int element)=>ModeAction(new RealmAction{action="element",element=element},()=>g.ChooseElement(element));
        void ModeResearch(string tech)=>ModeAction(new RealmAction{action="research",name=tech},()=>g.StartResearch(tech));
        bool IsRallyMarch=>onlineMode&&projectedFrom?.state?.march?.kind=="rally";
        bool CanModeRecall()=>CanGameAct()&&(IsRallyMarch?S.march.phase==3:S.march.phase==1)&&ViewSecondsUntil(S.march.arrival)>0;
        void ModeRecall(){
            if(!CanModeRecall())return;
            ModeAction(new RealmAction{action=IsRallyMarch?"rally_withdraw":"recall"},g.RecallMarch);
        }
        void ModeDaily()=>ModeAction(new RealmAction{action="daily"},g.DailyReward);
        void ModeQuest(string id)=>ModeAction(new RealmAction{action="quest",name=id},()=>g.ClaimQuest(id));
        void ModeMarch(string site){
            if(onlineMode){
                if(CanGameAct())OnlineAct(new RealmAction{action="expedition",name=site,troops=(int[])plan.Clone()});
            }else if(g.LaunchMarch(site,plan[0],plan[1],plan[2],plan[3]))audioDirector.March();
            DefaultPlan();Refresh();
        }
        void UpdateModeHud(){
            if(!onlineMode)return;
            string name=projectedFrom?.name??"Realm";
            summary.text="ONLINE • "+name+" • Hall "+S.townHallLevel+" • Wolf "+S.wolfStars+"★";
            status.text=!realm.Connected?"Realm disconnected. Reconnect in Realm tab.":
                !OnlineProjectionReady()?"Realm snapshot unavailable. Sync in Realm tab.":
                realm.HasPending?"Unconfirmed request. Retry in Realm tab.":realm.Busy?"Contacting realm…":realm.Message;
            AutoSyncRealm();
        }
    }
}
