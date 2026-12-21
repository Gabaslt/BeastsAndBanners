using System;
using UnityEngine;
using BeastsAndBanners.Online;
using BeastsAndBanners.Combat;

namespace BeastsAndBanners.UI
{
    public sealed partial class MainGame
    {
        const int RallyLimit=3;
        RealmRally FindRally(string fort){
            if(!HasGeography)return null;
            foreach(var r in Geo.rallies??Array.Empty<RealmRally>())if(r!=null&&r.targetFort==fort)return r;
            return null;
        }
        bool RallyFortVisible(RealmRally r){
            if(!HasGeography)return false;
            foreach(var f in Geo.world.forts??Array.Empty<RealmFort>())if(f.id==r.targetFort)return true;
            return false;
        }
        void OpenRallyMap(){
            if(!OnlineProjectionReady()||projectedFrom.world==null)return;
            if(!onlineMode)SetOnlineMode(true);
            ToggleGeography(true);
        }
        void RallyRows(RealmResponse data){
            if(data.rallies==null||data.rallies.Length==0){
                Live(()=> "No active alliance rallies",40,Muted);return;
            }
            Live(()=> "Alliance rallies",40,Gold);
            foreach(var group in data.rallies){
                var r=group;if(r==null)continue;
                Row(()=>r.leaderName+" • "+r.members+"/"+r.maxMembers+" members",
                    ()=>"L"+r.level+" outpost • "+r.army+" troops • "+(r.phase=="assembling"?"Gathering ":"Marching ")+Math.Max(0,r.due-GeoNow())+"s",
                    "Inspect",()=>SelectGeo("fort:"+r.targetFort),()=>RallyFortVisible(r));
            }
        }
        bool CanJoinRally(RealmRally r,RealmFort fort){
            return GeoCanCapture(fort)&&r.phase=="assembling"&&r.members<r.maxMembers&&r.leaderId!=Geo.selfId&&
                GeoWithin(r.leaderX,r.leaderZ)&&GeoNow()+GeoTravel(r.leaderX,r.leaderZ)<=r.due;
        }
        void RallyFortActions(RealmFort fort){
            var rally=FindRally(fort.id);
            if(rally==null){
                Row(()=> "Start alliance rally",()=> "120s muster • 2–5 members • one combined battle.","Rally",
                    ()=>OnlineAct(new RealmAction{action="rally_create",name=fort.id,troops=(int[])geoPlan.Clone()}),
                    ()=>GeoCanCapture(fort)&&(Geo.rallies?.Length??0)<RallyLimit&&FindRally(fort.id)==null);
                return;
            }
            Live(()=> "Rally leader: "+rally.leaderName+" • "+rally.members+"/"+rally.maxMembers,44,Gold);
            Live(()=> "Combined troops "+rally.army+" • "+rally.phase+" "+Math.Max(0,rally.due-GeoNow())+"s",44,White);
            Row(()=> "Join the rally",()=> "Muster travel "+GeoTravel(rally.leaderX,rally.leaderZ)+"s • losses allocated by contribution.",
                "Join",()=>OnlineAct(new RealmAction{action="rally_join",target=rally.id,troops=(int[])geoPlan.Clone()}),
                ()=>CanJoinRally(rally,fort));
        }
        void RallyReportRow(RealmState s){
            var report=s.lastRallyReport;if(report==null)return;
            var battle=report.Replay();
            Live(()=> "Latest alliance rally • "+report.participants+" members",43,Gold);
            Row(()=> report.victory?"Rally victory":"Rally defeat",()=> "Your losses "+report.personalLost+"/"+report.personalStart+" • group losses "+report.playerLost,
                "Replay",()=>OpenReplay(battle,true),()=>BattleReplayView.ValidReport(battle));
        }
    }
}
