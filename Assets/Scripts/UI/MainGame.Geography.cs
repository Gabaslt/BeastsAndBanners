using System;
using UnityEngine;
using BeastsAndBanners.Online;
using BeastsAndBanners.Core;
using BeastsAndBanners.World;
using BeastsAndBanners.Combat;

namespace BeastsAndBanners.UI
{
    public sealed partial class MainGame
    {
        RealmWorldView realmMap;
        bool showGeography=true;
        string geoSelected="";
        readonly int[] geoPlan=new int[4];
        RealmResponse Geo=>projectedFrom;
        bool HasGeography=>onlineMode&&Geo?.world!=null;
        bool UseGeography=>showGeography&&HasGeography;
        long GeoNow()=>Math.Max(0,(ViewNowTicks()-RealmProjection.EpochTicks)/TimeSpan.TicksPerSecond);
        void SetupGeography(){
            realmMap=new GameObject("Shared realm map").AddComponent<RealmWorldView>();realmMap.Initialize();realmMap.gameObject.SetActive(false);
        }
        void RefreshGeoMap(){
            if(!HasGeography)return;realmMap.Refresh(Geo,geoSelected,GeoNow);
        }
        RealmPlayer GeoCity(){
            if(!HasGeography)return null;
            foreach(var p in Geo.world.cities??Array.Empty<RealmPlayer>())if(p!=null&&geoSelected=="city:"+p.id)return p;
            return null;
        }
        RealmFort GeoFort(){
            if(!HasGeography)return null;
            foreach(var f in Geo.world.forts??Array.Empty<RealmFort>())if(f!=null&&geoSelected=="fort:"+f.id)return f;
            return null;
        }
        void SelectGeo(string key){
            geoSelected=key;FillGeoPlan();drawerOpen=true;selectedTab=4;BuildDrawer();Refresh();
        }
        void ToggleGeography(bool enabled){
            showGeography=enabled;selectedTab=4;drawerOpen=true;ShowView(UseGeography?4:1);BuildDrawer();Refresh();
        }
        void FillGeoPlan(){
            if(!HasGeography)return;int remaining=Geo.state.hall*40;
            for(int i=0;i<4;i++){geoPlan[i]=Mathf.Min(remaining,RealmClient.Unit(Geo.state.troops,i));remaining-=geoPlan[i];}
        }
        void ClampGeoPlan(){
            if(!HasGeography)return;int remaining=Geo.state.hall*40;
            for(int i=0;i<4;i++){geoPlan[i]=Mathf.Clamp(geoPlan[i],0,Mathf.Min(remaining,RealmClient.Unit(Geo.state.troops,i)));remaining-=geoPlan[i];}
        }
        int GeoMax(int i)=>Mathf.Min(RealmClient.Unit(Geo.state.troops,i),Mathf.Max(0,Geo.state.hall*40-(RealmClient.Sum(geoPlan)-geoPlan[i])));
        int GeoTravel(int x,int z){double dx=(double)x-Geo.world.x,dz=(double)z-Geo.world.z;return 30+(int)Math.Ceiling(Math.Sqrt(dx*dx+dz*dz)*3);}
        bool GeoWithin(int x,int z){double dx=(double)x-Geo.world.x,dz=(double)z-Geo.world.z;return dx*dx+dz*dz<=(double)Geo.world.radius*Geo.world.radius;}
        bool GeoReady()=>HasGeography&&CanGameAct()&&!Geo.state.HasMarch&&Geo.state.raidCooldown<=GeoNow()&&RealmClient.Sum(geoPlan)>0&&RealmClient.Sum(geoPlan)<=Geo.state.hall*40;
        string CityCondition(RealmPlayer p){
            if(p.id==Geo.selfId)return "Your settlement";
            if(Geo.allianceId>0&&p.allianceId==Geo.allianceId)return "Alliance member";
            if(Geo.state.hall<2||p.hall<2||Math.Abs(Geo.state.hall-p.hall)>2)return "Outside Hall bracket";
            if(p.shieldUntil>GeoNow())return "Protected "+(p.shieldUntil-GeoNow())+"s";
            return "Raid available";
        }
        bool GeoCanRaid(RealmPlayer p)=>GeoReady()&&p.id!=Geo.selfId&&GeoWithin(p.x,p.z)&&(Geo.allianceId==0||p.allianceId!=Geo.allianceId)&&Geo.state.hall>=2&&p.hall>=2&&Math.Abs(Geo.state.hall-p.hall)<=2&&p.shieldUntil<=GeoNow();
        string FortCondition(RealmFort f){
            if(Geo.allianceId==0)return "Join an alliance to capture";
            if(f.allianceId==Geo.allianceId)return "Alliance territory";
            if(Geo.state.hall<f.level+1)return "Requires Hall "+(f.level+1);
            if(f.protectedUntil>GeoNow())return "Protected "+(f.protectedUntil-GeoNow())+"s";
            return "Capture available";
        }
        bool GeoCanCapture(RealmFort f)=>GeoReady()&&Geo.allianceId>0&&f.allianceId!=Geo.allianceId&&Geo.state.hall>=f.level+1&&f.protectedUntil<=GeoNow()&&GeoWithin(f.x,f.z);
        void GeoTroopPlan(){
            ClampGeoPlan();Live(()=> "March troops "+RealmClient.Sum(geoPlan)+" / "+Geo.state.hall*40,40,White);
            for(int i=0;i<4;i++){
                int ix=i;SliderRow(GameManager.Troops[ix],()=>geoPlan[ix],()=>GeoMax(ix),n=>{geoPlan[ix]=Mathf.Clamp(n,0,GeoMax(ix));Refresh();},0);
            }
            Row(()=> "Fill march",()=> "Use available units up to raid capacity.","Fill",()=>{FillGeoPlan();Refresh();},()=>!Geo.state.HasMarch);
        }
        void GeographicDrawer(){
            var data=Geo;var w=data.world;var s=data.state;
            if(GeoCity()==null&&GeoFort()==null)geoSelected="city:"+data.selfId;
            Row(()=> "Alpine frontier",()=> "Hunt, gather and challenge PvE camps.","Explore",()=>ToggleGeography(false));
            Live(()=> "Home "+w.x+", "+w.z+" • Nearby radius "+w.radius,43,Gold);
            Live(()=> MarchLabel(),43,White);
            if(s.HasMarch)Row(()=> IsRallyMarch?"Rally withdrawal":"Recall expedition",()=> IsRallyMarch?"Only before departure.":"Return your marching troops.","Recall",ModeRecall,CanModeRecall);
            if(!string.IsNullOrEmpty(s.rallyNotice))Live(()=>s.rallyNotice,42,Muted);
            if(data.allianceId>0){
                int strength=Mathf.Min(10,w.territoryStrength);
                Row(()=> w.territories+" alliance territories",()=>strength<=0?"Capture outposts to unlock supplies":s.lastTerritoryDaily==GeoNow()/86400?"Daily supply claimed":"+ "+120*strength+" food • "+35*strength+" gold + materials",
                    "Claim",()=>OnlineAct(new RealmAction{action="territory_daily"}),()=>CanGameAct()&&strength>0&&s.lastTerritoryDaily!=GeoNow()/86400);
            }else Row(()=> "Alliance territory",()=> "Join an alliance to claim outposts.","Alliance",()=>{selectedTab=6;realmSection=1;ShowView(0);BuildDrawer();Refresh();});
            if(data.allianceId>0)RallyRows(data);
            var p=GeoCity();var f=GeoFort();
            if(p!=null){
                Live(()=>p.name+" • Hall "+p.hall+" • "+p.x+", "+p.z,50,Gold);
                Live(()=>CityCondition(p)+" • "+p.army+" home troops",48,Muted);
                if(p.id==data.selfId)Row(()=> "Home kingdom",()=> "Return to your city.","Enter",()=>Switch(0));
                else{
                    Live(()=>GeoTravel(p.x,p.z)+"s travel each way",39,White);
                    if(!s.HasMarch&&p.id!=data.selfId&&(data.allianceId==0||p.allianceId!=data.allianceId)){
                        GeoTroopPlan();
                        Row(()=> "Raid settlement",()=> "Your shield ends when you dispatch troops.","March",()=>OnlineAct(new RealmAction{action="raid",target=p.id,troops=(int[])geoPlan.Clone()}),()=>GeoCanRaid(p));
                    }
                }
            }else if(f!=null){
                Live(()=>f.name+" • L"+f.level,48,Gold);
                Live(()=>(f.allianceId==0?"Neutral":f.allianceName)+" • "+f.army+" garrison • "+GeoTravel(f.x,f.z)+"s travel",50,Muted);
                Live(()=>FortCondition(f),40,White);
                if(!s.HasMarch&&data.allianceId>0&&f.allianceId!=data.allianceId){
                    GeoTroopPlan();
                    Row(()=> "Claim outpost",()=> "Defeat the garrison to claim for your alliance.","Capture",()=>OnlineAct(new RealmAction{action="capture",name=f.id,troops=(int[])geoPlan.Clone()}),()=>GeoCanCapture(f));
                    RallyFortActions(f);
                }
            }
            RallyReportRow(s);
            var report=s.lastWorldReport;
            if(report!=null){
                var battle=report.Replay();
                Row(()=> report.siteName+" • "+(report.victory?"Victory":"Defeat"),()=> report.playerLost+" own / "+report.enemyLost+" enemy losses",
                    "Replay",()=>OpenReplay(battle,true),()=>BattleReplayView.ValidReport(battle));
            }
            Live(()=> "Nearby outposts",40,Gold);
            foreach(var node in w.forts??Array.Empty<RealmFort>()){
                if(node==null)continue;var target=node;Row(()=>target.name+" • L"+target.level,()=>FortCondition(target),"Inspect",()=>SelectGeo("fort:"+target.id));
            }
            Live(()=> "Nearby settlements",40,Gold);
            int shown=0;
            foreach(var node in w.cities??Array.Empty<RealmPlayer>()){
                if(node==null||node.id==data.selfId)continue;if(shown++>=12)break;var target=node;
                Row(()=>target.name+" • Hall "+target.hall,()=>CityCondition(target),"Inspect",()=>SelectGeo("city:"+target.id));
            }
        }
    }
}
